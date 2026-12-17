using NUnit.Framework;

namespace Studio.Editor.Modules.SceneAuditor.Tests
{
    public sealed class SceneAuditTopObjectsTests
    {
        private static SceneSnapshot Scene()
        {
            var snapshot = new SceneSnapshot("S");

            var rock = SceneAuditTestData.Renderable("Rock", 500, "stone");
            rock.TextureKeys.Add("rock_albedo");
            var house = SceneAuditTestData.Renderable("House", 9000, "wall", "roof", "glass");
            var statue = SceneAuditTestData.Renderable("Statue", 2000, "marble");
            statue.TextureKeys.Add("statue_albedo");
            snapshot.Renderables.Add(rock);
            snapshot.Renderables.Add(house);
            snapshot.Renderables.Add(statue);

            snapshot.MeshBytes["mesh_Rock"] = 100;
            snapshot.MeshBytes["mesh_House"] = 400;
            snapshot.MeshBytes["mesh_Statue"] = 200;
            snapshot.TextureBytes["rock_albedo"] = 8000;
            snapshot.TextureBytes["statue_albedo"] = 1000;
            return snapshot;
        }

        [Test]
        public void SortByTriangles_PutsTheHeaviestFirst()
        {
            var report = SceneAuditAnalyzer.Analyze(Scene(), SceneAuditTestData.Rules(sort: SceneObjectSort.Triangles));

            Assert.AreEqual("House", report.TopObjects[0].Name);
            Assert.AreEqual("Statue", report.TopObjects[1].Name);
            Assert.AreEqual("Rock", report.TopObjects[2].Name);
        }

        [Test]
        public void SortByDrawCalls_UsesMaterialSlots()
        {
            var report = SceneAuditAnalyzer.Analyze(Scene(), SceneAuditTestData.Rules(sort: SceneObjectSort.DrawCalls));

            Assert.AreEqual("House", report.TopObjects[0].Name);
            Assert.AreEqual(3, report.TopObjects[0].DrawCalls);
        }

        [Test]
        public void SortByMemory_AddsMeshAndTextures()
        {
            var report = SceneAuditAnalyzer.Analyze(Scene(), SceneAuditTestData.Rules(sort: SceneObjectSort.Memory));

            Assert.AreEqual("Rock", report.TopObjects[0].Name);
            Assert.AreEqual(8100, report.TopObjects[0].MemoryBytes);
            Assert.AreEqual("Statue", report.TopObjects[1].Name);
            Assert.AreEqual(1200, report.TopObjects[1].MemoryBytes);
            Assert.AreEqual("House", report.TopObjects[2].Name);
        }

        [Test]
        public void TopCount_LimitsTheList()
        {
            var report = SceneAuditAnalyzer.Analyze(Scene(), SceneAuditTestData.Rules(top: 2));

            Assert.AreEqual(2, report.TopObjects.Count);
        }

        [Test]
        public void Ties_AreBrokenByPathThenName()
        {
            var snapshot = new SceneSnapshot("S");
            snapshot.Renderables.Add(SceneAuditTestData.Renderable("B", 100, "m"));
            snapshot.Renderables.Add(SceneAuditTestData.Renderable("A", 100, "m"));
            snapshot.Renderables.Add(SceneAuditTestData.Renderable("C", 100, "m"));

            var report = SceneAuditAnalyzer.Analyze(snapshot, SceneAuditTestData.Rules());

            Assert.AreEqual("A", report.TopObjects[0].Name);
            Assert.AreEqual("B", report.TopObjects[1].Name);
            Assert.AreEqual("C", report.TopObjects[2].Name);
        }

        [Test]
        public void Rules_WithSortAndWithBudget_KeepTheRest()
        {
            var rules = SceneAuditTestData.Rules(top: 5, lodThreshold: 123, warningRatio: 0.5f);

            var sorted = rules.WithSort(SceneObjectSort.Memory);
            var rebudgeted = rules.WithBudget(SceneAuditTestData.Budget(triangles: 7));

            Assert.AreEqual(SceneObjectSort.Memory, sorted.Sort);
            Assert.AreEqual(5, sorted.TopCount);
            Assert.AreEqual(123, sorted.LodTriangleThreshold);
            Assert.AreEqual(7, rebudgeted.Budget.MaxTriangles);
            Assert.AreEqual(0.5f, rebudgeted.WarningRatio);
            Assert.AreEqual(SceneObjectSort.Triangles, rebudgeted.Sort);
        }

        [Test]
        public void Rules_ClampInvalidValues()
        {
            var rules = new SceneAuditorRules(null, 0, -5, -1, -1, 3f, SceneObjectSort.Triangles);

            Assert.AreEqual(1, rules.TopCount);
            Assert.AreEqual(0, rules.LodTriangleThreshold);
            Assert.AreEqual(0, rules.SimpleColliderMaxTriangles);
            Assert.AreEqual(0, rules.HeavyColliderTriangles);
            Assert.AreEqual(1f, rules.WarningRatio);
            Assert.IsNotNull(rules.Budget);
        }

        [Test]
        public void Rules_CopyTheBudget_SoLaterEditsDoNotLeakIn()
        {
            var budget = SceneAuditTestData.Budget(triangles: 10);
            var rules = SceneAuditTestData.Rules(budget);

            budget.MaxTriangles = 999;

            Assert.AreEqual(10, rules.Budget.MaxTriangles);
        }
    }
}
