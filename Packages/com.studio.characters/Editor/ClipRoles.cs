namespace Studio.Editor.Modules.CharacterSetup
{
    /// <summary>What each role needs: does it loop, and the trigger an action uses in the Animator.</summary>
    public static class ClipRoles
    {
        /// <summary>True for roles that must loop, false for one-shot roles and null when the clip should be left alone.</summary>
        public static bool? ExpectedLoop(ClipRole role)
        {
            switch (role)
            {
                case ClipRole.Idle:
                case ClipRole.Walk:
                case ClipRole.Run:
                case ClipRole.CrouchIdle:
                case ClipRole.CrouchWalk:
                case ClipRole.Fall:
                    return true;
                case ClipRole.Jump:
                case ClipRole.Land:
                case ClipRole.Attack:
                case ClipRole.Hit:
                case ClipRole.Death:
                case ClipRole.Interact:
                    return false;
                default:
                    return null;
            }
        }

        /// <summary>Whether a role is played on demand through an Animator trigger.</summary>
        public static bool IsAction(ClipRole role)
        {
            return role == ClipRole.Attack || role == ClipRole.Hit || role == ClipRole.Death || role == ClipRole.Interact;
        }
    }
}
