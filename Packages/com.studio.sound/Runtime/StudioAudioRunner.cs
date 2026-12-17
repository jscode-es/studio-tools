using System.Collections.Generic;
using UnityEngine;

namespace Studio.Runtime.Sound
{
    /// <summary>
    /// The object behind <see cref="StudioAudio"/>: owns the pool of sources and the two music sources, and ends sounds
    /// that finish. Created on demand and kept between scenes. Not meant to be used directly.
    /// </summary>
    internal sealed class StudioAudioRunner : MonoBehaviour
    {
        private sealed class Voice
        {
            public AudioSource Source;
            public SoundEvent Event;
            public SoundBus Bus;
            public Transform Follow;
            public int Serial;
            public bool Active;
            public float BaseVolume;
            public float StartTime;
            public float FadeDuration;
            public float FadeRemaining;
        }

        private readonly List<Voice> _voices = new List<Voice>();
        private readonly List<VoiceSnapshot> _snapshots = new List<VoiceSnapshot>();
        private readonly PlayCooldown<SoundEvent> _cooldown = new PlayCooldown<SoundEvent>();
        private readonly Dictionary<SoundEvent, int> _lastClip = new Dictionary<SoundEvent, int>();

        private StudioAudioSettings _settings;
        private BusVolumes _volumes;
        private int _serial;
        private bool _applicationPaused;

        private AudioSource _musicA;
        private AudioSource _musicB;
        private AudioSource _musicCurrent;
        private AudioSource _musicLeaving;
        private Crossfade _fade;
        private float _musicBaseVolume = 1f;
        private float _leavingBaseVolume = 1f;

        internal AudioClip CurrentMusic => _musicCurrent != null ? _musicCurrent.clip : null;

        internal int ActiveVoices
        {
            get
            {
                var count = 0;
                foreach (var voice in _voices)
                {
                    if (voice.Active)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        internal void Initialize(StudioAudioSettings settings, BusVolumes volumes)
        {
            _settings = settings;
            _volumes = volumes;
            _volumes.Changed += ApplyVolumes;

            _musicA = CreateSource("Music A");
            _musicB = CreateSource("Music B");
            _musicA.outputAudioMixerGroup = settings != null ? settings.GetOutput(SoundBus.Music) : null;
            _musicB.outputAudioMixerGroup = _musicA.outputAudioMixerGroup;
        }

        private void OnDestroy()
        {
            if (_volumes != null)
            {
                _volumes.Changed -= ApplyVolumes;
            }
        }

        private void OnApplicationPause(bool paused) => _applicationPaused = paused;

        // ---- Sounds ----

        internal SoundHandle Play(SoundEvent soundEvent, Vector3 position, Transform follow, float volumeScale)
        {
            if (soundEvent == null || !soundEvent.HasClips)
            {
                return default;
            }

            var now = Time.unscaledTime;
            if (!_cooldown.TryPlay(soundEvent, now, soundEvent.Cooldown))
            {
                return default;
            }

            var voice = Acquire(soundEvent.Priority, now);
            if (voice == null)
            {
                return default;
            }

            var last = _lastClip.TryGetValue(soundEvent, out var stored) ? stored : -1;
            var clip = soundEvent.PickClip(ref last, Random.value);
            _lastClip[soundEvent] = last;

            var source = voice.Source;
            source.clip = clip;
            source.loop = soundEvent.Loop;
            source.pitch = soundEvent.PickPitch(Random.value);
            source.spatialBlend = soundEvent.SpatialBlend;
            source.minDistance = soundEvent.MinDistance;
            source.maxDistance = Mathf.Max(soundEvent.MinDistance, soundEvent.MaxDistance);
            source.priority = soundEvent.Priority;
            source.outputAudioMixerGroup = _settings != null ? _settings.GetOutput(soundEvent.Bus) : null;
            source.transform.position = follow != null ? follow.position : position;

            _serial++;
            voice.Serial = _serial;
            voice.Active = true;
            voice.Event = soundEvent;
            voice.Bus = soundEvent.Bus;
            voice.Follow = follow;
            voice.StartTime = now;
            voice.FadeDuration = 0f;
            voice.FadeRemaining = 0f;
            voice.BaseVolume = soundEvent.PickVolume(Random.value) * Mathf.Max(0f, volumeScale);

            source.volume = EffectiveVolume(voice);
            source.Play();

            return new SoundHandle(_voices.IndexOf(voice), voice.Serial);
        }

        internal bool IsPlaying(SoundHandle handle)
        {
            var voice = Find(handle);
            return voice != null;
        }

        internal void Stop(SoundHandle handle, float fadeSeconds)
        {
            var voice = Find(handle);
            if (voice == null)
            {
                return;
            }

            if (fadeSeconds > 0f)
            {
                voice.FadeDuration = fadeSeconds;
                voice.FadeRemaining = fadeSeconds;
            }
            else
            {
                Release(voice);
            }
        }

        internal void StopAll(bool includeMusic)
        {
            foreach (var voice in _voices)
            {
                if (voice.Active)
                {
                    Release(voice);
                }
            }

            if (includeMusic)
            {
                StopMusic(0f);
            }
        }

        private Voice Find(SoundHandle handle)
        {
            if (!handle.IsValid || handle.Voice < 0 || handle.Voice >= _voices.Count)
            {
                return null;
            }

            var voice = _voices[handle.Voice];
            return voice.Active && voice.Serial == handle.Serial ? voice : null;
        }

        private Voice Acquire(int priority, float now)
        {
            foreach (var voice in _voices)
            {
                if (!voice.Active)
                {
                    return voice;
                }
            }

            var maxVoices = _settings != null ? _settings.MaxVoices : StudioAudioSettings.DefaultMaxVoices;
            if (_voices.Count < maxVoices)
            {
                var created = new Voice { Source = CreateSource("Voice " + _voices.Count) };
                _voices.Add(created);
                return created;
            }

            _snapshots.Clear();
            foreach (var voice in _voices)
            {
                _snapshots.Add(new VoiceSnapshot(voice.Event != null ? voice.Event.Priority : 128, voice.Source.volume, now - voice.StartTime));
            }

            var victim = VoiceStealing.Choose(_snapshots, priority);
            if (victim < 0)
            {
                return null;
            }

            Release(_voices[victim]);
            return _voices[victim];
        }

        private AudioSource CreateSource(string objectName)
        {
            var child = new GameObject(objectName);
            child.transform.SetParent(transform, false);
            var source = child.AddComponent<AudioSource>();
            source.playOnAwake = false;
            return source;
        }

        private static void Release(Voice voice)
        {
            voice.Source.Stop();
            voice.Source.clip = null;
            voice.Active = false;
            voice.Event = null;
            voice.Follow = null;
        }

        private float EffectiveVolume(Voice voice)
        {
            var fade = voice.FadeDuration > 0f ? Mathf.Clamp01(voice.FadeRemaining / voice.FadeDuration) : 1f;
            return voice.BaseVolume * _volumes.Effective(voice.Bus) * fade;
        }

        // ---- Music ----

        internal void PlayMusic(AudioClip clip, float volume, bool loop, float fadeSeconds)
        {
            if (clip == null)
            {
                StopMusic(fadeSeconds);
                return;
            }

            if (_musicCurrent != null && _musicCurrent.clip == clip && _musicCurrent.isPlaying)
            {
                _musicBaseVolume = volume;
                ApplyVolumes();
                return;
            }

            FinishCrossfade();

            var incoming = _musicCurrent == _musicA ? _musicB : _musicA;
            incoming.clip = clip;
            incoming.loop = loop;

            _musicLeaving = _musicCurrent;
            _leavingBaseVolume = _musicBaseVolume;
            _musicCurrent = incoming;
            _musicBaseVolume = volume;

            if (fadeSeconds > 0f)
            {
                _fade = new Crossfade(fadeSeconds);
                incoming.volume = 0f;
            }
            else
            {
                _fade = null;
                StopLeaving();
                incoming.volume = _musicBaseVolume * _volumes.Effective(SoundBus.Music);
            }

            incoming.Play();
        }

        internal void StopMusic(float fadeSeconds)
        {
            FinishCrossfade();

            if (_musicCurrent == null)
            {
                return;
            }

            if (fadeSeconds > 0f)
            {
                _musicLeaving = _musicCurrent;
                _leavingBaseVolume = _musicBaseVolume;
                _musicCurrent = null;
                _fade = new Crossfade(fadeSeconds);
                return;
            }

            _musicCurrent.Stop();
            _musicCurrent.clip = null;
            _musicCurrent = null;
        }

        private void StopLeaving()
        {
            if (_musicLeaving != null)
            {
                _musicLeaving.Stop();
                _musicLeaving.clip = null;
                _musicLeaving = null;
            }
        }

        private void FinishCrossfade()
        {
            if (_fade == null)
            {
                return;
            }

            _fade = null;
            StopLeaving();
            if (_musicCurrent != null)
            {
                _musicCurrent.volume = _musicBaseVolume * _volumes.Effective(SoundBus.Music);
            }
        }

        private void UpdateMusic(float deltaTime)
        {
            if (_fade == null)
            {
                return;
            }

            _fade.Advance(deltaTime);
            var bus = _volumes.Effective(SoundBus.Music);

            if (_musicCurrent != null)
            {
                _musicCurrent.volume = _musicBaseVolume * bus * _fade.IncomingVolume;
            }

            if (_musicLeaving != null)
            {
                _musicLeaving.volume = _leavingBaseVolume * bus * _fade.OutgoingVolume;
            }

            if (_fade.IsDone)
            {
                FinishCrossfade();
            }
        }

        // ---- Per frame ----

        private void ApplyVolumes()
        {
            foreach (var voice in _voices)
            {
                if (voice.Active)
                {
                    voice.Source.volume = EffectiveVolume(voice);
                }
            }

            var bus = _volumes.Effective(SoundBus.Music);
            if (_fade == null)
            {
                if (_musicCurrent != null)
                {
                    _musicCurrent.volume = _musicBaseVolume * bus;
                }
            }
        }

        private void Update()
        {
            var deltaTime = Time.unscaledDeltaTime;

            foreach (var voice in _voices)
            {
                if (!voice.Active)
                {
                    continue;
                }

                if (voice.Follow != null)
                {
                    voice.Source.transform.position = voice.Follow.position;
                }

                if (voice.FadeDuration > 0f)
                {
                    voice.FadeRemaining -= deltaTime;
                    if (voice.FadeRemaining <= 0f)
                    {
                        Release(voice);
                        continue;
                    }

                    voice.Source.volume = EffectiveVolume(voice);
                }

                if (!voice.Source.isPlaying && !AudioListener.pause && !_applicationPaused)
                {
                    Release(voice);
                }
            }

            UpdateMusic(deltaTime);
        }
    }
}
