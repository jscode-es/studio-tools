using System;

namespace Studio.Runtime.Sound
{
    /// <summary>Equal-power crossfade between an outgoing and an incoming sound. Pure: it only produces volumes.</summary>
    public sealed class Crossfade
    {
        private readonly float _duration;
        private float _elapsed;

        public Crossfade(float durationSeconds)
        {
            _duration = durationSeconds > 0f ? durationSeconds : 0f;
        }

        public bool IsDone => _duration <= 0f || _elapsed >= _duration;

        /// <summary>0 at the start, 1 when finished.</summary>
        public float Progress => _duration <= 0f ? 1f : Math.Min(1f, _elapsed / _duration);

        /// <summary>Volume factor of the sound that is leaving (1 to 0).</summary>
        public float OutgoingVolume => (float)Math.Cos(Progress * Math.PI * 0.5d);

        /// <summary>Volume factor of the sound that is arriving (0 to 1).</summary>
        public float IncomingVolume => (float)Math.Sin(Progress * Math.PI * 0.5d);

        public void Advance(float deltaSeconds)
        {
            if (deltaSeconds > 0f)
            {
                _elapsed += deltaSeconds;
            }
        }
    }
}
