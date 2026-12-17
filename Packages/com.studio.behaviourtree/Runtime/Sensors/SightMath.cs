using UnityEngine;

namespace Studio.Runtime.AI.BehaviourTree
{
    /// <summary>The geometry of a view cone, without a scene, so it can be tested.</summary>
    public static class SightMath
    {
        /// <summary>
        /// True when <paramref name="point"/> is within <paramref name="range"/> metres and inside a cone of
        /// <paramref name="fieldOfView"/> degrees (the full angle) around <paramref name="forward"/>. A point on top of the
        /// eye is always seen.
        /// </summary>
        public static bool InCone(Vector3 eye, Vector3 forward, Vector3 point, float range, float fieldOfView)
        {
            var offset = point - eye;
            var distance = offset.magnitude;
            if (distance > range)
            {
                return false;
            }

            if (distance < 0.001f)
            {
                return true;
            }

            return Vector3.Angle(forward, offset) <= fieldOfView * 0.5f;
        }
    }

    /// <summary>
    /// What an NPC remembers about a target it stopped seeing: the last position, kept for a while and then forgotten.
    /// Plain C#, with the time passed in, so it can be tested.
    /// </summary>
    public sealed class TargetMemory
    {
        private bool _has;
        private Vector3 _position;
        private float _seenAt;

        public TargetMemory(float forgetAfter)
        {
            ForgetAfter = forgetAfter;
        }

        /// <summary>Seconds after which the position is forgotten. Zero or less never forgets.</summary>
        public float ForgetAfter { get; set; }

        public bool HasMemory => _has;

        public Vector3 Position => _position;

        /// <summary>Records that the target is at this position right now.</summary>
        public void Sees(Vector3 position, float now)
        {
            _has = true;
            _position = position;
            _seenAt = now;
        }

        /// <summary>Forgets the position when it is too old. Returns true while something is still remembered.</summary>
        public bool Tick(float now)
        {
            if (_has && ForgetAfter > 0f && now - _seenAt > ForgetAfter)
            {
                _has = false;
            }

            return _has;
        }

        public void Clear()
        {
            _has = false;
        }
    }
}
