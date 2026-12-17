using System;
using System.Collections.Generic;
using System.Globalization;

namespace Studio.Editor.Modules.PhysicsTools
{
    /// <summary>
    /// The physics checks as plain functions of a <see cref="PhysicsSnapshot"/>: Rigidbodies without colliders, concave
    /// mesh colliders Unity cannot simulate, bad scales, static colliders that are animated, Batching Static Rigidbodies,
    /// triggers that can never fire and extreme masses. It touches no Unity scene, so it can be tested without one.
    /// </summary>
    public static class PhysicsValidator
    {
        public static PhysicsReport Analyze(PhysicsSnapshot snapshot, PhysicsRules rules)
        {
            var findings = new List<PhysicsFinding>();
            CheckColliders(snapshot, rules, findings);
            CheckBodies(snapshot, rules, findings);
            CheckTriggers(snapshot, findings);

            findings.Sort(Compare);
            return new PhysicsReport(findings, snapshot.Colliders.Count, snapshot.Bodies.Count);
        }

        private static void CheckColliders(PhysicsSnapshot snapshot, PhysicsRules rules, List<PhysicsFinding> findings)
        {
            for (var i = 0; i < snapshot.Colliders.Count; i++)
            {
                var collider = snapshot.Colliders[i];

                if (collider.Kind == ColliderKind.Mesh && !collider.MeshConvex)
                {
                    if (collider.IsTrigger)
                    {
                        findings.Add(new PhysicsFinding(
                            PhysicsRule.ConcaveMeshCollider,
                            PhysicsSeverity.Error,
                            "'" + collider.Path + "' is a trigger with a concave Mesh Collider. Unity only supports convex triggers: turn on Convex.",
                            collider.Path));
                    }
                    else if (collider.HasBody && !collider.BodyKinematic)
                    {
                        findings.Add(new PhysicsFinding(
                            PhysicsRule.ConcaveMeshCollider,
                            PhysicsSeverity.Error,
                            "'" + collider.Path + "' has a concave Mesh Collider on a Rigidbody that moves. Unity does not simulate it: turn on Convex, or use primitive colliders.",
                            collider.Path));
                    }
                }

                if (collider.NegativeScale)
                {
                    findings.Add(new PhysicsFinding(
                        PhysicsRule.NegativeScale,
                        PhysicsSeverity.Warning,
                        "'" + collider.Path + "' has a negative scale. Colliders can behave oddly when mirrored: flip the model instead.",
                        collider.Path));
                }

                if (collider.NonUniformScale && (collider.Kind == ColliderKind.Sphere || collider.Kind == ColliderKind.Capsule))
                {
                    findings.Add(new PhysicsFinding(
                        PhysicsRule.NonUniformScale,
                        PhysicsSeverity.Warning,
                        "'" + collider.Path + "' has a " + collider.Kind.ToString().ToLowerInvariant() + " collider with a scale that differs between axes. It cannot stretch, so it will not match the model.",
                        collider.Path));
                }

                if (!collider.HasBody && collider.Animated && !collider.IsTrigger && collider.Kind != ColliderKind.CharacterController)
                {
                    findings.Add(new PhysicsFinding(
                        PhysicsRule.MovingStaticCollider,
                        PhysicsSeverity.Warning,
                        "'" + collider.Path + "' is a static collider moved by an animation. Add a kinematic Rigidbody so Unity does not rebuild its data every frame.",
                        collider.Path));
                }

                if (rules.ReportTriggersWithoutBody && collider.IsTrigger && !collider.HasBody)
                {
                    findings.Add(new PhysicsFinding(
                        PhysicsRule.TriggerWithoutBody,
                        PhysicsSeverity.Info,
                        "Trigger '" + collider.Path + "' has no Rigidbody. It only reports an object that has one (or a Character Controller).",
                        collider.Path));
                }
            }
        }

        private static void CheckBodies(PhysicsSnapshot snapshot, PhysicsRules rules, List<PhysicsFinding> findings)
        {
            for (var i = 0; i < snapshot.Bodies.Count; i++)
            {
                var body = snapshot.Bodies[i];
                if (body.AttachedColliders == 0)
                {
                    findings.Add(new PhysicsFinding(
                        PhysicsRule.RigidbodyWithoutCollider,
                        PhysicsSeverity.Warning,
                        "'" + body.Path + "' has a Rigidbody but no collider, so it falls through everything.",
                        body.Path));
                }

                if (body.IsKinematic)
                {
                    continue;
                }

                if (body.BatchingStatic)
                {
                    findings.Add(new PhysicsFinding(
                        PhysicsRule.StaticWithRigidbody,
                        PhysicsSeverity.Warning,
                        "'" + body.Path + "' moves under physics but is marked Batching Static, so its mesh is merged and will not follow.",
                        body.Path));
                }

                if (rules.MinMass > 0f && body.Mass < rules.MinMass)
                {
                    findings.Add(new PhysicsFinding(
                        PhysicsRule.ExtremeMass,
                        PhysicsSeverity.Warning,
                        "'" + body.Path + "' weighs only " + Format(body.Mass) + ". Very light bodies jitter against heavier ones.",
                        body.Path));
                }
                else if (rules.MaxMass > 0f && body.Mass > rules.MaxMass)
                {
                    findings.Add(new PhysicsFinding(
                        PhysicsRule.ExtremeMass,
                        PhysicsSeverity.Warning,
                        "'" + body.Path + "' weighs " + Format(body.Mass) + ". Very heavy bodies make the solver unstable.",
                        body.Path));
                }
            }
        }

        private static void CheckTriggers(PhysicsSnapshot snapshot, List<PhysicsFinding> findings)
        {
            var triggers = new Dictionary<string, int>(StringComparer.Ordinal);
            var movers = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < snapshot.Colliders.Count; i++)
            {
                var collider = snapshot.Colliders[i];
                if (collider.IsTrigger)
                {
                    triggers.TryGetValue(collider.SceneName, out var count);
                    triggers[collider.SceneName] = count + 1;
                }
                else if (collider.Kind == ColliderKind.CharacterController)
                {
                    movers.Add(collider.SceneName);
                }
            }

            for (var i = 0; i < snapshot.Bodies.Count; i++)
            {
                movers.Add(snapshot.Bodies[i].SceneName);
            }

            foreach (var pair in triggers)
            {
                if (!movers.Contains(pair.Key))
                {
                    findings.Add(new PhysicsFinding(
                        PhysicsRule.TriggersNeverFire,
                        PhysicsSeverity.Warning,
                        "Scene '" + pair.Key + "' has " + pair.Value + " trigger(s) but no Rigidbody or Character Controller, so none can fire (unless something is spawned at runtime).",
                        pair.Key));
                }
            }
        }

        private static string Format(float value)
        {
            return value.ToString("0.###", CultureInfo.InvariantCulture);
        }

        private static int Compare(PhysicsFinding a, PhysicsFinding b)
        {
            var bySeverity = a.Severity.CompareTo(b.Severity);
            if (bySeverity != 0)
            {
                return bySeverity;
            }

            var byRule = a.Rule.CompareTo(b.Rule);
            return byRule != 0 ? byRule : string.CompareOrdinal(a.Message, b.Message);
        }
    }
}
