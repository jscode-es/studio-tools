using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Studio.Runtime.AI.BehaviourTree
{
    [Serializable]
    [BtNode("Move To", "Action", "Walks to a Transform or Vector3 of the blackboard with the NavMeshAgent. Succeeds on arrival; fails when there is no path.")]
    public sealed class BtMoveTo : BtNode
    {
        [SerializeField]
        private string _targetKey = "target";

        [SerializeField, Min(0f)]
        private float _stoppingDistance = 1f;

        [Tooltip("Agent speed while this node runs. 0 keeps the agent's own speed.")]
        [SerializeField, Min(0f)]
        private float _speed;

        [Tooltip("Seconds between path updates, so a moving target is followed without recalculating every frame.")]
        [SerializeField, Min(0.05f)]
        private float _repathInterval = 0.25f;

        private NavMeshAgent _agent;
        private bool _failed;
        private float _nextRepath;
        private float _previousSpeed;
        private float _previousStoppingDistance;

        public override IEnumerable<string> BlackboardKeys
        {
            get { yield return _targetKey; }
        }

        protected override void OnStart(BtContext context)
        {
            _failed = false;
            _agent = context.Get<NavMeshAgent>();
            if (_agent == null || !_agent.isActiveAndEnabled || !_agent.isOnNavMesh)
            {
                _failed = true;
                return;
            }

            _previousSpeed = _agent.speed;
            _previousStoppingDistance = _agent.stoppingDistance;
            if (_speed > 0f)
            {
                _agent.speed = _speed;
            }

            _agent.stoppingDistance = _stoppingDistance;
            _agent.isStopped = false;
            _nextRepath = 0f;
        }

        protected override BtStatus OnUpdate(BtContext context)
        {
            if (_failed || _agent == null || !_agent.isOnNavMesh)
            {
                return BtStatus.Failure;
            }

            if (context.Time >= _nextRepath)
            {
                if (!context.Blackboard.TryGetPosition(_targetKey, out var destination) || !_agent.SetDestination(destination))
                {
                    return BtStatus.Failure;
                }

                _nextRepath = context.Time + _repathInterval;
            }

            if (_agent.pathPending)
            {
                return BtStatus.Running;
            }

            if (_agent.pathStatus == NavMeshPathStatus.PathInvalid)
            {
                return BtStatus.Failure;
            }

            return _agent.remainingDistance <= Mathf.Max(_stoppingDistance, _agent.stoppingDistance) ? BtStatus.Success : BtStatus.Running;
        }

        protected override void OnStop(BtContext context)
        {
            if (_failed)
            {
                return;
            }

            if (_agent != null && _agent.isActiveAndEnabled && _agent.isOnNavMesh)
            {
                _agent.ResetPath();
                _agent.speed = _previousSpeed;
                _agent.stoppingDistance = _previousStoppingDistance;
            }
        }
    }
}
