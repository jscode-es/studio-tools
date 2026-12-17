using System;
using System.Collections.Generic;
using UnityEngine;

namespace Studio.Runtime.AI.BehaviourTree
{
    [Serializable]
    [BtNode("Detect Target", "Condition", "Looks for a collider in a view cone. Stores the closest one it sees in the blackboard and succeeds; clears the key and fails when it sees none.")]
    public sealed class BtDetectTarget : BtNode
    {
        private const int BufferSize = 32;

        [Tooltip("Blackboard key that receives the Transform that was seen.")]
        [SerializeField]
        private string _outputKey = "target";

        [SerializeField, Min(0f)]
        private float _range = 15f;

        [Tooltip("The full angle of the view cone, in degrees. 360 sees all around.")]
        [SerializeField, Range(1f, 360f)]
        private float _fieldOfView = 110f;

        [Tooltip("Height of the eyes above the object's position, for the line of sight.")]
        [SerializeField]
        private float _eyeHeight = 1.6f;

        [Tooltip("Layers that can be detected, for example Player.")]
        [SerializeField]
        private LayerMask _targetLayers = ~0;

        [Tooltip("Layers that block the view, for example Default for walls. Nothing selected means nothing blocks.")]
        [SerializeField]
        private LayerMask _obstacleLayers;

        private Collider[] _buffer;

        public override IEnumerable<string> BlackboardKeys
        {
            get { yield return _outputKey; }
        }

        public override void Validate(IList<string> problems)
        {
            if (_targetLayers.value == 0)
            {
                problems.Add("No target layer is selected, so nothing can be detected.");
            }

            if (_range <= 0f)
            {
                problems.Add("The range is 0, so nothing can be detected.");
            }
        }

        protected override BtStatus OnUpdate(BtContext context)
        {
            var self = context.Transform;
            if (self == null)
            {
                return BtStatus.Failure;
            }

            if (_buffer == null)
            {
                _buffer = new Collider[BufferSize];
            }

            var eye = self.position + Vector3.up * _eyeHeight;
            var count = Physics.OverlapSphereNonAlloc(eye, _range, _buffer, _targetLayers, QueryTriggerInteraction.Ignore);

            Transform best = null;
            var bestDistance = float.MaxValue;
            var halfAngle = _fieldOfView * 0.5f;
            for (var i = 0; i < count; i++)
            {
                var candidate = _buffer[i];
                if (candidate == null || candidate.transform.IsChildOf(self))
                {
                    continue;
                }

                var point = candidate.bounds.center;
                var toTarget = point - eye;
                var distance = toTarget.magnitude;
                if (distance >= bestDistance)
                {
                    continue;
                }

                if (distance > 0.001f && Vector3.Angle(self.forward, toTarget) > halfAngle)
                {
                    continue;
                }

                if (_obstacleLayers.value != 0 && Physics.Linecast(eye, point, _obstacleLayers, QueryTriggerInteraction.Ignore))
                {
                    continue;
                }

                best = candidate.transform;
                bestDistance = distance;
            }

            if (best == null)
            {
                context.Blackboard.Remove(_outputKey);
                return BtStatus.Failure;
            }

            context.Blackboard.SetObject(_outputKey, best);
            return BtStatus.Success;
        }
    }
}
