namespace Studio.Runtime.Sound
{
    /// <summary>Chooses which variation of a Sound Event plays next.</summary>
    public static class SoundClipPicker
    {
        /// <summary>
        /// Index of the next clip. With <paramref name="avoidRepeat"/> the clip that played last time is skipped,
        /// so a footstep never plays the same variation twice in a row (when there is more than one).
        /// </summary>
        /// <param name="count">Number of variations. 0 or less returns -1.</param>
        /// <param name="lastIndex">Index that played last, or -1.</param>
        /// <param name="random01">A random number in [0, 1).</param>
        public static int Next(int count, int lastIndex, bool avoidRepeat, float random01)
        {
            if (count <= 0)
            {
                return -1;
            }

            var r = random01 < 0f ? 0f : (random01 >= 1f ? 0.999999f : random01);

            if (!avoidRepeat || count == 1 || lastIndex < 0 || lastIndex >= count)
            {
                return (int)(r * count);
            }

            var index = (int)(r * (count - 1));
            return index >= lastIndex ? index + 1 : index;
        }
    }
}
