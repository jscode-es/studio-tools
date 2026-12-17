using System;
using System.Collections.Generic;
using UnityEngine;

namespace Studio.Runtime.AI.BehaviourTree
{
    [Serializable]
    [BtNode("Look At", "Action", "Turns on the spot to face a Transform or Vector3 of the blackboard. Succeeds once it faces it.")]
    public sealed class BtLookAt : BtNode
    {
        [SerializeField]
        private string _targetKey = "target";

        [Tooltip("Degrees per second.")]
        [SerializeField, Min(1f)]
        private float _turnSpeed = 360f;

        [Tooltip("It succeeds when the remaining angle is below this many degrees.")]
        [SerializeField, Min(0f)]
        private float _tolerance = 5f;

        public override IEnumerable<string> BlackboardKeys
        {
            get { yield return _targetKey; }
        }

        protected override BtStatus OnUpdate(BtContext context)
        {
            var self = context.Transform;
            if (self == null || !context.Blackboard.TryGetPosition(_targetKey, out var target))
            {
                return BtStatus.Failure;
            }

            var direction = target - self.position;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f)
            {
                return BtStatus.Success;
            }

            var wanted = Quaternion.LookRotation(direction, Vector3.up);
            self.rotation = Quaternion.RotateTowards(self.rotation, wanted, _turnSpeed * context.DeltaTime);
            return Quaternion.Angle(self.rotation, wanted) <= _tolerance ? BtStatus.Success : BtStatus.Running;
        }
    }
}
