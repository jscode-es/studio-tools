using System;
using UnityEngine;

namespace Studio.Runtime.AI.BehaviourTree
{
    [Serializable]
    [BtNode("Log", "Action", "Writes a message to the Console, then succeeds. Handy to follow a tree while building it.")]
    public sealed class BtLog : BtNode
    {
        [SerializeField]
        private string _message = "Behaviour tree";

        protected override BtStatus OnUpdate(BtContext context)
        {
            var owner = context.Owner;
            Debug.Log(owner != null ? $"[{owner.name}] {_message}" : _message, owner);
            return BtStatus.Success;
        }
    }
}
