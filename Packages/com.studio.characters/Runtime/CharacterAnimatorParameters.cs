namespace Studio.Runtime.Characters
{
    /// <summary>
    /// Names of the Animator parameters of the generated locomotion template. The editor builds the controller with
    /// them and the runtime drivers fill them in, so both always agree.
    /// </summary>
    public static class CharacterAnimatorParameters
    {
        /// <summary>Float. Horizontal speed divided by the run speed (0 standing, 1 running).</summary>
        public const string Speed = "Speed";

        /// <summary>Bool. True while the feet are on the ground.</summary>
        public const string Grounded = "Grounded";

        /// <summary>Bool. True while crouching.</summary>
        public const string Crouching = "Crouching";

        /// <summary>Float. Vertical speed in metres per second, positive going up.</summary>
        public const string VerticalSpeed = "VerticalSpeed";

        /// <summary>Trigger. Fired in the frame of a jump.</summary>
        public const string Jump = "Jump";
    }
}
