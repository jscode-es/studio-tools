using UnityEngine;

namespace Studio.Runtime.Interaction
{
    public enum PosePhase
    {
        /// <summary>Nothing is playing.</summary>
        Idle = 0,

        /// <summary>The pose started and the hand is on its way. The interaction has not taken effect yet.</summary>
        Reaching = 1,

        /// <summary>The grab happened. The pose finishes playing.</summary>
        Grabbed = 2
    }

    public enum PoseTick
    {
        None = 0,

        /// <summary>The animation never sent the grab event in time, so the grab happens now.</summary>
        GrabTimedOut = 1,

        /// <summary>The pose lasted its maximum time without an end event, so it is over.</summary>
        EndedByTimeout = 2
    }

    /// <summary>
    /// The sequence of an interaction with a pose: reach, grab, finish. Animation events move it forward, and two timeouts
    /// keep it from getting stuck when an event is missing. Plain C# with no Unity objects.
    /// </summary>
    public sealed class InteractionPoseTimeline
    {
        private float _elapsed;
        private float _grabTimeout;
        private float _maxDuration;

        public PosePhase Phase { get; private set; }

        public bool IsActive => Phase != PosePhase.Idle;

        public float Elapsed => _elapsed;

        /// <summary>
        /// Starts a pose. The grab happens when <see cref="NotifyGrab"/> is called, or after <paramref name="grabTimeout"/> seconds
        /// if it is not. The pose ends on <see cref="NotifyEnd"/> or after <paramref name="maxDuration"/> seconds.
        /// </summary>
        public void Begin(float grabTimeout, float maxDuration)
        {
            _elapsed = 0f;
            _grabTimeout = Mathf.Max(0f, grabTimeout);
            _maxDuration = Mathf.Max(_grabTimeout, maxDuration);
            Phase = PosePhase.Reaching;
        }

        /// <summary>The animation reached the grab frame. True only the first time, while reaching.</summary>
        public bool NotifyGrab()
        {
            if (Phase != PosePhase.Reaching)
            {
                return false;
            }

            Phase = PosePhase.Grabbed;
            return true;
        }

        /// <summary>The animation finished. Returns true when the pose was active.</summary>
        public bool NotifyEnd()
        {
            if (Phase == PosePhase.Idle)
            {
                return false;
            }

            Phase = PosePhase.Idle;
            return true;
        }

        public PoseTick Tick(float deltaTime)
        {
            if (Phase == PosePhase.Idle)
            {
                return PoseTick.None;
            }

            _elapsed += Mathf.Max(0f, deltaTime);

            if (_elapsed >= _maxDuration)
            {
                Phase = PosePhase.Idle;
                return PoseTick.EndedByTimeout;
            }

            if (Phase == PosePhase.Reaching && _elapsed >= _grabTimeout)
            {
                Phase = PosePhase.Grabbed;
                return PoseTick.GrabTimedOut;
            }

            return PoseTick.None;
        }

        public void Cancel()
        {
            Phase = PosePhase.Idle;
            _elapsed = 0f;
        }
    }
}
