using UnityEngine;

namespace Studio.Runtime.Controller
{
    /// <summary>What the player asked for during one frame, independent of the device that produced it.</summary>
    public struct PlayerInputState
    {
        /// <summary>Movement stick or keys. X is right, Y is forward. Length 0 to 1.</summary>
        public Vector2 Move;

        /// <summary>Mouse movement this frame, in pixels.</summary>
        public Vector2 LookDelta;

        /// <summary>Right stick, from -1 to 1 on each axis.</summary>
        public Vector2 LookStick;

        public bool Sprint;
        public bool Crouch;
        public bool JumpHeld;

        /// <summary>True only in the frame in which the jump button went down.</summary>
        public bool JumpPressed;
    }
}
