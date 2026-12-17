using System;
using System.Collections.Generic;
using UnityEngine;

namespace Studio.Runtime.AI.BehaviourTree
{
    [Serializable]
    [BtNode("Timeout", "Decorator", "Gives the child a limited time. If it is still running after that many seconds it is stopped and the node fails.")]
    public sealed class BtTimeout : BtNode
    {
        [SerializeField, Min(0.1f)]
        private float _seconds = 5f;

        private float _startedAt;

        public override int MaxChildren => 1;

        public float Seconds
        {
            get => _seconds;
            set => _seconds = Mathf.Max(0.1f, value);
        }

        protected override void OnStart(BtContext context)
        {
            _startedAt = context.Time;
        }

        protected override BtStatus OnUpdate(BtContext context)
        {
            var children = Children;
            if (children.Count == 0)
            {
                return BtStatus.Failure;
            }

            var status = children[0].Tick(context);
            if (status == BtStatus.Running && BtUtilityMath.TimedOut(_startedAt, context.Time, _seconds))
            {
                children[0].Abort(context);
                return BtStatus.Failure;
            }

            return status;
        }
    }

    [Serializable]
    [BtNode("Retry", "Decorator", "Runs the child again each time it fails, up to a number of attempts. Succeeds as soon as the child succeeds; fails when the attempts run out.")]
    public sealed class BtRetry : BtNode
    {
        [Tooltip("How many times the child may fail before this node fails. 0 retries forever.")]
        [SerializeField, Min(0)]
        private int _attempts = 3;

        private int _failures;

        public override int MaxChildren => 1;

        public int Attempts
        {
            get => _attempts;
            set => _attempts = Mathf.Max(0, value);
        }

        protected override void OnStart(BtContext context)
        {
            _failures = 0;
        }

        protected override BtStatus OnUpdate(BtContext context)
        {
            var children = Children;
            if (children.Count == 0)
            {
                return BtStatus.Failure;
            }

            // One try per tick, so a child that fails at once cannot freeze the game.
            var status = children[0].Tick(context);
            if (status == BtStatus.Success)
            {
                return BtStatus.Success;
            }

            if (status == BtStatus.Running)
            {
                return BtStatus.Running;
            }

            _failures++;
            return BtUtilityMath.OutOfAttempts(_failures, _attempts) ? BtStatus.Failure : BtStatus.Running;
        }
    }

    [Serializable]
    [BtNode("Chance", "Condition", "Succeeds with a probability, for example 0.3 for three times in ten. Use it to add variety to what an NPC does.")]
    public sealed class BtChance : BtNode
    {
        [SerializeField, Range(0f, 1f)]
        private float _probability = 0.5f;

        public float Probability
        {
            get => _probability;
            set => _probability = Mathf.Clamp01(value);
        }

        public override void Validate(IList<string> problems)
        {
            if (_probability <= 0f)
            {
                problems.Add("The probability is 0, so this condition never succeeds.");
            }
        }

        protected override BtStatus OnUpdate(BtContext context)
        {
            return BtUtilityMath.Chance(_probability, UnityEngine.Random.value) ? BtStatus.Success : BtStatus.Failure;
        }
    }

    [Serializable]
    [BtNode("Compare Number", "Condition", "Compares a number of the blackboard (health, ammo, a counter) with a value. Fails when the key has no value.")]
    public sealed class BtCompareNumber : BtNode
    {
        [SerializeField]
        private string _key = "health";

        [SerializeField]
        private BtCompare _comparison = BtCompare.Less;

        [SerializeField]
        private float _value = 25f;

        public override IEnumerable<string> BlackboardKeys
        {
            get { yield return _key; }
        }

        public override void Validate(IList<string> problems)
        {
            if (string.IsNullOrEmpty(_key))
            {
                problems.Add("The key is empty, so there is nothing to compare.");
            }
        }

        protected override BtStatus OnUpdate(BtContext context)
        {
            if (string.IsNullOrEmpty(_key) || !context.Blackboard.Has(_key))
            {
                return BtStatus.Failure;
            }

            return BtUtilityMath.Compare(_comparison, context.Blackboard.GetFloat(_key), _value) ? BtStatus.Success : BtStatus.Failure;
        }
    }

    [Serializable]
    [BtNode("Random Selector", "Composite", "Tries the children in a random order, a new order each time it starts. Succeeds as soon as one succeeds; fails when all fail.")]
    public sealed class BtRandomSelector : BtNode
    {
        private readonly List<int> _order = new List<int>();
        private System.Random _random;
        private int _position;

        public override int MaxChildren => int.MaxValue;

        protected override void OnStart(BtContext context)
        {
            if (_random == null)
            {
                _random = new System.Random(Environment.TickCount ^ GetHashCode());
            }

            BtUtilityMath.Shuffle(_order, Children.Count, _random);
            _position = 0;
        }

        protected override BtStatus OnUpdate(BtContext context)
        {
            var children = Children;
            while (_position < _order.Count)
            {
                var status = children[_order[_position]].Tick(context);
                if (status == BtStatus.Running)
                {
                    return BtStatus.Running;
                }

                if (status == BtStatus.Success)
                {
                    return BtStatus.Success;
                }

                _position++;
            }

            return BtStatus.Failure;
        }
    }
}
