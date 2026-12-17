using NUnit.Framework;

namespace Studio.Editor.Modules.SceneAuditor.Tests
{
    public sealed class SceneAuditAnalyzerTests
    {
        [Test]
        public void Evaluate_NoLimit_IsNotSet()
        {
            Assert.AreEqual(BudgetStatus.NotSet, SceneAuditAnalyzer.Evaluate(1000, 0, 0.75f));
        }

        [Test]
        public void Evaluate_UsesWarningRatioAndLimit()
        {
            Assert.AreEqual(BudgetStatus.Ok, SceneAuditAnalyzer.Evaluate(74, 100, 0.75f));
            Assert.AreEqual(BudgetStatus.Warning, SceneAuditAnalyzer.Evaluate(75, 100, 0.75f));
            Assert.AreEqual(BudgetStatus.Warning, SceneAuditAnalyzer.Evaluate(100, 100, 0.75f), "Reaching the limit exactly is not over it.");
            Assert.AreEqual(BudgetStatus.Over, SceneAuditAnalyzer.Evaluate(101, 100, 0.75f));
        }

        [Test]
        public void Analyze_NullArguments_Throw()
        {
            Assert.Throws<System.ArgumentNullException>(() => SceneAuditAnalyzer.Analyze(null, SceneAuditTestData.Rules()));
            Assert.Throws<System.ArgumentNullException>(() => SceneAuditAnalyzer.Analyze(new SceneSnapshot("S"), null));
        }

        [Test]
        public void Analyze_EmptyScene_ReportsZeros()
        {
            var report = SceneAuditAnalyzer.Analyze(new SceneSnapshot("Empty"), SceneAuditTestData.Rules(SceneAuditTestData.Budget(triangles: 100)));

            Assert.AreEqual("Empty", report.SceneName);
            Assert.AreEqual("Test", report.PlatformName);
            Assert.AreEqual(0, report.ObjectCount);
            Assert.AreEqual(7, report.Metrics.Count);
            Assert.AreEqual(0, SceneAuditTestData.Metric(report, SceneMetricId.Triangles).Value);
            Assert.AreEqual(0, report.TopObjects.Count);
            Assert.AreEqual(0, report.Findings.Count);
            Assert.AreEqual(BudgetStatus.Ok, report.OverallStatus);
        }

        [Test]
        public void Analyze_SecondaryLodLevels_AreNotCounted()
        {
            var snapshot = new SceneSnapshot("S");
            snapshot.Renderables.Add(SceneAuditTestData.Renderable("Tree_LOD0", 10000, "m1"));
            var lod1 = SceneAuditTestData.Renderable("Tree_LOD1", 2500, "m1");
            lod1.IsSecondaryLod = true;
            snapshot.Renderables.Add(lod1);

            var report = SceneAuditAnalyzer.Analyze(snapshot, SceneAuditTestData.Rules());

            Assert.AreEqual(10000, SceneAuditTestData.Metric(report, SceneMetricId.Triangles).Value);
            Assert.AreEqual(1, report.ObjectCount);
            Assert.AreEqual(1, report.TopObjects.Count);
        }

        [Test]
        public void Analyze_DrawCalls_OnePerMaterialSlotForDynamicObjects()
        {
            var snapshot = new SceneSnapshot("S");
            snapshot.Renderables.Add(SceneAuditTestData.Renderable("A", 10, "m1", "m2"));
            snapshot.Renderables.Add(SceneAuditTestData.Renderable("B", 10, "m1"));

            var report = SceneAuditAnalyzer.Analyze(snapshot, SceneAuditTestData.Rules());

            Assert.AreEqual(3, SceneAuditTestData.Metric(report, SceneMetricId.DrawCalls).Value);
            Assert.AreEqual(2, SceneAuditTestData.Metric(report, SceneMetricId.Materials).Value, "m1 is shared.");
        }

        [Test]
        public void Analyze_DrawCalls_StaticBatchedObjectsShareOneCallPerMaterial()
        {
            var snapshot = new SceneSnapshot("S");
            for (var i = 0; i < 5; i++)
            {
                var wall = SceneAuditTestData.Renderable("Wall" + i, 10, "stone");
                wall.IsStaticBatched = true;
                snapshot.Renderables.Add(wall);
            }

            snapshot.Renderables.Add(SceneAuditTestData.Renderable("Crate", 10, "wood"));

            var report = SceneAuditAnalyzer.Analyze(snapshot, SceneAuditTestData.Rules());

            Assert.AreEqual(2, SceneAuditTestData.Metric(report, SceneMetricId.DrawCalls).Value);
        }

        [Test]
        public void Analyze_Memory_CountsSharedMeshesAndTexturesOnce()
        {
            var snapshot = new SceneSnapshot("S");
            var a = SceneAuditTestData.Renderable("A", 10, "m1");
            a.MeshKey = "shared";
            a.TextureKeys.Add("albedo");
            var b = SceneAuditTestData.Renderable("B", 10, "m1");
            b.MeshKey = "shared";
            b.TextureKeys.Add("albedo");
            b.TextureKeys.Add("normal");
            snapshot.Renderables.Add(a);
            snapshot.Renderables.Add(b);
            snapshot.MeshBytes["shared"] = 1024 * 1024;
            snapshot.TextureBytes["albedo"] = 4L * 1024 * 1024;
            snapshot.TextureBytes["normal"] = 2L * 1024 * 1024;

            var report = SceneAuditAnalyzer.Analyze(snapshot, SceneAuditTestData.Rules());

            Assert.AreEqual(1024 * 1024, SceneAuditTestData.Metric(report, SceneMetricId.MeshMemory).Value);
            Assert.AreEqual(6L * 1024 * 1024, SceneAuditTestData.Metric(report, SceneMetricId.TextureMemory).Value);
        }

        [Test]
        public void Analyze_MemoryLimits_AreInMegabytes()
        {
            var report = SceneAuditAnalyzer.Analyze(new SceneSnapshot("S"), SceneAuditTestData.Rules(SceneAuditTestData.Budget(textureMb: 2, meshMb: 1)));

            Assert.AreEqual(2L * 1024 * 1024, SceneAuditTestData.Metric(report, SceneMetricId.TextureMemory).Limit);
            Assert.AreEqual(1L * 1024 * 1024, SceneAuditTestData.Metric(report, SceneMetricId.MeshMemory).Limit);
        }

        [Test]
        public void Analyze_Lights_CountsRealtimeAndShadowLightsSeparately()
        {
            var snapshot = new SceneSnapshot("S");
            snapshot.Lights.Add(new SceneLightInfo("Sun", "Sun", null) { IsRealtime = true, HasRealtimeShadows = true });
            snapshot.Lights.Add(new SceneLightInfo("Lamp", "Lamp", null) { IsRealtime = true });
            snapshot.Lights.Add(new SceneLightInfo("Mixed", "Mixed", null) { HasRealtimeShadows = true });
            snapshot.Lights.Add(new SceneLightInfo("Baked", "Baked", null));

            var report = SceneAuditAnalyzer.Analyze(snapshot, SceneAuditTestData.Rules());

            Assert.AreEqual(2, SceneAuditTestData.Metric(report, SceneMetricId.RealtimeLights).Value);
            Assert.AreEqual(2, SceneAuditTestData.Metric(report, SceneMetricId.ShadowLights).Value);
        }

        [Test]
        public void Analyze_StatusesFollowTheBudget()
        {
            var snapshot = new SceneSnapshot("S");
            snapshot.Renderables.Add(SceneAuditTestData.Renderable("A", 900, "m1"));
            snapshot.Renderables.Add(SceneAuditTestData.Renderable("B", 100, "m2", "m3"));

            // 1,000 triangles of 800 -> over; 3 draw calls of 4 -> warning; 3 materials of 100 -> ok; lights have no limit.
            var report = SceneAuditAnalyzer.Analyze(snapshot, SceneAuditTestData.Rules(SceneAuditTestData.Budget(triangles: 800, drawCalls: 4, materials: 100)));

            Assert.AreEqual(BudgetStatus.Over, SceneAuditTestData.Metric(report, SceneMetricId.Triangles).Status);
            Assert.AreEqual(BudgetStatus.Warning, SceneAuditTestData.Metric(report, SceneMetricId.DrawCalls).Status);
            Assert.AreEqual(BudgetStatus.Ok, SceneAuditTestData.Metric(report, SceneMetricId.Materials).Status);
            Assert.AreEqual(BudgetStatus.NotSet, SceneAuditTestData.Metric(report, SceneMetricId.RealtimeLights).Status);
            Assert.AreEqual(1, report.OverCount);
            Assert.AreEqual(1, report.WarningCount);
            Assert.AreEqual(BudgetStatus.Over, report.OverallStatus);
        }

        [Test]
        public void Report_WithoutAnyLimit_IsNotSet()
        {
            var report = SceneAuditAnalyzer.Analyze(new SceneSnapshot("S"), SceneAuditTestData.Rules(new PlatformBudget
            {
                MaxTriangles = 0,
                MaxDrawCalls = 0,
                MaxMaterials = 0,
                MaxTextureMemoryMB = 0,
                MaxMeshMemoryMB = 0,
                MaxRealtimeLights = 0,
                MaxShadowLights = 0,
            }));

            Assert.AreEqual(BudgetStatus.NotSet, report.OverallStatus);
        }

        [Test]
        public void Metric_Ratio_IsZeroWithoutLimit()
        {
            var report = SceneAuditAnalyzer.Analyze(new SceneSnapshot("S"), SceneAuditTestData.Rules());

            Assert.AreEqual(0d, SceneAuditTestData.Metric(report, SceneMetricId.Triangles).Ratio);
        }
    }
}
