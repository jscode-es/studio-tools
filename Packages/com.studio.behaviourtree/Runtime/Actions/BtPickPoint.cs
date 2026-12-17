using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Studio.Runtime.AI.BehaviourTree
{
    [Serializable]
    [BtNode("Pick Random Point", "Action", "Picks a reachable point on the NavMesh around the owner (or around a blackboard position) and stores it. Use it to patrol or wander.")]
    public sealed class BtPickRandomPoint : BtNode
    {
        [SerializeField]
        private string _outputKey = "destination";

        [Tooltip("Optional blackboard key with the centre (a home point). Empty uses the owner's position.")]
        [SerializeField]
        private string _centreKey = string.Empty;

        [SerializeField, Min(0.5f)]
        private float _radius = 10f;

        [SerializeField, Range(1, 20)]
        private int _attempts = 8;

        public override IEnumerable<string> BlackboardKeys
        {
            get
            {
                yield return _outputKey;
                if (!string.IsNullOrEmpty(_centreKey))
                {
                    yield return _centreKey;
                }
            }
        }

        protected override BtStatus OnUpdate(BtContext context)
        {
            var self = context.Transform;
            if (self == null)
            {
                return BtStatus.Failure;
            }

            var centre = self.position;
            if (!string.IsNullOrEmpty(_centreKey) && !context.Blackboard.TryGetPosition(_centreKey, out centre))
            {
                return BtStatus.Failure;
            }

            for (var i = 0; i < _attempts; i++)
            {
                var offset = UnityEngine.Random.insideUnitCircle * _radius;
                var candidate = centre + new Vector3(offset.x, 0f, offset.y);
                if (NavMesh.SamplePosition(candidate, out var hit, 2f, NavMesh.AllAreas))
                {
                    context.Blackboard.SetVector3(_outputKey, hit.position);
                    return BtStatus.Success;
                }
            }

            return BtStatus.Failure;
        }
    }

    [Serializable]
    [BtNode("Pick Flee Point", "Action", "Picks a reachable point on the NavMesh away from the target and stores it. Follow it with Move To to run away.")]
    public sealed class BtPickFleePoint : BtNode
    {
        [SerializeField]
        private string _threatKey = "target";

        [SerializeField]
        private string _outputKey = "destination";

        [SerializeField, Min(1f)]
        private float _distance = 12f;

        public override IEnumerable<string> BlackboardKeys
        {
            get
            {
                yield return _threatKey;
                yield return _outputKey;
            }
        }

        protected override BtStatus OnUpdate(BtContext context)
        {
            var self = context.Transform;
            if (self == null || !context.Blackboard.TryGetPosition(_threatKey, out var threat))
            {
                return BtStatus.Failure;
            }

            var away = self.position - threat;
            away.y = 0f;
            if (away.sqrMagnitude < 0.0001f)
            {
                away = self.forward;
            }

            away.Normalize();

            // Straight away first, then to each side, in case something blocks the way.
            var angles = new[] { 0f, 40f, -40f, 80f, -80f };
            for (var i = 0; i < angles.Length; i++)
            {
                var direction = Quaternion.AngleAxis(angles[i], Vector3.up) * away;
                var candidate = self.position + direction * _distance;
                if (NavMesh.SamplePosition(candidate, out var hit, 3f, NavMesh.AllAreas))
                {
                    context.Blackboard.SetVector3(_outputKey, hit.position);
                    return BtStatus.Success;
                }
            }

            return BtStatus.Failure;
        }
    }
}
