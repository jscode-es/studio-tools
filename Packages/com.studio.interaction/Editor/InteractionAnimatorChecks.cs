using System.Collections.Generic;
using Studio.Runtime.Interaction;
using UnityEditor.Animations;
using UnityEngine;

namespace Studio.Editor.Modules.InteractionSystem
{
    /// <summary>What the checks need to know about an Interaction Animator, gathered once so the rules can be tested without Unity objects.</summary>
    public readonly struct InteractionAnimatorFacts
    {
        public InteractionAnimatorFacts(
            bool hasInteractor,
            bool hasController,
            bool isHumanoid,
            bool useHandIk,
            bool ikPassEnabled,
            PoseDriveMode mode,
            bool controllerHasTrigger,
            int poseCount,
            int missingStates)
        {
            HasInteractor = hasInteractor;
            HasController = hasController;
            IsHumanoid = isHumanoid;
            UseHandIk = useHandIk;
            IkPassEnabled = ikPassEnabled;
            Mode = mode;
            ControllerHasTrigger = controllerHasTrigger;
            PoseCount = poseCount;
            MissingStates = missingStates;
        }

        public bool HasInteractor { get; }

        public bool HasController { get; }

        public bool IsHumanoid { get; }

        public bool UseHandIk { get; }

        public bool IkPassEnabled { get; }

        public PoseDriveMode Mode { get; }

        public bool ControllerHasTrigger { get; }

        public int PoseCount { get; }

        public int MissingStates { get; }
    }

    /// <summary>Finds an Interaction Animator that is set up in a way that cannot work or will surprise someone.</summary>
    public static class InteractionAnimatorChecks
    {
        public static List<InteractionIssue> Evaluate(InteractionAnimatorFacts facts)
        {
            var issues = new List<InteractionIssue>();

            if (!facts.HasInteractor)
            {
                issues.Add(new InteractionIssue(IssueSeverity.Error, "There is no Interactor on this object or a parent, so no pose can ever start. Put this component on the model of the player."));
            }

            if (!facts.HasController)
            {
                issues.Add(new InteractionIssue(IssueSeverity.Warning, "The Animator has no Controller. Without one the interaction happens at once, with no pose."));
            }
            else if (facts.Mode == PoseDriveMode.Parameters && !facts.ControllerHasTrigger)
            {
                issues.Add(new InteractionIssue(IssueSeverity.Warning, "The Controller has no trigger with the name set in Trigger Parameter. The interaction will happen at once, with no pose."));
            }

            if (facts.Mode == PoseDriveMode.States)
            {
                if (facts.PoseCount == 0)
                {
                    issues.Add(new InteractionIssue(IssueSeverity.Warning, "No pose is listed. Add a state name for at least one height."));
                }
                else if (facts.HasController && facts.MissingStates > 0)
                {
                    issues.Add(new InteractionIssue(IssueSeverity.Warning, facts.MissingStates + " of the listed states are not in the Controller. Check the names."));
                }
            }

            if (facts.UseHandIk)
            {
                if (!facts.IsHumanoid)
                {
                    issues.Add(new InteractionIssue(IssueSeverity.Info, "Hand IK needs a humanoid avatar. With this one it is ignored and only the animation plays."));
                }
                else if (facts.HasController && !facts.IkPassEnabled)
                {
                    issues.Add(new InteractionIssue(IssueSeverity.Warning, "No layer of the Controller has IK Pass turned on, so the hand will not move to the point. Turn it on in the layer settings."));
                }
            }

            return issues;
        }

        /// <summary>Reads the facts from a component and the controller of its Animator.</summary>
        public static InteractionAnimatorFacts Gather(InteractionAnimator component)
        {
            var animator = component.GetComponent<Animator>();
            var controller = ResolveController(animator != null ? animator.runtimeAnimatorController : null);
            var hasController = controller != null;
            var isHumanoid = animator != null && animator.avatar != null && animator.avatar.isHuman;

            var hasTrigger = false;
            var ikPass = false;
            var missing = 0;
            if (hasController)
            {
                hasTrigger = HasTrigger(controller, component.TriggerParameter);
                ikPass = AnyIkPass(controller);

                var states = new HashSet<string>();
                CollectStateNames(controller, states);
                var poses = component.Poses;
                for (var i = 0; i < poses.Count; i++)
                {
                    if (!string.IsNullOrWhiteSpace(poses[i].state) && !states.Contains(poses[i].state))
                    {
                        missing++;
                    }
                }
            }

            var poseCount = 0;
            var entries = component.Poses;
            for (var i = 0; i < entries.Count; i++)
            {
                if (!string.IsNullOrWhiteSpace(entries[i].state))
                {
                    poseCount++;
                }
            }

            return new InteractionAnimatorFacts(
                component.Interactor != null,
                hasController,
                isHumanoid,
                component.UseHandIk,
                ikPass,
                component.Mode,
                hasTrigger,
                poseCount,
                missing);
        }

        public static List<InteractionIssue> Evaluate(InteractionAnimator component)
        {
            return component == null ? new List<InteractionIssue>() : Evaluate(Gather(component));
        }

        private static AnimatorController ResolveController(RuntimeAnimatorController runtime)
        {
            // An override controller points at the controller it overrides.
            for (var depth = 0; depth < 8 && runtime != null; depth++)
            {
                var controller = runtime as AnimatorController;
                if (controller != null)
                {
                    return controller;
                }

                var overrideController = runtime as AnimatorOverrideController;
                runtime = overrideController != null ? overrideController.runtimeAnimatorController : null;
            }

            return null;
        }

        private static bool HasTrigger(AnimatorController controller, string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return false;
            }

            var parameters = controller.parameters;
            for (var i = 0; i < parameters.Length; i++)
            {
                if (parameters[i].name == name && parameters[i].type == AnimatorControllerParameterType.Trigger)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool AnyIkPass(AnimatorController controller)
        {
            var layers = controller.layers;
            for (var i = 0; i < layers.Length; i++)
            {
                if (layers[i].iKPass)
                {
                    return true;
                }
            }

            return false;
        }

        private static void CollectStateNames(AnimatorController controller, HashSet<string> names)
        {
            var layers = controller.layers;
            for (var i = 0; i < layers.Length; i++)
            {
                CollectStateNames(layers[i].stateMachine, names, 0);
            }
        }

        private static void CollectStateNames(AnimatorStateMachine machine, HashSet<string> names, int depth)
        {
            if (machine == null || depth > 8)
            {
                return;
            }

            var states = machine.states;
            for (var i = 0; i < states.Length; i++)
            {
                if (states[i].state != null)
                {
                    names.Add(states[i].state.name);
                }
            }

            var children = machine.stateMachines;
            for (var i = 0; i < children.Length; i++)
            {
                CollectStateNames(children[i].stateMachine, names, depth + 1);
            }
        }
    }
}
