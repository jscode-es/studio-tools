using System.Linq;
using NUnit.Framework;

namespace Studio.Editor.Modules.PhysicsTools.Tests
{
    public sealed class PhysicsValidatorTests
    {
        private static PhysicsReport Run(PhysicsSnapshot snapshot, PhysicsRules rules = null)
        {
            return PhysicsValidator.Analyze(snapshot, rules ?? PhysicsRules.Default());
        }

        private static int Count(PhysicsReport report, PhysicsRule rule)
        {
            return report.Findings.Count(f => f.Rule == rule);
        }

        private static ColliderInfo Collider(string path, ColliderKind kind = ColliderKind.Box)
        {
            return new ColliderInfo { Path = path, SceneName = "Level", Kind = kind };
        }

        private static BodyInfo Body(string path, float mass = 1f, int colliders = 1)
        {
            return new BodyInfo { Path = path, SceneName = "Level", Mass = mass, AttachedColliders = colliders };
        }

        [Test]
        public void EmptySnapshot_HasNoFindings()
        {
            var report = Run(new PhysicsSnapshot());

            Assert.AreEqual(0, report.Findings.Count);
            Assert.AreEqual("0 collider(s), 0 Rigidbody(ies): 0 error(s), 0 warning(s).", report.Summary());
        }

        [Test]
        public void ConcaveMeshOnAMovingBody_IsAnError()
        {
            var snapshot = new PhysicsSnapshot();
            var collider = Collider("Crate", ColliderKind.Mesh);
            collider.HasBody = true;
            snapshot.Colliders.Add(collider);

            var report = Run(snapshot);

            Assert.AreEqual(1, Count(report, PhysicsRule.ConcaveMeshCollider));
            Assert.AreEqual(1, report.Count(PhysicsSeverity.Error));
        }

        [Test]
        public void ConcaveMeshOnAKinematicBody_IsFine()
        {
            var snapshot = new PhysicsSnapshot();
            var collider = Collider("Door", ColliderKind.Mesh);
            collider.HasBody = true;
            collider.BodyKinematic = true;
            snapshot.Colliders.Add(collider);

            Assert.AreEqual(0, Count(Run(snapshot), PhysicsRule.ConcaveMeshCollider));
        }

        [Test]
        public void ConcaveMeshWithoutABody_IsFine()
        {
            var snapshot = new PhysicsSnapshot();
            snapshot.Colliders.Add(Collider("Level", ColliderKind.Mesh));

            Assert.AreEqual(0, Count(Run(snapshot), PhysicsRule.ConcaveMeshCollider));
        }

        [Test]
        public void ConcaveMeshTrigger_IsAnError()
        {
            var snapshot = new PhysicsSnapshot();
            var collider = Collider("Zone", ColliderKind.Mesh);
            collider.IsTrigger = true;
            snapshot.Colliders.Add(collider);

            Assert.AreEqual(1, Count(Run(snapshot), PhysicsRule.ConcaveMeshCollider));
        }

        [Test]
        public void ConvexMeshOnAMovingBody_IsFine()
        {
            var snapshot = new PhysicsSnapshot();
            var collider = Collider("Crate", ColliderKind.Mesh);
            collider.HasBody = true;
            collider.MeshConvex = true;
            snapshot.Colliders.Add(collider);

            Assert.AreEqual(0, Count(Run(snapshot), PhysicsRule.ConcaveMeshCollider));
        }

        [Test]
        public void NegativeScale_IsAWarning()
        {
            var snapshot = new PhysicsSnapshot();
            var collider = Collider("Mirror");
            collider.NegativeScale = true;
            snapshot.Colliders.Add(collider);

            var report = Run(snapshot);

            Assert.AreEqual(1, Count(report, PhysicsRule.NegativeScale));
            Assert.AreEqual(1, report.Count(PhysicsSeverity.Warning));
        }

        [Test]
        public void NonUniformScale_OnlyMattersForSpheresAndCapsules()
        {
            var snapshot = new PhysicsSnapshot();
            var sphere = Collider("Ball", ColliderKind.Sphere);
            sphere.NonUniformScale = true;
            var capsule = Collider("Pill", ColliderKind.Capsule);
            capsule.NonUniformScale = true;
            var box = Collider("Slab");
            box.NonUniformScale = true;
            snapshot.Colliders.Add(sphere);
            snapshot.Colliders.Add(capsule);
            snapshot.Colliders.Add(box);

            Assert.AreEqual(2, Count(Run(snapshot), PhysicsRule.NonUniformScale));
        }

        [Test]
        public void AnimatedStaticCollider_IsAWarning()
        {
            var snapshot = new PhysicsSnapshot();
            var collider = Collider("Elevator");
            collider.Animated = true;
            snapshot.Colliders.Add(collider);

            Assert.AreEqual(1, Count(Run(snapshot), PhysicsRule.MovingStaticCollider));
        }

        [Test]
        public void AnimatedColliderWithABody_OrAsATrigger_IsFine()
        {
            var snapshot = new PhysicsSnapshot();
            var withBody = Collider("Elevator");
            withBody.Animated = true;
            withBody.HasBody = true;
            withBody.BodyKinematic = true;
            var trigger = Collider("Zone");
            trigger.Animated = true;
            trigger.IsTrigger = true;
            snapshot.Colliders.Add(withBody);
            snapshot.Colliders.Add(trigger);

            Assert.AreEqual(0, Count(Run(snapshot), PhysicsRule.MovingStaticCollider));
        }

        [Test]
        public void RigidbodyWithoutColliders_IsAWarning()
        {
            var snapshot = new PhysicsSnapshot();
            snapshot.Bodies.Add(Body("Ghost", 1f, 0));

            Assert.AreEqual(1, Count(Run(snapshot), PhysicsRule.RigidbodyWithoutCollider));
        }

        [Test]
        public void MovingBodyMarkedBatchingStatic_IsAWarning_ButKinematicIsNot()
        {
            var snapshot = new PhysicsSnapshot();
            var moving = Body("Barrel");
            moving.BatchingStatic = true;
            var kinematic = Body("Platform");
            kinematic.BatchingStatic = true;
            kinematic.IsKinematic = true;
            snapshot.Bodies.Add(moving);
            snapshot.Bodies.Add(kinematic);

            Assert.AreEqual(1, Count(Run(snapshot), PhysicsRule.StaticWithRigidbody));
        }

        [Test]
        public void Mass_IsCheckedWithExclusiveLimits()
        {
            var snapshot = new PhysicsSnapshot();
            snapshot.Bodies.Add(Body("Light", 0.005f));
            snapshot.Bodies.Add(Body("AtMin", 0.01f));
            snapshot.Bodies.Add(Body("AtMax", 10000f));
            snapshot.Bodies.Add(Body("Heavy", 20000f));
            snapshot.Bodies.Add(Body("Normal", 80f));

            var report = Run(snapshot);

            Assert.AreEqual(2, Count(report, PhysicsRule.ExtremeMass));
            Assert.IsTrue(report.Findings.Any(f => f.Location == "Light"));
            Assert.IsTrue(report.Findings.Any(f => f.Location == "Heavy"));
        }

        [Test]
        public void Mass_IsNotCheckedOnKinematicBodies()
        {
            var snapshot = new PhysicsSnapshot();
            var body = Body("Platform", 50000f);
            body.IsKinematic = true;
            snapshot.Bodies.Add(body);

            Assert.AreEqual(0, Count(Run(snapshot), PhysicsRule.ExtremeMass));
        }

        [Test]
        public void ALimitOfZero_DisablesTheMassCheck()
        {
            var snapshot = new PhysicsSnapshot();
            snapshot.Bodies.Add(Body("Light", 0.0001f));
            snapshot.Bodies.Add(Body("Heavy", 99999f));

            var report = Run(snapshot, new PhysicsRules(0f, 0f, false));

            Assert.AreEqual(0, Count(report, PhysicsRule.ExtremeMass));
        }

        [Test]
        public void TriggersInASceneWithNothingThatMoves_AreAWarning()
        {
            var snapshot = new PhysicsSnapshot();
            var trigger = Collider("Zone");
            trigger.IsTrigger = true;
            snapshot.Colliders.Add(trigger);
            snapshot.Colliders.Add(Collider("Floor"));

            var report = Run(snapshot);

            Assert.AreEqual(1, Count(report, PhysicsRule.TriggersNeverFire));
            StringAssert.Contains("Level", report.Findings[0].Location);
        }

        [Test]
        public void ARigidbodyOrCharacterControllerInTheScene_LetsTriggersFire()
        {
            var withBody = new PhysicsSnapshot();
            var trigger = Collider("Zone");
            trigger.IsTrigger = true;
            withBody.Colliders.Add(trigger);
            withBody.Bodies.Add(Body("Crate"));

            var withController = new PhysicsSnapshot();
            withController.Colliders.Add(trigger);
            withController.Colliders.Add(Collider("Player", ColliderKind.CharacterController));

            Assert.AreEqual(0, Count(Run(withBody), PhysicsRule.TriggersNeverFire));
            Assert.AreEqual(0, Count(Run(withController), PhysicsRule.TriggersNeverFire));
        }

        [Test]
        public void TriggersAreCheckedPerScene()
        {
            var snapshot = new PhysicsSnapshot();
            var trigger = Collider("Zone");
            trigger.IsTrigger = true;
            trigger.SceneName = "A";
            snapshot.Colliders.Add(trigger);
            var crate = Body("Crate");
            crate.SceneName = "B";
            snapshot.Bodies.Add(crate);

            Assert.AreEqual(1, Count(Run(snapshot), PhysicsRule.TriggersNeverFire));
        }

        [Test]
        public void TriggerWithoutBody_IsOnlyReportedWhenAsked()
        {
            var snapshot = new PhysicsSnapshot();
            var trigger = Collider("Zone");
            trigger.IsTrigger = true;
            snapshot.Colliders.Add(trigger);
            snapshot.Bodies.Add(Body("Crate"));

            var quiet = Run(snapshot, new PhysicsRules(0.01f, 10000f, false));
            var verbose = Run(snapshot, new PhysicsRules(0.01f, 10000f, true));

            Assert.AreEqual(0, Count(quiet, PhysicsRule.TriggerWithoutBody));
            Assert.AreEqual(1, Count(verbose, PhysicsRule.TriggerWithoutBody));
            Assert.AreEqual(PhysicsSeverity.Info, verbose.Findings.First(f => f.Rule == PhysicsRule.TriggerWithoutBody).Severity);
        }

        [Test]
        public void Findings_AreSortedBySeverityFirst()
        {
            var snapshot = new PhysicsSnapshot();
            var negative = Collider("Mirror");
            negative.NegativeScale = true;
            var concave = Collider("Crate", ColliderKind.Mesh);
            concave.HasBody = true;
            snapshot.Colliders.Add(negative);
            snapshot.Colliders.Add(concave);

            var report = Run(snapshot);

            Assert.AreEqual(PhysicsSeverity.Error, report.Findings[0].Severity);
            Assert.AreEqual(PhysicsSeverity.Warning, report.Findings[1].Severity);
        }

        [Test]
        public void Summary_CountsEverything()
        {
            var snapshot = new PhysicsSnapshot();
            snapshot.Colliders.Add(Collider("Floor"));
            snapshot.Bodies.Add(Body("Ghost", 1f, 0));

            Assert.AreEqual("1 collider(s), 1 Rigidbody(ies): 0 error(s), 1 warning(s).", Run(snapshot).Summary());
        }
    }
}
