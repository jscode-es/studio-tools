using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace Studio.Runtime.Sound
{
    /// <summary>
    /// Optional project settings of the Audio Manager. When no asset named <see cref="ResourceName"/> exists in a Resources
    /// folder, the defaults below are used, so the manager works without any setup.
    /// </summary>
    [CreateAssetMenu(fileName = ResourceName, menuName = "Studio/Audio/Audio Settings")]
    public sealed class StudioAudioSettings : ScriptableObject
    {
        public const string ResourceName = "StudioAudioSettings";

        public const int DefaultMaxVoices = 32;

        public const float DefaultMusicFadeSeconds = 1.5f;

        [Serializable]
        public struct BusSettings
        {
            public SoundBus Bus;

            [Range(0f, 1f)]
            public float DefaultVolume;

            [Tooltip("Optional AudioMixer group the bus is routed to (for example to add effects). Leave empty to play directly.")]
            public AudioMixerGroup Output;
        }

        [Tooltip("Sources played at the same time. When all are busy, the least important sound is replaced.")]
        [Min(1)]
        [SerializeField]
        private int _maxVoices = DefaultMaxVoices;

        [Tooltip("Seconds of crossfade when the music changes without an explicit time.")]
        [Min(0f)]
        [SerializeField]
        private float _musicFadeSeconds = DefaultMusicFadeSeconds;

        [SerializeField]
        private List<BusSettings> _buses = DefaultBuses();

        public int MaxVoices => Math.Max(1, _maxVoices);

        public float MusicFadeSeconds => Math.Max(0f, _musicFadeSeconds);

        /// <summary>The settings asset in a Resources folder, or null when the project has none.</summary>
        public static StudioAudioSettings Load() => Resources.Load<StudioAudioSettings>(ResourceName);

        public float GetDefaultVolume(SoundBus bus)
        {
            foreach (var entry in _buses)
            {
                if (entry.Bus == bus)
                {
                    return Mathf.Clamp01(entry.DefaultVolume);
                }
            }

            return 1f;
        }

        public AudioMixerGroup GetOutput(SoundBus bus)
        {
            foreach (var entry in _buses)
            {
                if (entry.Bus == bus)
                {
                    return entry.Output;
                }
            }

            return null;
        }

        private static List<BusSettings> DefaultBuses()
        {
            var buses = new List<BusSettings>();
            foreach (SoundBus bus in Enum.GetValues(typeof(SoundBus)))
            {
                buses.Add(new BusSettings { Bus = bus, DefaultVolume = 1f });
            }

            return buses;
        }
    }
}
