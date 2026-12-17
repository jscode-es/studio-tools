using System;
using System.Collections.Generic;
using UnityEngine;

namespace Studio.Runtime.AI.BehaviourTree
{
    public enum BtDistanceCheck
    {
        CloserThan,
        FartherThan,
    }

    [Serializable]
    [BtNode("Check Distance", "Condition", "Succeeds when the target is closer (or farther) than a distance. Fails when there is no target.")]
    public sealed class BtCheckDistance : BtNode
    {
        [SerializeField]
        private string _targetKey = "target";

        [SerializeField]
        private BtDistanceCheck _check = BtDistanceCheck.CloserThan;

        [SerializeField, Min(0f)]
        private float _distance = 2f;

        [Tooltip("Measure on the ground plane only, so a target on a balcony still counts as close.")]
        [SerializeField]
        private bool _ignoreHeight = true;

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

            var offset = target - self.position;
            if (_ignoreHeight)
            {
                offset.y = 0f;
            }

            var inside = offset.sqrMagnitude <= _distance * _distance;
            var passed = _check == BtDistanceCheck.CloserThan ? inside : !inside;
            return passed ? BtStatus.Success : BtStatus.Failure;
        }
    }
}
