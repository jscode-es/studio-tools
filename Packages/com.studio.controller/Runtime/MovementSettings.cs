using System;
using UnityEngine;

namespace Studio.Runtime.Controller
{
    /// <summary>How the player moves. Speeds are in metres per second, times in seconds, angles in degrees.</summary>
    [Serializable]
    public sealed class MovementSettings
    {
        [Header("Speed")]
        public float WalkSpeed = 4f;
        public float RunSpeed = 7f;
        public float CrouchSpeed = 2f;
        public bool CanRun = true;
        public bool CanCrouch = true;

        [Header("Acceleration")]
        [Tooltip("How fast the player reaches the wanted speed (m/s per second).")]
        public float Acceleration = 40f;

        [Tooltip("How fast the player stops when there is no input.")]
        public float Deceleration = 50f;

        [Range(0f, 1f)]
        [Tooltip("How much of the acceleration works in the air (0 = none, 1 = the same as on the ground).")]
        public float AirControl = 0.4f;

        [Tooltip("How fast the body turns towards the direction it moves (degrees per second). Not used in first person.")]
        public float TurnSpeed = 720f;

        [Header("Jump and gravity")]
        [Tooltip("Height of a full jump, in metres.")]
        public float JumpHeight = 1.4f;

        [Tooltip("Gravity, in m/s2 (positive).")]
        public float Gravity = 20f;

        [Tooltip("Extra gravity while falling, for a snappier jump.")]
        public float FallGravityMultiplier = 1.5f;

        public float MaxFallSpeed = 40f;

        [Tooltip("Small push into the ground that keeps the player stuck to slopes and steps.")]
        public float GroundStickSpeed = 2f;

        [Tooltip("Seconds after leaving a ledge in which a jump still works.")]
        public float CoyoteTime = 0.12f;

        [Tooltip("Seconds before landing in which a jump press is remembered.")]
        public float JumpBufferTime = 0.12f;

        [Range(0f, 1f)]
        [Tooltip("Releasing the jump button early multiplies the upward speed by this (1 = no short jumps).")]
        public float JumpCutMultiplier = 0.5f;

        [Range(0, 3)]
        [Tooltip("Extra jumps in the air (1 = double jump).")]
        public int MaxAirJumps;

        [Header("Slopes")]
        [Range(0f, 89f)]
        [Tooltip("Steepest slope the player can walk on. Steeper ones make it slide.")]
        public float MaxSlopeAngle = 45f;

        public float SlideAcceleration = 15f;
        public float SlideMaxSpeed = 10f;

        /// <summary>A copy with every value inside the range the motor supports.</summary>
        public MovementSettings Clamped()
        {
            return new MovementSettings
            {
                WalkSpeed = Mathf.Max(0f, WalkSpeed),
                RunSpeed = Mathf.Max(0f, RunSpeed),
                CrouchSpeed = Mathf.Max(0f, CrouchSpeed),
                CanRun = CanRun,
                CanCrouch = CanCrouch,
                Acceleration = Mathf.Max(0.01f, Acceleration),
                Deceleration = Mathf.Max(0.01f, Deceleration),
                AirControl = Mathf.Clamp01(AirControl),
                TurnSpeed = Mathf.Max(1f, TurnSpeed),
                JumpHeight = Mathf.Max(0f, JumpHeight),
                Gravity = Mathf.Max(0.1f, Gravity),
                FallGravityMultiplier = Mathf.Max(1f, FallGravityMultiplier),
                MaxFallSpeed = Mathf.Max(1f, MaxFallSpeed),
                GroundStickSpeed = Mathf.Max(0f, GroundStickSpeed),
                CoyoteTime = Mathf.Max(0f, CoyoteTime),
                JumpBufferTime = Mathf.Max(0f, JumpBufferTime),
                JumpCutMultiplier = Mathf.Clamp01(JumpCutMultiplier),
                MaxAirJumps = Mathf.Clamp(MaxAirJumps, 0, 3),
                MaxSlopeAngle = Mathf.Clamp(MaxSlopeAngle, 0f, 89f),
                SlideAcceleration = Mathf.Max(0f, SlideAcceleration),
                SlideMaxSpeed = Mathf.Max(0f, SlideMaxSpeed),
            };
        }
    }

    /// <summary>The body of the player: the capsule the physics uses.</summary>
    [Serializable]
    public sealed class CapsuleSettings
    {
        public float Height = 1.8f;
        public float CrouchHeight = 1.1f;
        public float Radius = 0.35f;

        [Tooltip("Highest step the player climbs without jumping.")]
        public float StepHeight = 0.35f;

        public float SkinWidth = 0.03f;

        [Tooltip("How fast the capsule changes height when crouching (metres per second).")]
        public float CrouchTransitionSpeed = 6f;

        [Tooltip("How far below the feet the ground is still counted as ground.")]
        public float GroundProbeDistance = 0.12f;

        public CapsuleSettings Clamped()
        {
            var radius = Mathf.Clamp(Radius, 0.1f, 2f);
            var height = Mathf.Max(radius * 2f + 0.05f, Height);
            return new CapsuleSettings
            {
                Height = height,
                CrouchHeight = Mathf.Clamp(CrouchHeight, radius * 2f + 0.05f, height),
                Radius = radius,
                StepHeight = Mathf.Clamp(StepHeight, 0f, height - radius * 2f),
                SkinWidth = Mathf.Clamp(SkinWidth, 0.001f, radius * 0.5f),
                CrouchTransitionSpeed = Mathf.Max(0.1f, CrouchTransitionSpeed),
                GroundProbeDistance = Mathf.Clamp(GroundProbeDistance, 0.01f, 1f),
            };
        }
    }
}
