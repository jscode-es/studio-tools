using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Studio.Runtime.Characters;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Studio.Editor.Modules.CharacterSetup.Tests
{
    public sealed class LocomotionControllerBuilderTests
    {
        private const string Folder = "Assets/_StudioCharacterTests";

        private string _path;

        [SetUp]
        public void SetUp()
        {
            if (!AssetDatabase.IsValidFolder(Folder))
            {
                AssetDatabase.CreateFolder("Assets", "_StudioCharacterTests");
            }

            _path = Folder + "/Test.controller";
        }

        [TearDown]
        public void TearDown()
        {
            AssetDatabase.DeleteAsset(Folder);
        }

        private Dictionary<ClipRole, AnimationClip> Clips(params ClipRole[] roles)
        {
            var clips = new Dictionary<ClipRole, AnimationClip>();
            foreach (var role in roles)
            {
                // Real assets, as the clips of a model are: a controller must not point at loose objects.
                var clip = new AnimationClip { name = role.ToString() };
                AssetDatabase.CreateAsset(clip, $"{Folder}/{role}.anim");
                clips[role] = clip;
            }

            return clips;
        }

        private static LocomotionPlan PlanFor(Dictionary<ClipRole, AnimationClip> clips)
        {
            return LocomotionPlanner.Plan(clips.Keys.ToList(), 4f, 7f, 2f);
        }

        private static List<string> StateNames(AnimatorController controller)
        {
            return controller.layers[0].stateMachine.states.Select(state => state.state.name).ToList();
        }

        [Test]
        public void Build_WithoutIdle_ReturnsNull()
        {
            var clips = Clips(ClipRole.Walk);

            var controller = LocomotionControllerBuilder.Build(_path, PlanFor(clips), clips);

            Assert.IsNull(controller);
        }

        [Test]
        public void Build_CreatesTheParametersOfTheTemplate()
        {
            var clips = Clips(ClipRole.Idle, ClipRole.Walk, ClipRole.Run);

            var controller = LocomotionControllerBuilder.Build(_path, PlanFor(clips), clips);

            var names = controller.parameters.Select(parameter => parameter.name).ToList();
            CollectionAssert.IsSubsetOf(
                new[]
                {
                    CharacterAnimatorParameters.Speed,
                    CharacterAnimatorParameters.Grounded,
                    CharacterAnimatorParameters.Crouching,
                    CharacterAnimatorParameters.VerticalSpeed,
                    CharacterAnimatorParameters.Jump,
                },
                names);
        }

        [Test]
        public void Build_GroundedStartsTrue()
        {
            var clips = Clips(ClipRole.Idle);

            var controller = LocomotionControllerBuilder.Build(_path, PlanFor(clips), clips);

            var grounded = controller.parameters.First(parameter => parameter.name == CharacterAnimatorParameters.Grounded);
            Assert.IsTrue(grounded.defaultBool);
        }

        [Test]
        public void Build_LocomotionIsTheDefaultStateWithABlendOnSpeed()
        {
            var clips = Clips(ClipRole.Idle, ClipRole.Walk, ClipRole.Run);

            var controller = LocomotionControllerBuilder.Build(_path, PlanFor(clips), clips);

            var machine = controller.layers[0].stateMachine;
            Assert.AreEqual("Locomotion", machine.defaultState.name);
            var tree = machine.defaultState.motion as BlendTree;
            Assert.IsNotNull(tree);
            Assert.AreEqual(CharacterAnimatorParameters.Speed, tree.blendParameter);
            Assert.AreEqual(3, tree.children.Length);
            Assert.AreEqual(0f, tree.children[0].threshold, 0.001f);
            Assert.AreEqual(4f / 7f, tree.children[1].threshold, 0.001f);
            Assert.AreEqual(1f, tree.children[2].threshold, 0.001f);
        }

        [Test]
        public void Build_OnlyCreatesTheStatesThatHaveClips()
        {
            var clips = Clips(ClipRole.Idle, ClipRole.Walk);

            var controller = LocomotionControllerBuilder.Build(_path, PlanFor(clips), clips);

            CollectionAssert.AreEquivalent(new[] { "Locomotion" }, StateNames(controller));
        }

        [Test]
        public void Build_AddsCrouchAndAirStates()
        {
            var clips = Clips(ClipRole.Idle, ClipRole.CrouchIdle, ClipRole.Jump, ClipRole.Fall, ClipRole.Land);

            var controller = LocomotionControllerBuilder.Build(_path, PlanFor(clips), clips);

            CollectionAssert.AreEquivalent(new[] { "Locomotion", "Crouch", "Jump", "Fall", "Land" }, StateNames(controller));
        }

        [Test]
        public void Build_CrouchTransitionsFollowTheCrouchingParameter()
        {
            var clips = Clips(ClipRole.Idle, ClipRole.CrouchIdle);

            var controller = LocomotionControllerBuilder.Build(_path, PlanFor(clips), clips);

            var machine = controller.layers[0].stateMachine;
            var locomotion = machine.defaultState;
            var toCrouch = locomotion.transitions.Single();
            Assert.AreEqual("Crouch", toCrouch.destinationState.name);
            Assert.AreEqual(CharacterAnimatorParameters.Crouching, toCrouch.conditions.Single().parameter);
            Assert.AreEqual(AnimatorConditionMode.If, toCrouch.conditions.Single().mode);
            Assert.IsFalse(toCrouch.hasExitTime);
        }

        [Test]
        public void Build_ActionsAreTriggersFromAnyState_AndDeathDoesNotComeBack()
        {
            var clips = Clips(ClipRole.Idle, ClipRole.Attack, ClipRole.Death);

            var controller = LocomotionControllerBuilder.Build(_path, PlanFor(clips), clips);

            var machine = controller.layers[0].stateMachine;
            var anyTargets = machine.anyStateTransitions.Select(transition => transition.destinationState.name).ToList();
            CollectionAssert.AreEquivalent(new[] { "Attack", "Death" }, anyTargets);

            var triggers = controller.parameters.Where(parameter => parameter.type == AnimatorControllerParameterType.Trigger).Select(parameter => parameter.name).ToList();
            CollectionAssert.IsSubsetOf(new[] { "Attack", "Death" }, triggers);

            var attack = machine.states.First(state => state.state.name == "Attack").state;
            var death = machine.states.First(state => state.state.name == "Death").state;
            Assert.AreEqual(1, attack.transitions.Length);
            Assert.AreEqual(0, death.transitions.Length);
        }

        [Test]
        public void Build_NeverOverwritesAnExistingController()
        {
            var clips = Clips(ClipRole.Idle);
            var first = LocomotionControllerBuilder.Build(_path, PlanFor(clips), clips);
            var second = LocomotionControllerBuilder.Build(_path, PlanFor(clips), clips);

            Assert.AreNotEqual(AssetDatabase.GetAssetPath(first), AssetDatabase.GetAssetPath(second));
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<AnimatorController>(AssetDatabase.GetAssetPath(first)));
        }

        [Test]
        public void Build_JumpTransitionComesBeforeFall()
        {
            var clips = Clips(ClipRole.Idle, ClipRole.Jump, ClipRole.Fall);

            var controller = LocomotionControllerBuilder.Build(_path, PlanFor(clips), clips);

            var locomotion = controller.layers[0].stateMachine.defaultState;
            Assert.AreEqual("Jump", locomotion.transitions[0].destinationState.name);
            Assert.AreEqual("Fall", locomotion.transitions[1].destinationState.name);
        }
    }
}
