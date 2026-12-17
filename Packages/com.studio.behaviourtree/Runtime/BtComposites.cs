using System;
using System.Collections.Generic;
using UnityEngine;

namespace Studio.Runtime.AI.BehaviourTree
{
    /// <summary>Runs its children in order until one fails. Succeeds when all of them succeed.</summary>
    [Serializable]
    [BtNode("Sequence", "Composite", "Runs the children in order. Fails as soon as one fails; succeeds when all succeed.")]
    public sealed class BtSequence : BtNode
    {
        private int _index;

        public override int MaxChildren => int.MaxValue;

        protected override void OnStart(BtContext context)
        {
            _index = 0;
        }

        protected override BtStatus OnUpdate(BtContext context)
        {
            var children = Children;
            while (_index < children.Count)
            {
                var status = children[_index].Tick(context);
                if (status == BtStatus.Running)
                {
                    return BtStatus.Running;
                }

                if (status == BtStatus.Failure)
                {
                    return BtStatus.Failure;
                }

                _index++;
            }

            return BtStatus.Success;
        }
    }

    /// <summary>Tries its children in order until one succeeds. Fails when all of them fail.</summary>
    [Serializable]
    [BtNode("Selector", "Composite", "Tries the children in order. Succeeds as soon as one succeeds; fails when all fail.")]
    public sealed class BtSelector : BtNode
    {
        private int _index;

        public override int MaxChildren => int.MaxValue;

        protected override void OnStart(BtContext context)
        {
            _index = 0;
        }

        protected override BtStatus OnUpdate(BtContext context)
        {
            var children = Children;
            while (_index < children.Count)
            {
                var status = children[_index].Tick(context);
                if (status == BtStatus.Running)
                {
                    return BtStatus.Running;
                }

                if (status == BtStatus.Success)
                {
                    return BtStatus.Success;
                }

                _index++;
            }

            return BtStatus.Failure;
        }
    }

    public enum BtParallelPolicy
    {
        /// <summary>Succeeds when every child succeeded; fails as soon as one fails.</summary>
        RequireAll,

        /// <summary>Succeeds as soon as one child succeeds; fails when every child failed.</summary>
        RequireOne,
    }

    /// <summary>Ticks all its children on every tick, so they run side by side.</summary>
    [Serializable]
    [BtNode("Parallel", "Composite", "Runs all the children at the same time.")]
    public sealed class BtParallel : BtNode
    {
        [SerializeField]
        private BtParallelPolicy _policy = BtParallelPolicy.RequireAll;

        private BtStatus[] _results = new BtStatus[0];

        public BtParallelPolicy Policy
        {
            get => _policy;
            set => _policy = value;
        }

        public override int MaxChildren => int.MaxValue;

        protected override void OnStart(BtContext context)
        {
            _results = new BtStatus[Children.Count];
        }

        protected override BtStatus OnUpdate(BtContext context)
        {
            var children = Children;
            if (children.Count == 0)
            {
                return BtStatus.Success;
            }

            var successes = 0;
            var failures = 0;
            for (var i = 0; i < children.Count; i++)
            {
                if (_results[i] == BtStatus.Inactive || _results[i] == BtStatus.Running)
                {
                    _results[i] = children[i].Tick(context);
                }

                if (_results[i] == BtStatus.Success)
                {
                    successes++;
                }
                else if (_results[i] == BtStatus.Failure)
                {
                    failures++;
                }
            }

            BtStatus outcome;
            if (_policy == BtParallelPolicy.RequireAll)
            {
                outcome = failures > 0 ? BtStatus.Failure : successes == children.Count ? BtStatus.Success : BtStatus.Running;
            }
            else
            {
                outcome = successes > 0 ? BtStatus.Success : failures == children.Count ? BtStatus.Failure : BtStatus.Running;
            }

            if (outcome != BtStatus.Running)
            {
                for (var i = 0; i < children.Count; i++)
                {
                    children[i].Abort(context);
                }
            }

            return outcome;
        }
    }
}
