using System.Collections.Generic;
using Studio.Runtime.Characters;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Studio.Editor.Modules.CharacterSetup
{
    /// <summary>
    /// Builds an Animator Controller from the locomotion template: a blend tree on speed, crouch, jump, fall and land,
    /// and the actions (attack, hit, death, interact) played through triggers. The result is a normal controller asset
    /// that each game can open and extend. An existing controller is never overwritten.
    /// </summary>
    public static class LocomotionControllerBuilder
    {
        private const float TransitionTime = 0.15f;

        /// <summary>Creates the controller at a free path next to <paramref name="desiredPath"/> and returns it.</summary>
        public static AnimatorController Build(string desiredPath, LocomotionPlan plan, IReadOnlyDictionary<ClipRole, AnimationClip> clips)
        {
            if (!plan.CanBuild || !clips.ContainsKey(ClipRole.Idle))
            {
                return null;
            }

            var path = AssetDatabase.GenerateUniqueAssetPath(desiredPath);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);

            AddParameters(controller, plan);
            var machine = controller.layers[0].stateMachine;

            var locomotion = AddBlendState(controller, machine, "Locomotion", CharacterAnimatorParameters.Speed, new Vector3(250f, 0f, 0f), BuildLocomotionMotions(plan, clips));
            machine.defaultState = locomotion;

            AnimatorState crouch = null;
            if (plan.HasCrouch)
            {
                crouch = AddBlendState(controller, machine, "Crouch", CharacterAnimatorParameters.Speed, new Vector3(250f, 90f, 0f), BuildCrouchMotions(plan, clips));
                Connect(locomotion, crouch, false, 0f).AddCondition(AnimatorConditionMode.If, 0f, CharacterAnimatorParameters.Crouching);
                Connect(crouch, locomotion, false, 0f).AddCondition(AnimatorConditionMode.IfNot, 0f, CharacterAnimatorParameters.Crouching);
            }

            AddAirStates(controller, machine, plan, clips, locomotion, crouch);
            AddActions(machine, plan, clips, locomotion);

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        private static void AddParameters(AnimatorController controller, LocomotionPlan plan)
        {
            controller.AddParameter(CharacterAnimatorParameters.Speed, AnimatorControllerParameterType.Float);
            controller.AddParameter(new AnimatorControllerParameter
            {
                name = CharacterAnimatorParameters.Grounded,
                type = AnimatorControllerParameterType.Bool,
                defaultBool = true,
            });
            controller.AddParameter(CharacterAnimatorParameters.Crouching, AnimatorControllerParameterType.Bool);
            controller.AddParameter(CharacterAnimatorParameters.VerticalSpeed, AnimatorControllerParameterType.Float);
            controller.AddParameter(CharacterAnimatorParameters.Jump, AnimatorControllerParameterType.Trigger);

            foreach (var action in plan.Actions)
            {
                controller.AddParameter(action.ToString(), AnimatorControllerParameterType.Trigger);
            }
        }

        private static List<KeyValuePair<AnimationClip, float>> BuildLocomotionMotions(LocomotionPlan plan, IReadOnlyDictionary<ClipRole, AnimationClip> clips)
        {
            var motions = new List<KeyValuePair<AnimationClip, float>>
            {
                new KeyValuePair<AnimationClip, float>(clips[ClipRole.Idle], 0f),
            };

            if (plan.HasWalk)
            {
                motions.Add(new KeyValuePair<AnimationClip, float>(clips[ClipRole.Walk], plan.HasRun ? plan.WalkThreshold : 1f));
            }

            if (plan.HasRun)
            {
                motions.Add(new KeyValuePair<AnimationClip, float>(clips[ClipRole.Run], 1f));
            }

            return motions;
        }

        private static List<KeyValuePair<AnimationClip, float>> BuildCrouchMotions(LocomotionPlan plan, IReadOnlyDictionary<ClipRole, AnimationClip> clips)
        {
            var motions = new List<KeyValuePair<AnimationClip, float>>
            {
                new KeyValuePair<AnimationClip, float>(clips[ClipRole.CrouchIdle], 0f),
            };

            if (plan.HasCrouchWalk)
            {
                motions.Add(new KeyValuePair<AnimationClip, float>(clips[ClipRole.CrouchWalk], plan.CrouchWalkThreshold));
            }

            return motions;
        }

        private static AnimatorState AddBlendState(
            AnimatorController controller,
            AnimatorStateMachine machine,
            string name,
            string parameter,
            Vector3 position,
            List<KeyValuePair<AnimationClip, float>> motions)
        {
            var tree = new BlendTree
            {
                name = name,
                blendType = BlendTreeType.Simple1D,
                blendParameter = parameter,
                useAutomaticThresholds = false,
            };

            AssetDatabase.AddObjectToAsset(tree, controller);
            foreach (var pair in motions)
            {
                tree.AddChild(pair.Key, pair.Value);
            }

            var state = machine.AddState(name, position);
            state.motion = tree;
            return state;
        }

        private static void AddAirStates(
            AnimatorController controller,
            AnimatorStateMachine machine,
            LocomotionPlan plan,
            IReadOnlyDictionary<ClipRole, AnimationClip> clips,
            AnimatorState locomotion,
            AnimatorState crouch)
        {
            AnimatorState jump = plan.HasJump ? AddClipState(machine, "Jump", clips[ClipRole.Jump], new Vector3(550f, -60f, 0f)) : null;
            AnimatorState fall = plan.HasFall ? AddClipState(machine, "Fall", clips[ClipRole.Fall], new Vector3(550f, 0f, 0f)) : null;
            AnimatorState land = plan.HasLand ? AddClipState(machine, "Land", clips[ClipRole.Land], new Vector3(550f, 60f, 0f)) : null;

            var ground = new List<AnimatorState> { locomotion };
            if (crouch != null)
            {
                ground.Add(crouch);
            }

            // The jump goes first: leaving the ground by jumping must not be taken for a fall.
            if (jump != null)
            {
                foreach (var state in ground)
                {
                    Connect(state, jump, false, 0f).AddCondition(AnimatorConditionMode.If, 0f, CharacterAnimatorParameters.Jump);
                }
            }

            if (fall != null)
            {
                foreach (var state in ground)
                {
                    var toFall = Connect(state, fall, false, 0f);
                    toFall.AddCondition(AnimatorConditionMode.IfNot, 0f, CharacterAnimatorParameters.Grounded);
                    toFall.AddCondition(AnimatorConditionMode.Less, -0.5f, CharacterAnimatorParameters.VerticalSpeed);
                }
            }

            var afterAir = land ?? locomotion;
            if (jump != null)
            {
                if (fall != null)
                {
                    var toFall = Connect(jump, fall, false, 0f);
                    toFall.AddCondition(AnimatorConditionMode.IfNot, 0f, CharacterAnimatorParameters.Grounded);
                    toFall.AddCondition(AnimatorConditionMode.Less, 0f, CharacterAnimatorParameters.VerticalSpeed);
                }

                var landFromJump = Connect(jump, afterAir, false, 0f);
                landFromJump.AddCondition(AnimatorConditionMode.If, 0f, CharacterAnimatorParameters.Grounded);
                landFromJump.AddCondition(AnimatorConditionMode.Less, 0.1f, CharacterAnimatorParameters.VerticalSpeed);
            }

            if (fall != null)
            {
                Connect(fall, afterAir, false, 0f).AddCondition(AnimatorConditionMode.If, 0f, CharacterAnimatorParameters.Grounded);
            }

            if (land != null)
            {
                Connect(land, locomotion, true, 0.9f);
            }
        }

        private static void AddActions(
            AnimatorStateMachine machine,
            LocomotionPlan plan,
            IReadOnlyDictionary<ClipRole, AnimationClip> clips,
            AnimatorState locomotion)
        {
            var y = 140f;
            foreach (var action in plan.Actions)
            {
                var state = AddClipState(machine, action.ToString(), clips[action], new Vector3(250f, y, 0f));
                y += 60f;

                var enter = machine.AddAnyStateTransition(state);
                enter.hasExitTime = false;
                enter.duration = 0.1f;
                enter.canTransitionToSelf = false;
                enter.AddCondition(AnimatorConditionMode.If, 0f, action.ToString());

                // A character that dies stays down.
                if (action != ClipRole.Death)
                {
                    Connect(state, locomotion, true, 0.9f);
                }
            }
        }

        private static AnimatorState AddClipState(AnimatorStateMachine machine, string name, AnimationClip clip, Vector3 position)
        {
            var state = machine.AddState(name, position);
            state.motion = clip;
            return state;
        }

        private static AnimatorStateTransition Connect(AnimatorState from, AnimatorState to, bool useExitTime, float exitTime)
        {
            var transition = from.AddTransition(to);
            transition.hasExitTime = useExitTime;
            transition.exitTime = exitTime;
            transition.duration = TransitionTime;
            return transition;
        }
    }
}
