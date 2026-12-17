using UnityEngine;

namespace Studio.Runtime.Sound
{
    /// <summary>
    /// The one entry point for game audio. Everything works without any setup: the first call creates the pool of sources.
    /// Sounds only play in Play Mode and in builds.
    /// </summary>
    /// <example>
    /// <code>
    /// StudioAudio.Play(footstep);                       // 2D, one line
    /// StudioAudio.Play(explosion, transform.position);  // positioned in the world
    /// StudioAudio.PlayMusic(levelTheme);                // crossfades from the current music
    /// StudioAudio.SetBusVolume(SoundBus.Music, 0.5f);   // options menu slider
    /// </code>
    /// </example>
    public static class StudioAudio
    {
        private const string MasterKey = "Studio.Audio.Master";
        private const string BusKeyPrefix = "Studio.Audio.Bus.";

        private static StudioAudioRunner s_runner;
        private static BusVolumes s_volumes;
        private static StudioAudioSettings s_settings;
        private static bool s_settingsLoaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            // With Enter Play Mode Options (no domain reload) statics survive between plays.
            s_runner = null;
            s_volumes = null;
            s_settings = null;
            s_settingsLoaded = false;
        }

        // ---- Playing ----

        /// <summary>Plays a Sound Event as a 2D sound. Returns a handle that can stop it; invalid when nothing played.</summary>
        public static SoundHandle Play(SoundEvent soundEvent, float volumeScale = 1f)
        {
            return PlayInternal(soundEvent, Vector3.zero, null, volumeScale);
        }

        /// <summary>Plays a Sound Event at a position in the world.</summary>
        public static SoundHandle Play(SoundEvent soundEvent, Vector3 position, float volumeScale = 1f)
        {
            return PlayInternal(soundEvent, position, null, volumeScale);
        }

        /// <summary>Plays a Sound Event that follows a transform until it ends or the transform is destroyed.</summary>
        public static SoundHandle Play(SoundEvent soundEvent, Transform follow, float volumeScale = 1f)
        {
            return PlayInternal(soundEvent, Vector3.zero, follow, volumeScale);
        }

        public static bool IsPlaying(SoundHandle handle)
        {
            return s_runner != null && s_runner.IsPlaying(handle);
        }

        public static void Stop(SoundHandle handle, float fadeSeconds = 0f)
        {
            if (s_runner != null)
            {
                s_runner.Stop(handle, fadeSeconds);
            }
        }

        /// <summary>Stops every sound. The music keeps playing unless <paramref name="includeMusic"/> is true.</summary>
        public static void StopAll(bool includeMusic = false)
        {
            if (s_runner != null)
            {
                s_runner.StopAll(includeMusic);
            }
        }

        // ---- Music ----

        /// <summary>
        /// Plays a music track, crossfading from the current one. Playing the track that is already playing does nothing.
        /// The event's volume range is averaged and its loop flag is used.
        /// </summary>
        /// <param name="fadeSeconds">Crossfade time. A negative value uses the one from the settings.</param>
        public static void PlayMusic(SoundEvent soundEvent, float fadeSeconds = -1f)
        {
            var runner = EnsureRunner();
            if (runner == null || soundEvent == null)
            {
                return;
            }

            var last = -1;
            var clip = soundEvent.PickClip(ref last, Random.value);
            var volume = soundEvent.Volume.Evaluate(0.5f);
            runner.PlayMusic(clip, volume, soundEvent.Loop, ResolveFade(fadeSeconds));
        }

        /// <summary>Plays a music clip that loops by default.</summary>
        public static void PlayMusic(AudioClip clip, float fadeSeconds = -1f, bool loop = true, float volume = 1f)
        {
            var runner = EnsureRunner();
            if (runner != null)
            {
                runner.PlayMusic(clip, Mathf.Clamp01(volume), loop, ResolveFade(fadeSeconds));
            }
        }

        public static void StopMusic(float fadeSeconds = -1f)
        {
            if (s_runner != null)
            {
                s_runner.StopMusic(ResolveFade(fadeSeconds));
            }
        }

        /// <summary>The clip of the music that is playing (or fading in), or null.</summary>
        public static AudioClip CurrentMusic => s_runner != null ? s_runner.CurrentMusic : null;

        /// <summary>Sounds playing right now, not counting the music.</summary>
        public static int ActiveVoices => s_runner != null ? s_runner.ActiveVoices : 0;

        // ---- Volumes ----

        public static float GetMasterVolume() => Volumes.Master;

        public static void SetMasterVolume(float volume) => Volumes.SetMaster(volume);

        public static void SetMasterMuted(bool muted) => Volumes.SetMasterMuted(muted);

        public static float GetBusVolume(SoundBus bus) => Volumes.GetBus(bus);

        public static void SetBusVolume(SoundBus bus, float volume) => Volumes.SetBus(bus, volume);

        public static bool IsBusMuted(SoundBus bus) => Volumes.IsMuted(bus);

        public static void SetBusMuted(SoundBus bus, bool muted) => Volumes.SetMuted(bus, muted);

        /// <summary>Saves the master and bus volumes (not the mute state) so they are restored next time the game runs.</summary>
        public static void SaveVolumes()
        {
            PlayerPrefs.SetFloat(MasterKey, Volumes.Master);
            foreach (SoundBus bus in System.Enum.GetValues(typeof(SoundBus)))
            {
                PlayerPrefs.SetFloat(BusKeyPrefix + bus, Volumes.GetBus(bus));
            }

            PlayerPrefs.Save();
        }

        /// <summary>Forgets the saved volumes and goes back to the defaults of the settings asset.</summary>
        public static void ResetVolumes()
        {
            PlayerPrefs.DeleteKey(MasterKey);
            Volumes.SetMaster(1f);
            foreach (SoundBus bus in System.Enum.GetValues(typeof(SoundBus)))
            {
                PlayerPrefs.DeleteKey(BusKeyPrefix + bus);
                Volumes.SetBus(bus, Settings != null ? Settings.GetDefaultVolume(bus) : 1f);
            }
        }

        // ---- Internals ----

        private static BusVolumes Volumes
        {
            get
            {
                if (s_volumes == null)
                {
                    s_volumes = new BusVolumes();
                    s_volumes.SetMaster(PlayerPrefs.GetFloat(MasterKey, 1f));
                    foreach (SoundBus bus in System.Enum.GetValues(typeof(SoundBus)))
                    {
                        var fallback = Settings != null ? Settings.GetDefaultVolume(bus) : 1f;
                        s_volumes.SetBus(bus, PlayerPrefs.GetFloat(BusKeyPrefix + bus, fallback));
                    }
                }

                return s_volumes;
            }
        }

        private static StudioAudioSettings Settings
        {
            get
            {
                if (!s_settingsLoaded)
                {
                    s_settings = StudioAudioSettings.Load();
                    s_settingsLoaded = true;
                }

                return s_settings;
            }
        }

        private static float ResolveFade(float fadeSeconds)
        {
            if (fadeSeconds >= 0f)
            {
                return fadeSeconds;
            }

            return Settings != null ? Settings.MusicFadeSeconds : StudioAudioSettings.DefaultMusicFadeSeconds;
        }

        private static SoundHandle PlayInternal(SoundEvent soundEvent, Vector3 position, Transform follow, float volumeScale)
        {
            if (soundEvent == null)
            {
                return default;
            }

            var runner = EnsureRunner();
            return runner == null ? default : runner.Play(soundEvent, position, follow, volumeScale);
        }

        private static StudioAudioRunner EnsureRunner()
        {
            if (s_runner != null)
            {
                return s_runner;
            }

            if (!Application.isPlaying)
            {
                return null;
            }

            var host = new GameObject("StudioAudio");
            Object.DontDestroyOnLoad(host);
            s_runner = host.AddComponent<StudioAudioRunner>();
            s_runner.Initialize(Settings, Volumes);
            return s_runner;
        }
    }
}
