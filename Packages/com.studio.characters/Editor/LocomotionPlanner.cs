using System.Collections.Generic;
using UnityEngine;

namespace Studio.Editor.Modules.CharacterSetup
{
    /// <summary>Decides the shape of the locomotion template from the roles of the clips found. No Unity assets involved.</summary>
    public static class LocomotionPlanner
    {
        /// <param name="roles">The roles that have a clip.</param>
        /// <param name="walkSpeed">Walk speed of the controller, in m/s.</param>
        /// <param name="runSpeed">Run speed of the controller, in m/s.</param>
        /// <param name="crouchSpeed">Crouch walk speed of the controller, in m/s.</param>
        public static LocomotionPlan Plan(IReadOnlyCollection<ClipRole> roles, float walkSpeed, float runSpeed, float crouchSpeed)
        {
            var available = new HashSet<ClipRole>(roles);
            var plan = new LocomotionPlan();

            var run = Mathf.Max(0.01f, runSpeed);
            plan.WalkThreshold = Mathf.Clamp(walkSpeed / run, 0.05f, 0.95f);
            plan.CrouchWalkThreshold = Mathf.Clamp(crouchSpeed / run, 0.05f, 0.95f);

            if (!available.Contains(ClipRole.Idle))
            {
                plan.CanBuild = false;
                plan.Warnings.Add("There is no Idle clip: the locomotion needs one to start from.");
                return plan;
            }

            plan.CanBuild = true;
            plan.HasWalk = available.Contains(ClipRole.Walk);
            plan.HasRun = available.Contains(ClipRole.Run);
            plan.HasJump = available.Contains(ClipRole.Jump);
            plan.HasFall = available.Contains(ClipRole.Fall);
            plan.HasLand = available.Contains(ClipRole.Land);

            if (!plan.HasWalk && !plan.HasRun)
            {
                plan.Warnings.Add("There is no Walk or Run clip: the character will only play Idle.");
            }

            var hasCrouchIdle = available.Contains(ClipRole.CrouchIdle);
            plan.HasCrouch = hasCrouchIdle;
            plan.HasCrouchWalk = hasCrouchIdle && available.Contains(ClipRole.CrouchWalk);
            if (!hasCrouchIdle && available.Contains(ClipRole.CrouchWalk))
            {
                plan.Warnings.Add("There is a crouch walk clip but no crouch idle: crouching is left out.");
            }

            if (!plan.HasJump && !plan.HasFall)
            {
                plan.Warnings.Add("There is no Jump or Fall clip: the character keeps its ground animation in the air.");
            }
            else if (plan.HasJump && !plan.HasFall)
            {
                plan.Warnings.Add("There is a Jump clip but no Fall clip: the jump pose is held while falling.");
            }

            foreach (var role in new[] { ClipRole.Attack, ClipRole.Hit, ClipRole.Death, ClipRole.Interact })
            {
                if (available.Contains(role))
                {
                    plan.Actions.Add(role);
                }
            }

            return plan;
        }
    }
}
