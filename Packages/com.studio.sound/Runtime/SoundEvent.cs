using System;
using System.Collections.Generic;
using UnityEngine;

namespace Studio.Runtime.Sound
{
    /// <summary>
    /// A sound the game can play by name: one or more clips (variations), random volume and pitch, and the mixing bus it belongs to.
    /// Create one with <b>Assets &gt; Create &gt; Studio &gt; Audio &gt; Sound Event</b> and play it with <see cref="StudioAudio.Play(SoundEvent)"/>.
    /// </summary>
    [CreateAssetMenu(fileName = "SE_New", menuName = "Studio/Audio/Sound Event")]
    public sealed class SoundEvent : ScriptableObject
    {
        private const float LowestPitch = 0.1f;
        private const float HighestPitch = 3f;

        [Tooltip("The variations. One is picked every time the event plays.")]
        [SerializeField]
        private List<AudioClip> _clips = new List<AudioClip>();

        [Tooltip("The mixing bus. Its volume (and mute) affects every sound on it.")]
        [SerializeField]
        private SoundBus _bus = SoundBus.Sfx;

        [Tooltip("Linear volume, 0 to 1. A random value between Min and Max is used on every play.")]
        [SerializeField]
        private SoundRange _volume = new SoundRange(1f, 1f);

        [Tooltip("Pitch multiplier, 1 is the original. A random value between Min and Max is used on every play.")]
        [SerializeField]
        private SoundRange _pitch = new SoundRange(1f, 1f);

        [SerializeField]
        private bool _loop;

        [Tooltip("Do not play the variation that played last time.")]
        [SerializeField]
        private bool _avoidRepeat = true;

        [Tooltip("0 is a 2D sound (heard the same everywhere), 1 is fully 3D (positioned in the world).")]
        [Range(0f, 1f)]
        [SerializeField]
        private float _spatialBlend;

        [Min(0f)]
        [SerializeField]
        private float _minDistance = 1f;

        [Min(0f)]
        [SerializeField]
        private float _maxDistance = 25f;

        [Tooltip("0 is the most important, 256 the least. When all voices are busy, the least important ones are replaced first.")]
        [Range(0, 256)]
        [SerializeField]
        private int _priority = 128;

        [Tooltip("Seconds that must pass before this event can play again. 0 means no limit.")]
        [Min(0f)]
        [SerializeField]
        private float _cooldown;

        public IReadOnlyList<AudioClip> Clips => _clips;

        public SoundBus Bus => _bus;

        public SoundRange Volume => _volume;

        public SoundRange Pitch => _pitch;

        public bool Loop => _loop;

        public bool AvoidRepeat => _avoidRepeat;

        public float SpatialBlend => _spatialBlend;

        public float MinDistance => _minDistance;

        public float MaxDistance => _maxDistance;

        public int Priority => _priority;

        public float Cooldown => _cooldown;

        /// <summary>True when the event has at least one assigned clip.</summary>
        public bool HasClips
        {
            get
            {
                foreach (var clip in _clips)
                {
                    if (clip != null)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        /// <summary>
        /// Picks the clip to play. Empty slots are skipped. <paramref name="lastIndex"/> is the slot that played last
        /// (or -1) and receives the chosen slot.
        /// </summary>
        public AudioClip PickClip(ref int lastIndex, float random01)
        {
            var assigned = new List<int>(_clips.Count);
            for (var i = 0; i < _clips.Count; i++)
            {
                if (_clips[i] != null)
                {
                    assigned.Add(i);
                }
            }

            if (assigned.Count == 0)
            {
                return null;
            }

            var lastPosition = assigned.IndexOf(lastIndex);
            var position = SoundClipPicker.Next(assigned.Count, lastPosition, _avoidRepeat, random01);
            lastIndex = assigned[position];
            return _clips[lastIndex];
        }

        /// <summary>Volume for one play, between <see cref="Volume"/>'s Min and Max.</summary>
        public float PickVolume(float random01) => _volume.Evaluate(random01);

        /// <summary>Pitch for one play, between <see cref="Pitch"/>'s Min and Max.</summary>
        public float PickPitch(float random01) => _pitch.Evaluate(random01);

        private void OnValidate()
        {
            _volume = _volume.Clamped(0f, 1f);
            _pitch = _pitch.Clamped(LowestPitch, HighestPitch);
            _minDistance = Math.Max(0f, _minDistance);
            _maxDistance = Math.Max(_minDistance, _maxDistance);
        }
    }
}
