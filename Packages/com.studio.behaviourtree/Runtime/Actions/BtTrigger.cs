using System;
using System.Collections.Generic;
using UnityEngine;

namespace Studio.Runtime.AI.BehaviourTree
{
    /// <summary>
    /// How a tree asks the game to do something (attack, play a sound, open a door): it raises a named trigger on
    /// the runner, and the game listens to it.
    /// </summary>
    [Serializable]
    [BtNode("Trigger", "Action", "Raises a named trigger on the runner (for example 'attack') and succeeds. The game decides what it does.")]
    public sealed class BtTrigger : BtNode
    {
        [SerializeField]
        private string _triggerName = "attack";

        public string TriggerName
        {
            get => _triggerName;
            set => _triggerName = value;
        }

        public override void Validate(IList<string> problems)
        {
            if (string.IsNullOrWhiteSpace(_triggerName))
            {
                problems.Add("The trigger has no name.");
            }
        }

        protected override BtStatus OnUpdate(BtContext context)
        {
            if (context.Runner == null)
            {
                return BtStatus.Failure;
            }

            context.Runner.RaiseTrigger(_triggerName);
            return BtStatus.Success;
        }
    }
}
