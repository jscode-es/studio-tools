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

        /// <summary>The radius to sweep with: it has to fit inside the body of the player, where the sweep starts.</summary>
        public static float SweepRadius(float wanted, float bodyRadius)
        {
            return Mathf.Clamp(Mathf.Min(wanted, bodyRadius * 0.9f), 0.05f, 1f);
        }

        /// <summary>The height closest to the pivot at which a sphere is still inside the body of the player.</summary>
        public static float SafeHeight(float pivotHeight, float bodyHeight, float radius)
        {
            return Mathf.Clamp(pivotHeight, Mathf.Min(radius, bodyHeight * 0.5f), Mathf.Max(bodyHeight - radius, bodyHeight * 0.5f));
        }

        /// <summary>
        /// Comes in at once, because what is beyond <paramref name="free"/> is inside a wall, and goes out little by
        /// little. <paramref name="time"/> is the time constant in seconds.
        /// </summary>
        public static float Return(float current, float free, float time, float deltaTime)
        {
            if (current >= free || time <= 0f)
            {
                return free;
            }

            return deltaTime > 0f ? Mathf.Lerp(current, free, 1f - Mathf.Exp(-deltaTime / time)) : current;
        }

        /// <summary>The furthest near plane whose corners are inside a sphere around the camera.</summary>
        public static float MaxNearClip(float radius, float fieldOfView, float aspect)
        {
            var tall = Mathf.Tan(Mathf.Clamp(fieldOfView, 1f, 179f) * 0.5f * Mathf.Deg2Rad);
            var wide = tall * Mathf.Max(0.01f, aspect);
            return Mathf.Max(0.01f, radius / Mathf.Sqrt(1f + tall * tall + wide * wide));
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
