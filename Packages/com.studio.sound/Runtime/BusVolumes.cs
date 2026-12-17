using System;

namespace Studio.Runtime.Sound
{
    /// <summary>Master and per-bus volume and mute state. Pure data: it does not touch any audio source.</summary>
    public sealed class BusVolumes
    {
        private readonly float[] _volume;
        private readonly bool[] _muted;
        private float _master = 1f;
        private bool _masterMuted;

        public BusVolumes()
        {
            _volume = new float[SoundBusInfo.Count];
            _muted = new bool[SoundBusInfo.Count];
            for (var i = 0; i < _volume.Length; i++)
            {
                _volume[i] = 1f;
            }
        }

        /// <summary>Raised after any change, so playing sources can update.</summary>
        public event Action Changed;

        public float Master => _master;

        public bool MasterMuted => _masterMuted;

        public float GetBus(SoundBus bus) => _volume[(int)bus];

        public bool IsMuted(SoundBus bus) => _muted[(int)bus];

        public void SetMaster(float volume)
        {
            _master = Clamp01(volume);
            Changed?.Invoke();
        }

        public void SetMasterMuted(bool muted)
        {
            _masterMuted = muted;
            Changed?.Invoke();
        }

        public void SetBus(SoundBus bus, float volume)
        {
            _volume[(int)bus] = Clamp01(volume);
            Changed?.Invoke();
        }

        public void SetMuted(SoundBus bus, bool muted)
        {
            _muted[(int)bus] = muted;
            Changed?.Invoke();
        }

        /// <summary>What a source on <paramref name="bus"/> must be multiplied by: master x bus, or 0 when muted.</summary>
        public float Effective(SoundBus bus)
        {
            if (_masterMuted || _muted[(int)bus])
            {
                return 0f;
            }

            return _master * _volume[(int)bus];
        }

        private static float Clamp01(float value)
        {
            if (float.IsNaN(value))
            {
                return 0f;
            }

            return value < 0f ? 0f : (value > 1f ? 1f : value);
        }
    }
}
