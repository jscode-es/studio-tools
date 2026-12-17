namespace Studio.Runtime.AI.BehaviourTree
{
    /// <summary>The result of ticking a node.</summary>
    public enum BtStatus
    {
        /// <summary>The node is not running (never ticked, or interrupted).</summary>
        Inactive,

        /// <summary>The node needs more ticks to finish.</summary>
        Running,

        Success,

        Failure,
    }
}
