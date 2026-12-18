using UnityEngine;

namespace Studio.Runtime.GameFeel
{
    /// <summary>One frame of camera shake: how far to move and how much to turn, in degrees.</summary>
    public readonly struct ShakeSample
    {
        public ShakeSample(Vector3 position, Vector3 eulerAngles)
        {
            Position = position;
            EulerAngles = eulerAngles;
        }

        public Vector3 Position { get; }

        /// <summary>Pitch, yaw and roll, in degrees.</summary>
        public Vector3 EulerAngles { get; }

        public static ShakeSample None => new ShakeSample(Vector3.zero, Vector3.zero);
    }

    /// <summary>
    /// The maths of the camera shake, separate from the component so it can be tested. It follows the "trauma" model: a
    /// value from 0 to 1 that grows with every hit and falls over time, and a shake that grows with its square (or higher
    /// power), so small hits barely move the camera and big ones throw it.
    /// </summary>
    public static class ShakeMath
    {
        /// <summary>Adds to the trauma, never above 1 and never below 0.</summary>
        public static float AddTrauma(float current, float amount)
        {
            return Mathf.Clamp01(current + Mathf.Max(0f, amount));
        }

        /// <summary>Lowers the trauma at a fixed rate per second, never below 0.</summary>
        public static float Decay(float trauma, float decayPerSecond, float deltaTime)
        {
            return Mathf.Max(0f, trauma - Mathf.Max(0f, decayPerSecond) * Mathf.Max(0f, deltaTime));
        }

        /// <summary>The strength of the shake, 0 to 1, for a trauma. A power of 2 is the usual choice.</summary>
        public static float Strength(float trauma, float exponent)
        {
            return Mathf.Pow(Mathf.Clamp01(trauma), Mathf.Max(1f, exponent));
        }

        /// <summary>Smooth noise between -1 and 1. Each <paramref name="channel"/> gives a different, repeatable sequence.</summary>
        public static float Noise(float time, float frequency, int channel, int seed)
        {
            var x = time * Mathf.Max(0f, frequency) + seed * 13.37f;
            var y = channel * 17.31f + 0.5f;
            return Mathf.PerlinNoise(x, y) * 2f - 1f;
        }

        public static ShakeSample Evaluate(float trauma, float exponent, float time, float frequency, Vector3 maxOffset, Vector3 maxAngle, int seed)
        {
            var strength = Strength(trauma, exponent);
            if (strength <= 0f)
            {
                return ShakeSample.None;
            }

            var position = new Vector3(
                maxOffset.x * strength * Noise(time, frequency, 0, seed),
                maxOffset.y * strength * Noise(time, frequency, 1, seed),
                maxOffset.z * strength * Noise(time, frequency, 2, seed));
            var angles = new Vector3(
                maxAngle.x * strength * Noise(time, frequency, 3, seed),
                maxAngle.y * strength * Noise(time, frequency, 4, seed),
                maxAngle.z * strength * Noise(time, frequency, 5, seed));
            return new ShakeSample(position, angles);
        }
    }
}
