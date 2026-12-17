using System;
using System.Collections.Generic;
using UnityEngine;

namespace Studio.Runtime.AI.BehaviourTree
{
    [Serializable]
    [BtNode("Hear Noise", "Condition", "Succeeds when it hears a new noise (a door, a footstep, a gunshot made with a Noise Emitter) and stores where it came from. Each noise is heard once.")]
    public sealed class BtHearNoise : BtNode
    {
        [Tooltip("Blackboard key that receives the position of the noise.")]
        [SerializeField]
        private string _positionKey = "noisePosition";

        [Tooltip("Optional blackboard key that receives the Transform that made the noise, when it is known.")]
        [SerializeField]
        private string _sourceKey = string.Empty;

        [Tooltip("Hearing: 1 is normal, 2 hears noises that carry half as far, 0.5 is hard of hearing.")]
        [SerializeField, Min(0f)]
        private float _hearing = 1f;

        [Tooltip("How long a noise can be heard after it was made, in seconds.")]
        [SerializeField, Min(0.1f)]
        private float _memorySeconds = 3f;

        [Tooltip("Layers that muffle sound, for example walls. Nothing selected means nothing muffles it.")]
        [SerializeField]
        private LayerMask _obstacleLayers;

        [Tooltip("How much farther a muffled noise counts. 2 means a noise behind a wall must be twice as close to be heard.")]
        [SerializeField, Min(1f)]
        private float _muffling = 2f;

        [Tooltip("Height above the object's position used to check for walls.")]
        [SerializeField]
        private float _earHeight = 1.6f;

        private float _lastHeard = float.NegativeInfinity;

        public override IEnumerable<string> BlackboardKeys
        {
            get
            {
                yield return _positionKey;
                if (!string.IsNullOrEmpty(_sourceKey))
                {
                    yield return _sourceKey;
                }
            }
        }

        public override void Validate(IList<string> problems)
        {
            if (string.IsNullOrEmpty(_positionKey))
            {
                problems.Add("The position key is empty, so the noise has nowhere to be stored.");
            }

            if (_hearing <= 0f)
            {
                problems.Add("Hearing is 0, so nothing can be heard.");
            }
        }

        protected override BtStatus OnUpdate(BtContext context)
        {
            var self = context.Transform;
            if (self == null)
            {
                return BtStatus.Failure;
            }

            var ear = self.position + Vector3.up * _earHeight;
            Func<Vector3, Vector3, float> factor = null;
            if (_obstacleLayers.value != 0)
            {
                var earHeight = _earHeight;
                var layers = _obstacleLayers;
                var muffling = _muffling;
                factor = (listener, source) =>
                    Physics.Linecast(listener + Vector3.up * earHeight, source + Vector3.up * 0.2f, layers, QueryTriggerInteraction.Ignore)
                        ? muffling
                        : 1f;
            }

            if (!NoiseBus.Log.TryHear(self.position, _hearing, context.Time, _memorySeconds, _lastHeard, context.Owner, factor, out var heard))
            {
                return BtStatus.Failure;
            }

            _lastHeard = heard.Time;
            context.Blackboard.SetVector3(_positionKey, heard.Position);
            if (!string.IsNullOrEmpty(_sourceKey))
            {
                if (heard.Source != null)
                {
                    context.Blackboard.SetObject(_sourceKey, heard.Source.transform);
                }
                else
                {
                    context.Blackboard.Remove(_sourceKey);
                }
            }

            return BtStatus.Success;
        }
    }

    [Serializable]
    [BtNode("Can See Target", "Condition", "Succeeds while the target in the blackboard is inside the view cone and nothing blocks the view. Use it to know when a chase has lost its target.")]
    public sealed class BtCanSeeTarget : BtNode
    {
        [SerializeField]
        private string _targetKey = "target";

        [SerializeField, Min(0f)]
        private float _range = 20f;

        [Tooltip("The full angle of the view cone, in degrees. 360 sees all around.")]
        [SerializeField, Range(1f, 360f)]
        private float _fieldOfView = 120f;

        [SerializeField]
        private float _eyeHeight = 1.6f;

        [Tooltip("Layers that block the view, for example Default for walls. Nothing selected means nothing blocks.")]
        [SerializeField]
        private LayerMask _obstacleLayers;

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

            var eye = self.position + Vector3.up * _eyeHeight;
            if (!SightMath.InCone(eye, self.forward, target, _range, _fieldOfView))
            {
                return BtStatus.Failure;
            }

            if (_obstacleLayers.value != 0 && Physics.Linecast(eye, target, _obstacleLayers, QueryTriggerInteraction.Ignore))
            {
                return BtStatus.Failure;
            }

            return BtStatus.Success;
        }
    }

    [Serializable]
    [BtNode("Remember Target", "Action", "Keeps the last known position of the target for a while after it is lost. Succeeds while the target is seen or still remembered; fails once it is forgotten.")]
    public sealed class BtRememberTarget : BtNode
    {
        [SerializeField]
        private string _targetKey = "target";

        [Tooltip("Blackboard key that receives the last known position. Send the NPC there with Move To.")]
        [SerializeField]
        private string _lastKnownKey = "lastKnownPosition";

        [Tooltip("Seconds after which the position is forgotten. 0 never forgets.")]
        [SerializeField, Min(0f)]
        private float _forgetAfter = 8f;

        private TargetMemory _memory;

        public override IEnumerable<string> BlackboardKeys
        {
            get
            {
                yield return _targetKey;
                yield return _lastKnownKey;
            }
        }

        public override void Validate(IList<string> problems)
        {
            if (string.IsNullOrEmpty(_lastKnownKey) || _lastKnownKey == _targetKey)
            {
                problems.Add("The last known key must be a different, non-empty key from the target key.");
            }
        }

        protected override BtStatus OnUpdate(BtContext context)
        {
            if (_memory == null)
            {
                _memory = new TargetMemory(_forgetAfter);
            }

            _memory.ForgetAfter = _forgetAfter;
            if (context.Blackboard.TryGetPosition(_targetKey, out var position))
            {
                _memory.Sees(position, context.Time);
            }

            if (_memory.Tick(context.Time))
            {
                context.Blackboard.SetVector3(_lastKnownKey, _memory.Position);
                return BtStatus.Success;
            }

            context.Blackboard.Remove(_lastKnownKey);
            return BtStatus.Failure;
        }
    }
}
