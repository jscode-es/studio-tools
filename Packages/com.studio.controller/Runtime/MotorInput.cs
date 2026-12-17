using UnityEngine;

namespace Studio.Runtime.Controller
{
    /// <summary>What the motor needs to know about the player's wishes in one step.</summary>
    public struct MotorInput
    {
        /// <summary>Wanted walking direction in world space. Length 0 to 1, horizontal.</summary>
        public Vector3 DesiredDirection;

        public bool Sprint;
        public bool Crouch;
        public bool JumpHeld;
        public bool JumpPressed;

        /// <summary>False when something is right above the head, so the player cannot stand up.</summary>
        public bool CanStand;
    }

    /// <summary>What the world says about the floor below the player.</summary>
    public struct GroundInfo
    {
        public bool Grounded;
        public Vector3 Normal;

        public GroundInfo(bool grounded, Vector3 normal)
        {
            Grounded = grounded;
            Normal = normal;
        }

        public static GroundInfo Flat => new GroundInfo(true, Vector3.up);

        public static GroundInfo InAir => new GroundInfo(false, Vector3.up);
    }

    /// <summary>The outcome of one motor step.</summary>
    public struct MotorResult
    {
        /// <summary>Velocity to move with, in metres per second.</summary>
        public Vector3 Velocity;

        public bool Jumped;
        public bool Landed;
    }
}
