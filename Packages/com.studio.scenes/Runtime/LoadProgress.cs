using System;

namespace Studio.Runtime.SceneLoading
{
    /// <summary>
    /// Turns the progress of each asynchronous step into one value from 0 to 1. <c>AsyncOperation.progress</c> stops at 0.9
    /// until the scene is activated, so a bar that used it directly would never look finished.
    /// </summary>
    public static class LoadProgress
    {
        /// <summary>The progress of one scene operation, from 0 to 1.</summary>
        public static float Normalize(float operationProgress)
        {
            return Clamp01(operationProgress / 0.9f);
        }

        /// <summary>The overall progress after <paramref name="stepsDone"/> finished steps and a current one at <paramref name="current"/> (0 to 1).</summary>
        public static float Overall(int stepsDone, float current, int totalSteps)
        {
            if (totalSteps <= 0)
            {
                return 1f;
            }

            var done = Math.Max(0, Math.Min(stepsDone, totalSteps));
            if (done >= totalSteps)
            {
                return 1f;
            }

            return Clamp01((done + Clamp01(current)) / totalSteps);
        }

        private static float Clamp01(float value)
        {
            return value < 0f ? 0f : value > 1f ? 1f : value;
        }
    }
}
