using NUnit.Framework;
using Studio.Editor.Core;
using UnityEngine;

namespace Studio.Editor.Modules.LevelDesign.Tests
{
    public sealed class DecalGeometryTests
    {
        [Test]
        public void FreePose_ProjectsIntoTheSurface_FromAboveIt()
        {
            var normal = new Vector3(0f, 1f, 1f).normalized;

            DecalGeometry.FreePose(new Vector3(3f, 2f, 1f), normal, 1f, 0f, out var position, out var rotation);

            var forward = rotation * Vector3.forward;
            Assert.AreEqual(-normal.x, forward.x, 1e-4f);
            Assert.AreEqual(-normal.y, forward.y, 1e-4f);
            Assert.AreEqual(-normal.z, forward.z, 1e-4f);
            Assert.AreEqual(DecalGeometry.Lift(1f), Vector3.Distance(position, new Vector3(3f, 2f, 1f)), 1e-4f);
            Assert.Greater(Vector3.Dot(position - new Vector3(3f, 2f, 1f), normal), 0f);
        }

        [Test]
        public void FreePose_RollTurnsThePictureButNotTheProjection()
        {
            DecalGeometry.FreePose(Vector3.zero, Vector3.up, 1f, 0f, out _, out var plain);
            DecalGeometry.FreePose(Vector3.zero, Vector3.up, 1f, 90f, out _, out var rolled);

            Assert.AreEqual(0f, Vector3.Distance(plain * Vector3.forward, rolled * Vector3.forward), 1e-4f);
            Assert.Greater(Vector3.Distance(plain * Vector3.right, rolled * Vector3.right), 1f);
        }

        [Test]
        public void FreePose_SurvivesFlatAndDegenerateNormals()
        {
            foreach (var normal in new[] { Vector3.up, Vector3.down, Vector3.zero })
            {
                DecalGeometry.FreePose(Vector3.one, normal, 0f, 10f, out var position, out var rotation);

                Assert.IsFalse(float.IsNaN(position.x) || float.IsNaN(rotation.x), "Normal " + normal);
                Assert.AreEqual(1f, Quaternion.Dot(rotation, rotation), 1e-3f);
            }
        }

        [Test]
        public void PrefabProjector_ProjectsAlongTheRootsDownAxis_FromAboveTheSurface()
        {
            var forward = DecalGeometry.PrefabProjectorRotation() * Vector3.forward;

            Assert.AreEqual(0f, forward.x, 1e-4f);
            Assert.AreEqual(-1f, forward.y, 1e-4f);
            Assert.AreEqual(0f, forward.z, 1e-4f);
            Assert.AreEqual(DecalGeometry.Lift(2f), DecalGeometry.PrefabProjectorPosition(2f).y, 1e-5f);
        }

        [Test]
        public void TheBox_StartsAtTheProjectorAndReachesDeepBelowTheSurface()
        {
            Assert.AreEqual(0.5f, DecalGeometry.BoxPivot(1f).z, 1e-5f);
            Assert.Less(DecalGeometry.Lift(1f), 0.5f, "Most of the box must be below the surface");
            Assert.Greater(DecalGeometry.Lift(0f), 0f);
        }
    }

    public sealed class DecalChecksTests
    {
        private static StudioInspectorReport Evaluate(DecalFacts facts)
        {
            var report = new StudioInspectorReport();
            DecalChecks.Evaluate(report, facts);
            return report;
        }

        [Test]
        public void WithoutUrp_IsAnError()
        {
            var report = Evaluate(new DecalFacts(false, 0, 0, 0));

            Assert.IsTrue(report.HasProblems);
            Assert.AreEqual(1, report.Count);
            Assert.AreEqual(StudioMessageSeverity.Error, report.Messages[0].Severity);
        }

        [Test]
        public void ARendererWithoutTheFeature_Warns()
        {
            var report = Evaluate(new DecalFacts(true, 2, 1, 0));

            Assert.AreEqual(1, report.Count);
            Assert.AreEqual(StudioMessageSeverity.Warning, report.Messages[0].Severity);
            StringAssert.Contains("1 of 2", report.Messages[0].Text);
        }

        [Test]
        public void EverythingReady_OnlySaysSo()
        {
            var report = Evaluate(new DecalFacts(true, 1, 1, 0));

            Assert.IsFalse(report.HasProblems);
            Assert.AreEqual(1, report.Count);
            Assert.AreEqual(StudioMessageSeverity.Info, report.Messages[0].Severity);
        }

        [Test]
        public void InvalidMaterials_Warn()
        {
            var report = Evaluate(new DecalFacts(true, 1, 1, 3));

            Assert.AreEqual(1, report.Count);
            StringAssert.Contains("3 selected", report.Messages[0].Text);
        }

        [Test]
        public void NoUniversalRenderer_Warns()
        {
            var report = Evaluate(new DecalFacts(true, 0, 0, 0));

            Assert.AreEqual(1, report.Count);
            Assert.AreEqual(StudioMessageSeverity.Warning, report.Messages[0].Severity);
        }
    }
}
