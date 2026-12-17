using System.Collections.Generic;

namespace Studio.Runtime.Sound
{
    /// <summary>What the pool needs to know about a playing voice to decide whether to replace it.</summary>
    public readonly struct VoiceSnapshot
    {
        public VoiceSnapshot(int priority, float volume, float age)
        {
            Priority = priority;
            Volume = volume;
            Age = age;
        }

        /// <summary>0 is the most important and 256 the least, like Unity's AudioSource priority.</summary>
        public int Priority { get; }

        public float Volume { get; }

        /// <summary>Seconds since it started.</summary>
        public float Age { get; }
    }

    /// <summary>Decides which playing voice makes room for a new sound when the pool is full.</summary>
    public static class VoiceStealing
    {
        /// <summary>
        /// Index of the voice to replace, or -1 when the new sound must not play. The least important voice goes first
        /// (highest priority number), then the quietest, then the oldest. A voice more important than the new sound is never stolen.
        /// </summary>
        public static int Choose(IReadOnlyList<VoiceSnapshot> voices, int newPriority)
        {
            var best = -1;
            for (var i = 0; i < voices.Count; i++)
            {
                if (best < 0 || IsBetterVictim(voices[i], voices[best]))
                {
                    best = i;
                }
            }

            if (best < 0 || voices[best].Priority < newPriority)
            {
                return -1;
            }

            return best;
        }

        private static bool IsBetterVictim(VoiceSnapshot candidate, VoiceSnapshot current)
        {
            if (candidate.Priority != current.Priority)
            {
                return candidate.Priority > current.Priority;
            }

            if (candidate.Volume != current.Volume)
            {
                return candidate.Volume < current.Volume;
            }

            return candidate.Age > current.Age;
        }
    }
}
