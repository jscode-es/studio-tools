using UnityEngine;

namespace Studio.Runtime.Interaction
{
    /// <summary>
    /// Tracks a "press" or "hold" gesture. With no duration the gesture completes on the frame the button goes down;
    /// with a duration it completes once the button has been held that long. It completes once per press: the button
    /// must be released before it can complete again.
    /// </summary>
    public sealed class HoldTracker
    {
        private float _duration;
        private float _held;
        private bool _wasPressed;
        private bool _completed;
        private bool _blocked;

        public HoldTracker(float duration = 0f)
        {
            Configure(duration);
        }

        public float Duration => _duration;

        /// <summary>How far through the hold the player is, from 0 to 1.</summary>
        public float Progress => _duration <= 0f ? 0f : Mathf.Clamp01(_held / _duration);

        /// <summary>True while a hold is building up.</summary>
        public bool IsHolding => _wasPressed && !_completed && !_blocked && _duration > 0f;

        /// <summary>Sets a new duration and forgets any gesture in progress.</summary>
        public void Configure(float duration)
        {
            _duration = Mathf.Max(0f, duration);
            Reset();
        }

        public void Reset()
        {
            _held = 0f;
            _wasPressed = false;
            _completed = false;
            _blocked = false;
        }

        /// <summary>
        /// Ignores the button until it is released. Used when the focus moves to another object while the button is
        /// already down, so the new object is not triggered by accident.
        /// </summary>
        public void BlockUntilReleased()
        {
            Reset();
            _blocked = true;
        }

        /// <summary>Feeds one frame. Returns true on the frame the gesture completes.</summary>
        public bool Update(bool pressed, float deltaTime)
        {
            if (!pressed)
            {
                Reset();
                return false;
            }

            var justPressed = !_wasPressed;
            _wasPressed = true;

            if (_blocked || _completed)
            {
                return false;
            }

            if (_duration <= 0f)
            {
                if (!justPressed)
                {
                    return false;
                }

                _completed = true;
                return true;
            }

            _held += Mathf.Max(0f, deltaTime);
            if (_held < _duration)
            {
                return false;
            }

            _held = _duration;
            _completed = true;
            return true;
        }
    }
}
