using System;
using UnityEngine;

namespace Studio.Runtime.AI.BehaviourTree
{
    /// <summary>The entry point of every tree: it just returns what its single child returns.</summary>
    [Serializable]
    [BtNode("Root", "Decorator", "The start of the tree.")]
    public sealed class BtRoot : BtNode
    {
        public override int MaxChildren => 1;

        public override bool AcceptsParent => false;

        protected override BtStatus OnUpdate(BtContext context)
        {
            var children = Children;
            return children.Count == 0 ? BtStatus.Failure : children[0].Tick(context);
        }
    }

    /// <summary>Swaps Success and Failure of its child.</summary>
    [Serializable]
    [BtNode("Inverter", "Decorator", "Turns Success into Failure and Failure into Success.")]
    public sealed class BtInverter : BtNode
    {
        public override int MaxChildren => 1;

        protected override BtStatus OnUpdate(BtContext context)
        {
            var children = Children;
            if (children.Count == 0)
            {
                return BtStatus.Failure;
            }

            var status = children[0].Tick(context);
            if (status == BtStatus.Success)
            {
                return BtStatus.Failure;
            }

            return status == BtStatus.Failure ? BtStatus.Success : status;
        }
    }

    /// <summary>Succeeds whatever its child returns, once the child has finished.</summary>
    [Serializable]
    [BtNode("Succeeder", "Decorator", "Always succeeds once the child has finished, even if the child failed.")]
    public sealed class BtSucceeder : BtNode
    {
        public override int MaxChildren => 1;

        protected override BtStatus OnUpdate(BtContext context)
        {
            var children = Children;
            if (children.Count == 0)
            {
                return BtStatus.Success;
            }

            var status = children[0].Tick(context);
            return status == BtStatus.Running ? BtStatus.Running : BtStatus.Success;
        }
    }

    /// <summary>Runs its child again each time it finishes.</summary>
    [Serializable]
    [BtNode("Repeater", "Decorator", "Runs the child again each time it finishes. A count of 0 repeats forever.")]
    public sealed class BtRepeater : BtNode
    {
        [Tooltip("How many times the child runs. 0 means forever.")]
        [SerializeField, Min(0)]
        private int _count;

        private int _done;

        public int Count
        {
            get => _count;
            set => _count = Mathf.Max(0, value);
        }

        public override int MaxChildren => 1;

        protected override void OnStart(BtContext context)
        {
            _done = 0;
        }

        protected override BtStatus OnUpdate(BtContext context)
        {
            var children = Children;
            if (children.Count == 0)
            {
                return BtStatus.Failure;
            }

            // One run of the child per tick, so a child that finishes at once cannot freeze the game.
            var status = children[0].Tick(context);
            if (status == BtStatus.Running)
            {
                return BtStatus.Running;
            }

            _done++;
            return _count > 0 && _done >= _count ? BtStatus.Success : BtStatus.Running;
        }
    }

    /// <summary>Stops its child from running again for a while after it finishes.</summary>
    [Serializable]
    [BtNode("Cooldown", "Decorator", "After the child finishes, fails for a number of seconds instead of running it again.")]
    public sealed class BtCooldown : BtNode
    {
        [SerializeField, Min(0f)]
        private float _seconds = 2f;

        private float _readyAt;

        public float Seconds
        {
            get => _seconds;
            set => _seconds = Mathf.Max(0f, value);
        }

        public override int MaxChildren => 1;

        public override void Validate(System.Collections.Generic.IList<string> problems)
        {
            if (_seconds <= 0f)
            {
                problems.Add("The cooldown is 0 seconds, so it does nothing.");
            }
        }

        protected override BtStatus OnUpdate(BtContext context)
        {
            var children = Children;
            if (children.Count == 0)
            {
                return BtStatus.Failure;
            }

            if (!children[0].IsRunning && context.Time < _readyAt)
            {
                return BtStatus.Failure;
            }

            var status = children[0].Tick(context);
            if (status != BtStatus.Running)
            {
                _readyAt = context.Time + _seconds;
            }

            return status;
        }
    }
}
