using System;

namespace Studio.Runtime.Sound
{
    /// <summary>A minimum and a maximum. Every play picks a random value between them.</summary>
    [Serializable]
    public struct SoundRange
    {
        public float Min;
        public float Max;

        public SoundRange(float min, float max)
        {
            Min = min;
            Max = max;
        }

        public static SoundRange Fixed(float value) => new SoundRange(value, value);

        /// <summary>The value at <paramref name="t"/> (0 gives <see cref="Min"/>, 1 gives <see cref="Max"/>).</summary>
        public float Evaluate(float t)
        {
            var clamped = t < 0f ? 0f : (t > 1f ? 1f : t);
            return Min + ((Max - Min) * clamped);
        }

        /// <summary>The same range with both ends inside [lowest, highest] and Min never above Max.</summary>
        public SoundRange Clamped(float lowest, float highest)
        {
            var min = Math.Min(Math.Max(Min, lowest), highest);
            var max = Math.Min(Math.Max(Max, lowest), highest);
            return min <= max ? new SoundRange(min, max) : new SoundRange(max, max);
        }
    }
}
