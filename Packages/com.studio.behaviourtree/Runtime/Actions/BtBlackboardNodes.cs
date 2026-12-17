using System;
using System.Collections.Generic;
using UnityEngine;

namespace Studio.Runtime.AI.BehaviourTree
{
    [Serializable]
    [BtNode("Has Value", "Condition", "Succeeds when the blackboard key holds a value (a target that exists, a destination that was set).")]
    public sealed class BtHasValue : BtNode
    {
        [SerializeField]
        private string _key = "target";

        public override IEnumerable<string> BlackboardKeys
        {
            get { yield return _key; }
        }

        protected override BtStatus OnUpdate(BtContext context)
        {
            return context.Blackboard.Has(_key) ? BtStatus.Success : BtStatus.Failure;
        }
    }

    [Serializable]
    [BtNode("Check Flag", "Condition", "Succeeds when a true/false blackboard key has the expected value.")]
    public sealed class BtCheckFlag : BtNode
    {
        [SerializeField]
        private string _key = "alerted";

        [SerializeField]
        private bool _expected = true;

        public override IEnumerable<string> BlackboardKeys
        {
            get { yield return _key; }
        }

        protected override BtStatus OnUpdate(BtContext context)
        {
            return context.Blackboard.GetBool(_key) == _expected ? BtStatus.Success : BtStatus.Failure;
        }
    }

    [Serializable]
    [BtNode("Set Flag", "Action", "Sets a true/false blackboard key, then succeeds.")]
    public sealed class BtSetFlag : BtNode
    {
        [SerializeField]
        private string _key = "alerted";

        [SerializeField]
        private bool _value = true;

        public override IEnumerable<string> BlackboardKeys
        {
            get { yield return _key; }
        }

        protected override BtStatus OnUpdate(BtContext context)
        {
            context.Blackboard.SetBool(_key, _value);
            return BtStatus.Success;
        }
    }
}
