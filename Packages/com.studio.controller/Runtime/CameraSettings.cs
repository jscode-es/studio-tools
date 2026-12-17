using System;
using UnityEngine;

namespace Studio.Runtime.Controller
{
    /// <summary>How the camera of a player behaves. Angles in degrees, distances in metres.</summary>
    [Serializable]
    public sealed class CameraSettings
    {
        public float FieldOfView = 70f;

        [Tooltip("Height of the point the camera looks at (or the eyes, in first person), above the player's feet.")]
        public float PivotHeight = 1.6f;

        [Tooltip("Distance from the pivot. Not used in first person.")]
        public float Distance = 4f;

        [Tooltip("Sideways offset of the pivot (over-the-shoulder), in third person.")]
        public float ShoulderOffset;

        [Tooltip("Starting pitch, and the fixed one for top-down, isometric and side-scroller.")]
        public float Pitch = 15f;

        [Tooltip("Starting yaw, and the fixed one for top-down, isometric and side-scroller.")]
        public float Yaw;

        public float MinPitch = -70f;
        public float MaxPitch = 80f;

        [Tooltip("Degrees per pixel of mouse movement.")]
        public float MouseSensitivity = 0.1f;

        [Tooltip("Degrees per second at full stick.")]
        public float StickSpeed = 180f;

        public bool InvertY;

        [Tooltip("Seconds the camera takes to catch up with the player (0 = instant).")]
        public float FollowSmoothing = 0.08f;

        [Tooltip("Radius used to keep the third-person camera out of walls.")]
        public float CollisionRadius = 0.25f;

        public bool Orthographic;
        public float OrthographicSize = 6f;

        /// <summary>The recommended camera for each kind of player.</summary>
        public static CameraSettings ForKind(PlayerKind kind)
        {
            switch (kind)
            {
                case PlayerKind.FirstPerson:
                    return new CameraSettings { FieldOfView = 80f, PivotHeight = 1.65f, Distance = 0f, Pitch = 0f, MinPitch = -85f, MaxPitch = 85f, FollowSmoothing = 0f };
                case PlayerKind.TopDown:
                    return new CameraSettings { FieldOfView = 50f, PivotHeight = 1f, Distance = 18f, Pitch = 80f, Yaw = 0f, FollowSmoothing = 0.15f };
                case PlayerKind.Isometric:
                    return new CameraSettings { FieldOfView = 30f, PivotHeight = 1f, Distance = 25f, Pitch = 35f, Yaw = 45f, FollowSmoothing = 0.15f, Orthographic = true, OrthographicSize = 6f };
                case PlayerKind.SideScroller:
                    return new CameraSettings { FieldOfView = 45f, PivotHeight = 1.5f, Distance = 12f, Pitch = 5f, Yaw = 0f, FollowSmoothing = 0.2f };
                default:
                    return new CameraSettings { FieldOfView = 65f, PivotHeight = 1.6f, Distance = 4f, Pitch = 15f, MinPitch = -40f, MaxPitch = 70f, ShoulderOffset = 0.4f };
            }
        }
    }
}
