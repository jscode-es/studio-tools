namespace Studio.Runtime.Sound
{
    /// <summary>Identifies one playing sound so it can be stopped later. It becomes invalid by itself when the sound ends.</summary>
    public readonly struct SoundHandle
    {
        internal SoundHandle(int voice, int serial)
        {
            Voice = voice;
            Serial = serial;
        }

        internal int Voice { get; }

        internal int Serial { get; }

        /// <summary>False for a handle that never played (event without clips, cooldown, no free voice...).</summary>
        public bool IsValid => Serial != 0;

        public bool IsPlaying => IsValid && StudioAudio.IsPlaying(this);

        /// <summary>Stops the sound, fading it out over <paramref name="fadeSeconds"/> when above 0.</summary>
        public void Stop(float fadeSeconds = 0f)
        {
            if (IsValid)
            {
                StudioAudio.Stop(this, fadeSeconds);
            }
        }
    }
}
