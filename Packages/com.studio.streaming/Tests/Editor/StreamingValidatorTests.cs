using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Studio.Editor.Modules.Streaming.Tests
{
    public sealed class StreamingValidatorTests
    {
        private const long Megabyte = 1024L * 1024L;

        private static StreamingSnapshot Snapshot(
            float cellSize = 100f,
            int maxLoads = 2,
            List<LayerInfo> layers = null,
            List<CellSceneInfo> cells = null,
            Dictionary<string, SceneFileInfo> files = null,
            List<CellContent> contents = null)
        {
            layers = layers ?? new List<LayerInfo> { new LayerInfo("Base", 300f, 400f) };
            cells = cells ?? new List<CellSceneInfo>
            {
                new CellSceneInfo(0, 0, 0, "Assets/A.unity"),
                new CellSceneInfo(1, 0, 0, "Assets/B.unity")
            };
            files = files ?? new Dictionary<string, SceneFileInfo>
            {
                { "Assets/A.unity", new SceneFileInfo(true, true, Megabyte) },
                { "Assets/B.unity", new SceneFileInfo(true, true, Megabyte) }
            };
            return new StreamingSnapshot(cellSize, maxLoads, layers, cells, files, contents);
        }

        private static StreamingReport Analyze(StreamingSnapshot snapshot) => StreamingValidator.Analyze(snapshot, StreamingRules.Default);

        private static bool Has(StreamingReport report, StreamingRule rule) => report.Findings.Any(f => f.Rule == rule);

        [Test]
        public void ACleanWorldHasNoFindings()
        {
            var report = Analyze(Snapshot());

            CollectionAssert.IsEmpty(report.Findings);
            Assert.AreEqual("2 cell scene(s), 1 layer(s): 0 error(s), 0 warning(s).", report.Summary());
        }

        [Test]
        public void ACellSizeOfZeroIsAnError()
        {
            var report = Analyze(Snapshot(cellSize: 0f));

            Assert.IsTrue(Has(report, StreamingRule.CellSizeInvalid));
            Assert.AreEqual(StreamingSeverity.Error, report.Findings.First(f => f.Rule == StreamingRule.CellSizeInvalid).Severity);
        }

        [Test]
        public void NoLayersIsAnError()
        {
            Assert.IsTrue(Has(Analyze(Snapshot(layers: new List<LayerInfo>(), cells: new List<CellSceneInfo>())), StreamingRule.NoLayers));
        }

        [Test]
        public void AnUnloadRadiusBelowTheLoadRadiusIsAnError()
        {
            var layers = new List<LayerInfo> { new LayerInfo("Base", 300f, 200f) };

            Assert.IsTrue(Has(Analyze(Snapshot(layers: layers)), StreamingRule.LayerRadiusInvalid));
        }

        [Test]
        public void ALoadRadiusUnderHalfACellIsAWarning()
        {
            var layers = new List<LayerInfo> { new LayerInfo("Base", 40f, 60f) };
            var report = Analyze(Snapshot(layers: layers));

            Assert.IsTrue(Has(report, StreamingRule.LoadRadiusSmall));
            Assert.AreEqual(0, report.Count(StreamingSeverity.Error));
        }

        [Test]
        public void DuplicateLayerNamesAreAWarning()
        {
            var layers = new List<LayerInfo> { new LayerInfo("Base", 300f, 400f), new LayerInfo("base", 100f, 150f) };

            Assert.IsTrue(Has(Analyze(Snapshot(layers: layers)), StreamingRule.LayerNameDuplicate));
        }

        [Test]
        public void ZeroConcurrentLoadsIsAnError()
        {
            Assert.IsTrue(Has(Analyze(Snapshot(maxLoads: 0)), StreamingRule.MaxConcurrentInvalid));
        }

        [Test]
        public void AWorldWithoutCellsIsAWarning()
        {
            var report = Analyze(Snapshot(cells: new List<CellSceneInfo>(), files: new Dictionary<string, SceneFileInfo>()));

            Assert.IsTrue(Has(report, StreamingRule.NoCells));
            Assert.AreEqual(0, report.Count(StreamingSeverity.Error));
        }

        [Test]
        public void ACellWithAnUnknownLayerIsAnError()
        {
            var cells = new List<CellSceneInfo> { new CellSceneInfo(0, 0, 4, "Assets/A.unity") };

            Assert.IsTrue(Has(Analyze(Snapshot(cells: cells)), StreamingRule.CellLayerInvalid));
        }

        [Test]
        public void ACellListedTwiceIsAnError()
        {
            var cells = new List<CellSceneInfo>
            {
                new CellSceneInfo(0, 0, 0, "Assets/A.unity"),
                new CellSceneInfo(0, 0, 0, "Assets/B.unity")
            };

            Assert.IsTrue(Has(Analyze(Snapshot(cells: cells)), StreamingRule.DuplicateCell));
        }

        [Test]
        public void ACellWithoutAScenePathIsAnError()
        {
            var cells = new List<CellSceneInfo> { new CellSceneInfo(0, 0, 0, string.Empty) };

            Assert.IsTrue(Has(Analyze(Snapshot(cells: cells)), StreamingRule.CellSceneMissing));
        }

        [Test]
        public void ASceneFileThatDoesNotExistIsAnError()
        {
            var files = new Dictionary<string, SceneFileInfo>
            {
                { "Assets/A.unity", new SceneFileInfo(false, false, 0) },
                { "Assets/B.unity", new SceneFileInfo(true, true, Megabyte) }
            };

            var report = Analyze(Snapshot(files: files));

            Assert.IsTrue(Has(report, StreamingRule.CellSceneMissing));
            Assert.IsFalse(Has(report, StreamingRule.CellNotInBuild));
        }

        [Test]
        public void ASceneOutsideTheBuildIsAnError()
        {
            var files = new Dictionary<string, SceneFileInfo>
            {
                { "Assets/A.unity", new SceneFileInfo(true, false, Megabyte) },
                { "Assets/B.unity", new SceneFileInfo(true, true, Megabyte) }
            };

            Assert.IsTrue(Has(Analyze(Snapshot(files: files)), StreamingRule.CellNotInBuild));
        }

        [Test]
        public void TheSameSceneInTwoCellsIsAnError()
        {
            var cells = new List<CellSceneInfo>
            {
                new CellSceneInfo(0, 0, 0, "Assets/A.unity"),
                new CellSceneInfo(1, 0, 0, "Assets/A.unity")
            };

            Assert.IsTrue(Has(Analyze(Snapshot(cells: cells)), StreamingRule.SceneUsedTwice));
        }

        [Test]
        public void ABigSceneFileIsAWarning()
        {
            var files = new Dictionary<string, SceneFileInfo>
            {
                { "Assets/A.unity", new SceneFileInfo(true, true, 60L * Megabyte) },
                { "Assets/B.unity", new SceneFileInfo(true, true, Megabyte) }
            };

            var report = Analyze(Snapshot(files: files));

            Assert.IsTrue(Has(report, StreamingRule.CellEnormous));
            Assert.AreEqual(0, report.Count(StreamingSeverity.Error));
        }

        [Test]
        public void TheSizeCheckCanBeTurnedOff()
        {
            var files = new Dictionary<string, SceneFileInfo>
            {
                { "Assets/A.unity", new SceneFileInfo(true, true, 600L * Megabyte) },
                { "Assets/B.unity", new SceneFileInfo(true, true, Megabyte) }
            };

            var report = StreamingValidator.Analyze(Snapshot(files: files), new StreamingRules(0f, 1f));

            Assert.IsFalse(Has(report, StreamingRule.CellEnormous));
        }

        [Test]
        public void AnEmptyOpenCellIsAWarning()
        {
            var contents = new List<CellContent> { new CellContent(0, 0, 0, "Assets/A.unity", 0, null) };

            Assert.IsTrue(Has(Analyze(Snapshot(contents: contents)), StreamingRule.CellEmpty));
        }

        [Test]
        public void OnlyObjectsBeyondTheToleranceAreReportedAsCrossing()
        {
            var crossing = new List<CrossingItem> { new CrossingItem("Fence", 0.5f), new CrossingItem("Wall", 12f) };
            var contents = new List<CellContent> { new CellContent(0, 0, 0, "Assets/A.unity", 5, crossing) };

            var report = Analyze(Snapshot(contents: contents));

            var findings = report.Findings.Where(f => f.Rule == StreamingRule.ObjectCrossesCells).ToList();
            Assert.AreEqual(1, findings.Count);
            StringAssert.Contains("Wall", findings[0].Message);
        }

        [Test]
        public void ErrorsComeBeforeWarnings()
        {
            var layers = new List<LayerInfo> { new LayerInfo("Base", 40f, 60f) };
            var files = new Dictionary<string, SceneFileInfo>
            {
                { "Assets/A.unity", new SceneFileInfo(true, false, Megabyte) },
                { "Assets/B.unity", new SceneFileInfo(true, true, Megabyte) }
            };

            var report = Analyze(Snapshot(layers: layers, files: files));

            Assert.AreEqual(StreamingSeverity.Error, report.Findings[0].Severity);
            Assert.AreEqual(StreamingSeverity.Warning, report.Findings[report.Findings.Count - 1].Severity);
        }
    }
}
