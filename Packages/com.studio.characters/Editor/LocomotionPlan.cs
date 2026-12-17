using System.Collections.Generic;

namespace Studio.Editor.Modules.CharacterSetup
{
    /// <summary>What the generated Animator Controller will contain, decided from the clips that exist.</summary>
    public sealed class LocomotionPlan
    {
        /// <summary>False when something essential is missing (the Idle clip).</summary>
        public bool CanBuild { get; set; }

        public bool HasWalk { get; set; }

        public bool HasRun { get; set; }

        public bool HasCrouch { get; set; }

        public bool HasCrouchWalk { get; set; }

        public bool HasJump { get; set; }

        public bool HasFall { get; set; }

        public bool HasLand { get; set; }

        /// <summary>Position of the walk clip in the locomotion blend (speed divided by the run speed).</summary>
        public float WalkThreshold { get; set; }

        /// <summary>Position of the crouch walk clip in the crouch blend.</summary>
        public float CrouchWalkThreshold { get; set; }

        /// <summary>Actions played through a trigger named after the role.</summary>
        public List<ClipRole> Actions { get; } = new List<ClipRole>();

        public List<string> Warnings { get; } = new List<string>();
    }
}
