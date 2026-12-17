using System;

namespace Studio.Runtime.UIKit
{
    public enum HealthLevel
    {
        Normal,
        Low,
        Critical,
    }

    /// <summary>The numbers behind <see cref="StudioHealthBar"/>.</summary>
    public static class HealthBarState
    {
        /// <summary>Value divided by maximum, between 0 and 1. A maximum of 0 or less gives 0.</summary>
        public static float Fraction(float value, float maxValue)
        {
            if (maxValue <= 0f || float.IsNaN(value) || float.IsNaN(maxValue))
            {
                return 0f;
            }

            return Math.Min(1f, Math.Max(0f, value / maxValue));
        }

        /// <summary>Critical at or below <paramref name="criticalThreshold"/>, low at or below <paramref name="lowThreshold"/>.</summary>
        public static HealthLevel Classify(float fraction, float lowThreshold, float criticalThreshold)
        {
            if (fraction <= criticalThreshold)
            {
                return HealthLevel.Critical;
            }

            return fraction <= lowThreshold ? HealthLevel.Low : HealthLevel.Normal;
        }
    }
}
