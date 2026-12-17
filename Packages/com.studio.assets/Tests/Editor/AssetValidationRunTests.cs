using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Studio.Editor.Modules.AssetValidator.Tests
{
    public sealed class AssetValidationRunTests
    {
        private sealed class FakeSource : IAssetSource
        {
            public readonly Dictionary<string, ValidatorAsset> Assets = new Dictionary<string, ValidatorAsset>();
            public readonly Dictionary<string, string> Texts = new Dictionary<string, string>();
            public readonly HashSet<string> Throwing = new HashSet<string>();

            public ValidatorAsset Read(string assetPath)
            {
                if (Throwing.Contains(assetPath))
                {
                    throw new InvalidOperationException("boom");
                }

                return Assets.TryGetValue(assetPath, out var asset) ? asset : null;
            }

            public string ReadText(string assetPath) => Texts.TryGetValue(assetPath, out var text) ? text : null;

            public bool GuidExists(string guid) => false;

            public bool IsUnityPackageAsset(string guid) => false;
        }

        private static ValidatorAsset Texture(string path, string name)
        {
            return new ValidatorAsset(path, name, ".png", AssetKind.Texture);
        }

        [Test]
        public void Step_WithAmpleBudget_ProcessesEverything()
        {
            var source = new FakeSource();
            var paths = new List<string> { "Assets/_Project/a.png", "Assets/_Project/T_b.png" };
            source.Assets[paths[0]] = Texture(paths[0], "a");
            source.Assets[paths[1]] = Texture(paths[1], "T_b");
            var run = new AssetValidationRun(paths, null, AssetValidatorRules.Default, source);

            run.Step(10000d);

            Assert.IsTrue(run.IsDone);
            Assert.AreEqual(1f, run.Progress);
            Assert.AreEqual(1, run.Issues.Count);
            Assert.AreEqual("Assets/_Project/a.png", run.Issues[0].AssetPath);
        }

        [Test]
        public void Step_WithZeroBudget_StillMakesProgress()
        {
            var paths = new List<string> { "Assets/_Project/a.png", "Assets/_Project/b.png", "Assets/_Project/c.png" };
            var run = new AssetValidationRun(paths, null, AssetValidatorRules.Default, new FakeSource());

            run.Step(0d);
            Assert.AreEqual(1, run.Processed);

            var guard = 0;
            while (!run.IsDone && guard++ < 10)
            {
                run.Step(0d);
            }

            Assert.IsTrue(run.IsDone);
        }

        [Test]
        public void Run_WithNoAssets_IsDoneImmediately()
        {
            var run = new AssetValidationRun(new List<string>(), null, AssetValidatorRules.Default, new FakeSource());

            Assert.IsTrue(run.IsDone);
            Assert.AreEqual(1f, run.Progress);
        }

        [Test]
        public void Run_IgnoredFolders_SkipNamingButStillScanReferences()
        {
            var source = new FakeSource();
            const string path = "Assets/ThirdParty/Lib/bad name.prefab";
            source.Assets[path] = new ValidatorAsset(path, "bad name", ".prefab", AssetKind.Prefab);
            source.Texts[path] = "m_Script: {fileID: 0}";
            var run = new AssetValidationRun(new List<string> { path }, null, AssetValidatorRules.Default, source);

            run.Step(10000d);

            Assert.AreEqual(1, run.Issues.Count);
            Assert.AreEqual(AssetRuleSet.RuleMissingScript, run.Issues[0].RuleId);
        }

        [Test]
        public void Run_RootEntries_AreCheckedUpFront()
        {
            var run = new AssetValidationRun(new List<string>(), new[] { "_Project", "Stuff" }, AssetValidatorRules.Default, new FakeSource());

            Assert.AreEqual(1, run.Issues.Count);
            Assert.AreEqual("Assets/Stuff", run.Issues[0].AssetPath);
        }

        [Test]
        public void Run_FailingAsset_BecomesAnInfoIssueAndTheRunContinues()
        {
            var source = new FakeSource();
            source.Throwing.Add("Assets/_Project/a.png");
            var paths = new List<string> { "Assets/_Project/a.png", "Assets/_Project/b.png" };
            var run = new AssetValidationRun(paths, null, AssetValidatorRules.Default, source);

            run.Step(10000d);

            Assert.IsTrue(run.IsDone);
            Assert.AreEqual(AssetRuleSet.RuleValidatorError, run.Issues.Single().RuleId);
            Assert.AreEqual(IssueSeverity.Info, run.Issues.Single().Severity);
        }

        [Test]
        public void GetSortedIssues_PutsErrorsFirstThenByPath()
        {
            var source = new FakeSource();
            const string prefab = "Assets/_Project/z.prefab";
            source.Assets[prefab] = new ValidatorAsset(prefab, "z", ".prefab", AssetKind.Prefab);
            source.Texts[prefab] = "m_Script: {fileID: 0}";
            const string texture = "Assets/_Project/a.png";
            source.Assets[texture] = Texture(texture, "a");
            var run = new AssetValidationRun(new List<string> { texture, prefab }, new[] { "Stuff" }, AssetValidatorRules.Default, source);

            run.Step(10000d);
            var sorted = run.GetSortedIssues();

            Assert.AreEqual(IssueSeverity.Error, sorted[0].Severity);
            Assert.AreEqual(IssueSeverity.Info, sorted[sorted.Count - 1].Severity);
            CollectionAssert.AreEqual(sorted.Select(i => i.Severity).OrderBy(s => s), sorted.Select(i => i.Severity));
        }
    }
}
