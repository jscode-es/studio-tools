using System;
using UnityEngine;

namespace Studio.Runtime.AI.BehaviourTree
{
    [Serializable]
    [BtNode("Wait", "Action", "Waits some seconds, then succeeds.")]
    public sealed class BtWait : BtNode
    {
        [SerializeField, Min(0f)]
        private float _seconds = 1f;

        [Tooltip("A random extra time, up to this many seconds, added each time.")]
        [SerializeField, Min(0f)]
        private float _randomExtra;

        private float _endsAt;

        public float Seconds
        {
            get => _seconds;
            set => _seconds = Mathf.Max(0f, value);
        }

        protected override void OnStart(BtContext context)
        {
            _endsAt = context.Time + _seconds + (_randomExtra > 0f ? UnityEngine.Random.value * _randomExtra : 0f);
        }

        protected override BtStatus OnUpdate(BtContext context)
        {
            return context.Time >= _endsAt ? BtStatus.Success : BtStatus.Running;
        }
    }
}
