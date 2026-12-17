using NUnit.Framework;
using UnityEngine;

namespace Studio.Editor.Modules.SceneAuditor.Tests
{
    public sealed class SceneAuditFormatAndCollectorTests
    {
        [Test]
        public void Format_CountsUseThousandsSeparators()
        {
            Assert.AreEqual("1,234,567", SceneAuditFormat.Value(1234567, SceneMetricUnit.Count));
            Assert.AreEqual("0", SceneAuditFormat.Value(0, SceneMetricUnit.Count));
        }

        [Test]
        public void Format_BytesAreShownInMegabytes()
        {
            Assert.AreEqual("1.5 MB", SceneAuditFormat.Value(1572864, SceneMetricUnit.Bytes));
            Assert.AreEqual("0 MB", SceneAuditFormat.Value(0, SceneMetricUnit.Bytes));
        }

        [Test]
        public void Format_MetricShowsTheLimitOnlyWhenThereIsOne()
        {
            var withLimit = new SceneMetric(SceneMetricId.Triangles, "Triangles", SceneMetricUnit.Count, 500, 1000, BudgetStatus.Ok);
            var withoutLimit = new SceneMetric(SceneMetricId.Triangles, "Triangles", SceneMetricUnit.Count, 500, 0, BudgetStatus.NotSet);

            Assert.AreEqual("500 / 1,000", SceneAuditFormat.Metric(withLimit));
            Assert.AreEqual("500", SceneAuditFormat.Metric(withoutLimit));
            Assert.AreEqual("50%", SceneAuditFormat.Percent(withLimit.Ratio));
        }

        [Test]
        public void PlatformBudget_CloneIsIndependent()
        {
            var original = new PlatformBudget { Name = "PC", MaxTriangles = 10 };

            var copy = original.Clone();
            copy.MaxTriangles = 99;
            copy.Name = "Other";

            Assert.AreEqual(10, original.MaxTriangles);
            Assert.AreEqual("PC", original.Name);
        }

        [Test]
        public void CountTriangles_NullMeshIsZero()
        {
            Assert.AreEqual(0, SceneSnapshotCollector.CountTriangles(null));
        }

        [Test]
        public void CountTriangles_CountsTrianglesAndQuadsButNotLines()
        {
            var mesh = new Mesh();
            try
            {
                mesh.SetVertices(new[] { Vector3.zero, Vector3.right, Vector3.up, new Vector3(1f, 1f, 0f) });
                mesh.subMeshCount = 3;
                mesh.SetIndices(new[] { 0, 1, 2, 1, 3, 2 }, MeshTopology.Triangles, 0);
                mesh.SetIndices(new[] { 0, 1, 3, 2 }, MeshTopology.Quads, 1);
                mesh.SetIndices(new[] { 0, 1 }, MeshTopology.Lines, 2);

                Assert.AreEqual(4, SceneSnapshotCollector.CountTriangles(mesh), "2 triangles, plus a quad that draws 2, plus nothing for the line.");
            }
            finally
            {
                Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void Collector_WithNoScenes_IsDoneAndEmpty()
        {
            var collector = new SceneSnapshotCollector(new System.Collections.Generic.List<UnityEngine.SceneManagement.Scene>());

            Assert.IsTrue(collector.IsDone);
            Assert.AreEqual(1f, collector.Progress);
            Assert.AreEqual("(no scene)", collector.Snapshot.SceneName);
            Assert.AreEqual(0, collector.Snapshot.Renderables.Count);
        }
    }
}
