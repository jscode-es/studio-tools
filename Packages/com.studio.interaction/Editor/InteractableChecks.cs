using System.Collections.Generic;
using Studio.Runtime.Interaction;
using UnityEngine;

namespace Studio.Editor.Modules.InteractionSystem
{
    /// <summary>Finds interactables that are set up in a way that cannot work or will surprise someone.</summary>
    public static class InteractableChecks
    {
        private const float LongHoldSeconds = 5f;
        private const int IgnoreRaycastLayer = 2;

        public static List<InteractionIssue> Evaluate(Interactable interactable)
        {
            var issues = new List<InteractionIssue>();
            if (interactable == null)
            {
                return issues;
            }

            CheckCollider(interactable, issues);
            CheckKeys(interactable, issues);
            CheckKind(interactable, issues);
            CheckPoints(interactable, issues);

            if (interactable.HoldDuration > LongHoldSeconds)
            {
                issues.Add(new InteractionIssue(IssueSeverity.Warning, "The hold lasts more than " + LongHoldSeconds + " seconds. Players will think it is broken."));
            }

            return issues;
        }

        public static IssueSeverity Worst(IReadOnlyList<InteractionIssue> issues)
        {
            var worst = IssueSeverity.Info;
            for (var i = 0; i < issues.Count; i++)
            {
                if (issues[i].Severity > worst)
                {
                    worst = issues[i].Severity;
                }
            }

            return worst;
        }

        public static bool HasProblems(IReadOnlyList<InteractionIssue> issues)
        {
            for (var i = 0; i < issues.Count; i++)
            {
                if (issues[i].Severity >= IssueSeverity.Warning)
                {
                    return true;
                }
            }

            return false;
        }

        private static void CheckCollider(Interactable interactable, List<InteractionIssue> issues)
        {
            var collider = interactable.GetComponentInChildren<Collider>(true);
            if (collider == null)
            {
                issues.Add(new InteractionIssue(IssueSeverity.Error, "It has no collider, so the player can never detect it. Add one to this object or a child."));
                return;
            }

            if (interactable.gameObject.layer == IgnoreRaycastLayer && collider.gameObject == interactable.gameObject)
            {
                issues.Add(new InteractionIssue(IssueSeverity.Warning, "It is on the Ignore Raycast layer. Aiming at it may not work."));
            }
        }

        private static void CheckPoints(Interactable interactable, List<InteractionIssue> issues)
        {
            var points = interactable.GetComponentsInChildren<InteractionPoint>(true);
            if (points.Length == 0)
            {
                return;
            }

            var anyEnabled = false;
            for (var i = 0; i < points.Length; i++)
            {
                if (points[i].isActiveAndEnabled)
                {
                    anyEnabled = true;
                    break;
                }
            }

            if (!anyEnabled && interactable.isActiveAndEnabled)
            {
                issues.Add(new InteractionIssue(IssueSeverity.Warning, "Every interaction point is disabled, so the player can never use this object."));
            }
        }

        private static void CheckKeys(Interactable interactable, List<InteractionIssue> issues)
        {
            var keys = interactable.RequiredKeys;
            for (var i = 0; i < keys.Count; i++)
            {
                if (string.IsNullOrWhiteSpace(keys[i]))
                {
                    issues.Add(new InteractionIssue(IssueSeverity.Warning, "A required key has no name. Empty keys are ignored."));
                    break;
                }
            }

            if (interactable.ConsumeKeys && !HasAnyKey(keys))
            {
                issues.Add(new InteractionIssue(IssueSeverity.Info, "Consume Keys is on but no key is required."));
            }
        }

        private static void CheckKind(Interactable interactable, List<InteractionIssue> issues)
        {
            switch (interactable.Kind)
            {
                case InteractionKind.Door:
                case InteractionKind.Lever:
                    CheckMotion(interactable, issues);
                    break;
                case InteractionKind.Pickup:
                    CheckPickup(interactable, issues);
                    break;
                case InteractionKind.Custom:
                case InteractionKind.Talk:
                    if (interactable.OnInteracted.GetPersistentEventCount() == 0 && !HasSound(interactable))
                    {
                        issues.Add(new InteractionIssue(IssueSeverity.Warning, "Nothing is connected to On Interacted, so using it does nothing (unless your own code listens to it)."));
                    }

                    break;
            }
        }

        private static void CheckMotion(Interactable interactable, List<InteractionIssue> issues)
        {
            var moves = interactable.MotionStyle == MotionStyle.Rotate
                ? interactable.MotionRotation != Vector3.zero
                : interactable.MotionOffset != Vector3.zero;
            if (!moves)
            {
                issues.Add(new InteractionIssue(IssueSeverity.Warning, "The " + interactable.MotionStyle + " amount is zero, so nothing will move."));
            }

            if (interactable.Kind == InteractionKind.Lever && !interactable.HasExplicitMotionTarget)
            {
                issues.Add(new InteractionIssue(IssueSeverity.Info, "No handle is assigned, so the whole object will move. Assign the handle in Motion Target."));
            }
        }

        private static void CheckPickup(Interactable interactable, List<InteractionIssue> issues)
        {
            if (string.IsNullOrWhiteSpace(interactable.PickupKey) && interactable.OnInteracted.GetPersistentEventCount() == 0)
            {
                issues.Add(new InteractionIssue(IssueSeverity.Warning, "The pickup gives no key and has no event, so taking it gives nothing."));
            }

            var saveState = OptionalTypes.Find(OptionalTypes.SaveStateComponent);
            if (interactable.DestroyOnPickup && saveState != null && interactable.GetComponent(saveState) != null)
            {
                issues.Add(new InteractionIssue(IssueSeverity.Warning, "Destroy On Pickup is on, but this pickup is saved. Turn it off so the save can bring it back."));
            }
        }

        private static bool HasAnyKey(IReadOnlyList<string> keys)
        {
            for (var i = 0; i < keys.Count; i++)
            {
                if (!string.IsNullOrWhiteSpace(keys[i]))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasSound(Interactable interactable)
        {
            var sound = OptionalTypes.Find(OptionalTypes.SoundComponent);
            return sound != null && interactable.GetComponent(sound) != null;
        }
    }
}
