namespace Studio.Editor.Modules.PhysicsTools
{
    /// <summary>An immutable copy of the validator's settings for one run.</summary>
    public sealed class PhysicsRules
    {
        public PhysicsRules(float minMass, float maxMass, bool reportTriggersWithoutBody)
        {
            MinMass = minMass;
            MaxMass = maxMass;
            ReportTriggersWithoutBody = reportTriggersWithoutBody;
        }

        /// <summary>A Rigidbody that moves and weighs less than this is flagged. 0 disables the check.</summary>
        public float MinMass { get; }

        /// <summary>A Rigidbody that moves and weighs more than this is flagged. 0 disables the check.</summary>
        public float MaxMass { get; }

        /// <summary>Mention every trigger that has no Rigidbody of its own (an information line, not a problem).</summary>
        public bool ReportTriggersWithoutBody { get; }

        public static PhysicsRules Default()
        {
            return new PhysicsRules(0.01f, 10000f, false);
        }
    }
}
