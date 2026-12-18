using UnityEngine;

namespace Studio.Runtime.GameFeel
{
    /// <summary>
    /// The clock of a hit-stop: for how long the game is frozen or slowed, and at which speed. It is counted in real time,
    /// because the game's own time is the thing that stands still. Plain C# with no Unity objects.
    /// </summary>
    public sealed class HitStopTimer
    {
        private float _remaining;
        private float _scale = 1f;

        public bool IsActive => _remaining > 0f;

        public float Remaining => _remaining;

        /// <summary>The time scale to apply while it is active.</summary>
        public float Scale => _scale;

        /// <summary>
        /// Starts a hit-stop of <paramref name="duration"/> real seconds at <paramref name="timeScale"/> (0 freezes). While one
        /// is running, a new one makes it last as long as the longer of the two and as slow as the slower of the two, so two
        /// hits in a row never cut each other short. A duration of 0 or less does nothing.
        /// </summary>
        public void Begin(float duration, float timeScale)
        {
            if (duration <= 0f)
            {
                return;
            }

            var scale = Mathf.Clamp01(timeScale);
            if (IsActive)
            {
                _remaining = Mathf.Max(_remaining, duration);
                _scale = Mathf.Min(_scale, scale);
                return;
            }

            _remaining = duration;
            _scale = scale;
        }

        /// <summary>Advances the clock by real time. True on the tick when it ends.</summary>
        public bool Tick(float unscaledDeltaTime)
        {
            if (!IsActive)
            {
                return false;
            }

            _remaining -= Mathf.Max(0f, unscaledDeltaTime);
            if (_remaining > 0f)
            {
                return false;
            }

            _remaining = 0f;
            return true;
        }

        public void Cancel()
        {
            _remaining = 0f;
        }
    }
}
