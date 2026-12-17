using UnityEngine;

namespace Studio.Runtime.Controller
{
    /// <summary>Pure helpers for the player camera: looking, orbiting, smoothing and fitting against walls.</summary>
    public static class CameraMath
    {
        public static float ClampPitch(float pitch, float min, float max)
        {
            return Mathf.Clamp(pitch, Mathf.Min(min, max), Mathf.Max(min, max));
        }

        /// <summary>The offset from the pivot to a camera that orbits at an angle. Pitch looks down when positive.</summary>
        public static Vector3 OrbitOffset(float pitch, float yaw, float distance)
        {
            return Quaternion.Euler(pitch, yaw, 0f) * new Vector3(0f, 0f, -distance);
        }

        /// <summary>
        /// Frame-rate independent smoothing. <paramref name="smoothing"/> is the time constant in seconds; 0 or less
        /// jumps straight to the target.
        /// </summary>
        public static Vector3 Damp(Vector3 current, Vector3 target, float smoothing, float deltaTime)
        {
            if (smoothing <= 0f || deltaTime <= 0f)
            {
                return target;
            }

            var t = 1f - Mathf.Exp(-deltaTime / smoothing);
            return Vector3.Lerp(current, target, t);
        }

        /// <summary>Adds the mouse and stick look to the angles, honouring sensitivity, inversion and the pitch limits.</summary>
        public static void ApplyLook(ref float yaw, ref float pitch, Vector2 mouseDelta, Vector2 stick, CameraSettings settings, float deltaTime)
        {
            var yawDelta = mouseDelta.x * settings.MouseSensitivity + stick.x * settings.StickSpeed * deltaTime;
            var pitchDelta = mouseDelta.y * settings.MouseSensitivity + stick.y * settings.StickSpeed * deltaTime;

            yaw += yawDelta;
            pitch += settings.InvertY ? pitchDelta : -pitchDelta;
            pitch = ClampPitch(pitch, settings.MinPitch, settings.MaxPitch);
        }

        /// <summary>How far the camera sits from its pivot after a collision check against the world.</summary>
        public static float FitDistance(float desired, bool hit, float hitDistance, float minDistance)
        {
            if (!hit)
            {
                return desired;
            }

            return Mathf.Clamp(hitDistance, Mathf.Min(minDistance, desired), desired);
        }
    }
}
