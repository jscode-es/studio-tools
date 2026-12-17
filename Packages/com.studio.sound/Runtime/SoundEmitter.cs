using UnityEngine;

namespace Studio.Runtime.Sound
{
    /// <summary>Plays a Sound Event from a GameObject, without writing code. Call <see cref="Play"/> from a UnityEvent or a script.</summary>
    [AddComponentMenu("Studio/Audio/Sound Emitter")]
    public sealed class SoundEmitter : MonoBehaviour
    {
        public enum StartMode
        {
            /// <summary>Only plays when <see cref="Play"/> is called.</summary>
            Manual,

            /// <summary>Plays in Start.</summary>
            OnStart,

            /// <summary>Plays every time the object is enabled.</summary>
            OnEnable,
        }

        [SerializeField]
        private SoundEvent _soundEvent;

        [SerializeField]
        private StartMode _playOn = StartMode.Manual;

        [Tooltip("The sound moves with this object while it plays.")]
        [SerializeField]
        private bool _follow = true;

        [Tooltip("Stop the sound when this object is disabled or destroyed.")]
        [SerializeField]
        private bool _stopOnDisable = true;

        [Range(0f, 2f)]
        [SerializeField]
        private float _volumeScale = 1f;

        private SoundHandle _handle;

        public SoundEvent SoundEvent
        {
            get => _soundEvent;
            set => _soundEvent = value;
        }

        public bool IsPlaying => _handle.IsPlaying;

        public void Play()
        {
            if (_soundEvent == null)
            {
                return;
            }

            _handle = _follow
                ? StudioAudio.Play(_soundEvent, transform, _volumeScale)
                : StudioAudio.Play(_soundEvent, transform.position, _volumeScale);
        }

        public void Stop(float fadeSeconds = 0f) => _handle.Stop(fadeSeconds);

        private void Start()
        {
            if (_playOn == StartMode.OnStart)
            {
                Play();
            }
        }

        private void OnEnable()
        {
            if (_playOn == StartMode.OnEnable)
            {
                Play();
            }
        }

        private void OnDisable()
        {
            if (_stopOnDisable)
            {
                _handle.Stop();
            }
        }

        private void OnDestroy()
        {
            if (_stopOnDisable)
            {
                _handle.Stop();
            }
        }
    }
}
