using System.Collections.Generic;

namespace Studio.Editor.Modules.PhysicsTools
{
    /// <summary>How serious a physics finding is. Errors are set-ups Unity does not support; warnings are probable mistakes.</summary>
    public enum PhysicsSeverity
    {
        Error,
        Warning,
        Info
    }

    /// <summary>The checks of the physics validator.</summary>
    public enum PhysicsRule
    {
        ConcaveMeshCollider,
        RigidbodyWithoutCollider,
        NegativeScale,
        NonUniformScale,
        MovingStaticCollider,
        StaticWithRigidbody,
        TriggersNeverFire,
        TriggerWithoutBody,
        ExtremeMass
    }

    /// <summary>One thing the validator found: what is wrong and which object has it.</summary>
    public sealed class PhysicsFinding
    {
        public PhysicsFinding(PhysicsRule rule, PhysicsSeverity severity, string message, string location)
        {
            Rule = rule;
            Severity = severity;
            Message = message;
            Location = location ?? string.Empty;
        }

        public PhysicsRule Rule { get; }

        public PhysicsSeverity Severity { get; }

        public string Message { get; }

        /// <summary>The path of the scene object, or a scene name.</summary>
        public string Location { get; }
    }

    /// <summary>The result of one validation run.</summary>
    public sealed class PhysicsReport
    {
        public PhysicsReport(List<PhysicsFinding> findings, int colliders, int bodies)
        {
            Findings = findings;
            Colliders = colliders;
            Bodies = bodies;
        }

        public List<PhysicsFinding> Findings { get; }

        public int Colliders { get; }

        public int Bodies { get; }

        public int Count(PhysicsSeverity severity)
        {
            var count = 0;
            for (var i = 0; i < Findings.Count; i++)
            {
                if (Findings[i].Severity == severity)
                {
                    count++;
                }
            }

            return count;
        }

        public string Summary()
        {
            return Colliders + " collider(s), " + Bodies + " Rigidbody(ies): " + Count(PhysicsSeverity.Error) + " error(s), "
                   + Count(PhysicsSeverity.Warning) + " warning(s).";
        }
    }
}
