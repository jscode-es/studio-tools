using NUnit.Framework;

namespace Studio.Editor.Modules.SceneAuditor.Tests
{
    public sealed class SceneAuditFindingsTests
    {
        [Test]
        public void NoLod_FlagsOnlyBigObjectsOutsideLodGroups()
        {
            var snapshot = new SceneSnapshot("S");
            snapshot.Renderables.Add(SceneAuditTestData.Renderable("Big", 6000, "m"));
            snapshot.Renderables.Add(SceneAuditTestData.Renderable("Small", 100, "m"));
            var grouped = SceneAuditTestData.Renderable("Grouped", 9000, "m");
            grouped.IsInLodGroup = true;
            snapshot.Renderables.Add(grouped);

            var report = SceneAuditAnalyzer.Analyze(snapshot, SceneAuditTestData.Rules(lodThreshold: 5000));

            var finding = SceneAuditTestData.Finding(report, "no-lod");
            Assert.IsNotNull(finding);
            Assert.AreEqual(1, finding.Count);
            Assert.AreEqual(SceneFindingSeverity.Info, finding.Severity);
        }

        [Test]
        public void NoLod_ThresholdZeroDisablesTheCheck()
        {
            var snapshot = new SceneSnapshot("S");
            snapshot.Renderables.Add(SceneAuditTestData.Renderable("Big", 60000, "m"));

            var report = SceneAuditAnalyzer.Analyze(snapshot, SceneAuditTestData.Rules(lodThreshold: 0));

            Assert.IsNull(SceneAuditTestData.Finding(report, "no-lod"));
        }

        [Test]
        public void StaticBatching_NeedsASharedMaterialBetweenCandidates()
        {
            var snapshot = new SceneSnapshot("S");
            var a = SceneAuditTestData.Renderable("A", 10, "shared");
            var b = SceneAuditTestData.Renderable("B", 10, "shared");
            var lonely = SceneAuditTestData.Renderable("Lonely", 10, "unique");
            var moving = SceneAuditTestData.Renderable("Moving", 10, "shared");
            a.IsBatchingCandidate = true;
            b.IsBatchingCandidate = true;
            lonely.IsBatchingCandidate = true;
            snapshot.Renderables.Add(a);
            snapshot.Renderables.Add(b);
            snapshot.Renderables.Add(lonely);
            snapshot.Renderables.Add(moving);

            var report = SceneAuditAnalyzer.Analyze(snapshot, SceneAuditTestData.Rules());

            var finding = SceneAuditTestData.Finding(report, "static-batching");
            Assert.IsNotNull(finding);
            Assert.AreEqual(2, finding.Count, "Only the two candidates that share a material.");
        }

        [Test]
        public void StaticBatching_AlreadyStaticObjectsAreNotSuggested()
        {
            var snapshot = new SceneSnapshot("S");
            for (var i = 0; i < 3; i++)
            {
                var wall = SceneAuditTestData.Renderable("Wall" + i, 10, "stone");
                wall.IsBatchingCandidate = true;
                wall.IsStaticBatched = true;
                snapshot.Renderables.Add(wall);
            }

            var report = SceneAuditAnalyzer.Analyze(snapshot, SceneAuditTestData.Rules());

            Assert.IsNull(SceneAuditTestData.Finding(report, "static-batching"));
        }

        [Test]
        public void MeshColliders_SimpleAndHeavyAreReportedApart()
        {
            var snapshot = new SceneSnapshot("S");
            snapshot.MeshColliders.Add(new SceneColliderInfo("Box", "Box", null) { MeshTriangles = 12 });
            snapshot.MeshColliders.Add(new SceneColliderInfo("Terrain", "Terrain", null) { MeshTriangles = 50000 });
            snapshot.MeshColliders.Add(new SceneColliderInfo("ConvexRock", "ConvexRock", null) { MeshTriangles = 50000, IsConvex = true });
            snapshot.MeshColliders.Add(new SceneColliderInfo("Medium", "Medium", null) { MeshTriangles = 500 });
            snapshot.MeshColliders.Add(new SceneColliderInfo("Empty", "Empty", null) { MeshTriangles = 0 });

            var report = SceneAuditAnalyzer.Analyze(snapshot, SceneAuditTestData.Rules(simpleCollider: 24, heavyCollider: 10000));

            Assert.AreEqual(1, SceneAuditTestData.Finding(report, "mesh-collider-simple").Count);
            var heavy = SceneAuditTestData.Finding(report, "mesh-collider-heavy");
            Assert.AreEqual(1, heavy.Count, "A convex collider is limited by Unity, so only the non-convex one counts.");
            Assert.AreEqual(SceneFindingSeverity.Warning, heavy.Severity);
        }

        [Test]
        public void MeshColliders_ZeroThresholdsDisableTheChecks()
        {
            var snapshot = new SceneSnapshot("S");
            snapshot.MeshColliders.Add(new SceneColliderInfo("Box", "Box", null) { MeshTriangles = 12 });
            snapshot.MeshColliders.Add(new SceneColliderInfo("Terrain", "Terrain", null) { MeshTriangles = 50000 });

            var report = SceneAuditAnalyzer.Analyze(snapshot, SceneAuditTestData.Rules(simpleCollider: 0, heavyCollider: 0));

            Assert.IsNull(SceneAuditTestData.Finding(report, "mesh-collider-simple"));
            Assert.IsNull(SceneAuditTestData.Finding(report, "mesh-collider-heavy"));
        }

        [Test]
        public void RealtimeShadows_AreOnlySuggestedWhenTheMetricIsNotComfortable()
        {
            var snapshot = new SceneSnapshot("S");
            snapshot.Lights.Add(new SceneLightInfo("A", "A", null) { IsRealtime = true, HasRealtimeShadows = true });
            snapshot.Lights.Add(new SceneLightInfo("B", "B", null) { IsRealtime = true, HasRealtimeShadows = true });

            var comfortable = SceneAuditAnalyzer.Analyze(snapshot, SceneAuditTestData.Rules(SceneAuditTestData.Budget(shadowLights: 10)));
            var tight = SceneAuditAnalyzer.Analyze(snapshot, SceneAuditTestData.Rules(SceneAuditTestData.Budget(shadowLights: 2)));
            var over = SceneAuditAnalyzer.Analyze(snapshot, SceneAuditTestData.Rules(SceneAuditTestData.Budget(shadowLights: 1)));
            var unlimited = SceneAuditAnalyzer.Analyze(snapshot, SceneAuditTestData.Rules(SceneAuditTestData.Budget()));

            Assert.IsNull(SceneAuditTestData.Finding(comfortable, "realtime-shadows"));
            Assert.AreEqual(SceneFindingSeverity.Info, SceneAuditTestData.Finding(tight, "realtime-shadows").Severity);
            Assert.AreEqual(SceneFindingSeverity.Warning, SceneAuditTestData.Finding(over, "realtime-shadows").Severity);
            Assert.IsNull(SceneAuditTestData.Finding(unlimited, "realtime-shadows"));
        }

        [Test]
        public void CleanScene_HasNoFindings()
        {
            var snapshot = new SceneSnapshot("S");
            snapshot.Renderables.Add(SceneAuditTestData.Renderable("Small", 100, "m"));

            var report = SceneAuditAnalyzer.Analyze(snapshot, SceneAuditTestData.Rules());

            Assert.AreEqual(0, report.Findings.Count);
        }
    }
}
