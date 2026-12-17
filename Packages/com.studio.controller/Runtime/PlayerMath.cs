using UnityEngine;

namespace Studio.Runtime.Controller
{
    /// <summary>Pure helpers that turn input into world directions and body turns. No scene access, so they are testable.</summary>
    public static class PlayerMath
    {
        /// <summary>
        /// The world direction the player wants to walk in, with length 0 to 1. <paramref name="referenceYaw"/> is the
        /// yaw of the camera (or the body in first person) that "forward" is relative to.
        /// </summary>
        public static Vector3 DesiredDirection(PlayerKind kind, Vector2 move, float referenceYaw)
        {
            var local = kind == PlayerKind.SideScroller
                ? new Vector3(move.x, 0f, 0f)
                : new Vector3(move.x, 0f, move.y);

            var world = Quaternion.Euler(0f, referenceYaw, 0f) * local;
            return Vector3.ClampMagnitude(world, 1f);
        }

        /// <summary>Whether the body turns towards where it walks. In first person it follows the camera instead.</summary>
        public static bool FacesMovement(PlayerKind kind)
        {
            return kind != PlayerKind.FirstPerson;
        }

        /// <summary>The yaw (degrees) after turning from <paramref name="currentYaw"/> towards a direction. Stays put when there is no direction.</summary>
        public static float RotateTowards(float currentYaw, Vector3 direction, float turnSpeed, float deltaTime)
        {
            var flat = new Vector3(direction.x, 0f, direction.z);
            if (flat.sqrMagnitude < 0.0001f)
            {
                return currentYaw;
            }

            var target = YawOf(flat);
            return Mathf.MoveTowardsAngle(currentYaw, target, Mathf.Max(0f, turnSpeed) * Mathf.Max(0f, deltaTime));
        }

        /// <summary>The yaw in degrees of a horizontal direction (0 looks along +Z).</summary>
        public static float YawOf(Vector3 forward)
        {
            return Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
        }
    }
}
