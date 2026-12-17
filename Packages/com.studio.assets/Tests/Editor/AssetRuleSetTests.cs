using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Studio.Editor.Modules.AssetValidator.Tests
{
    public sealed class AssetRuleSetTests
    {
        private static readonly AssetValidatorRules Rules = AssetValidatorRules.Default;

        private static ValidatorAsset Asset(string name, AssetKind kind, string extension = ".png")
        {
            return new ValidatorAsset("Assets/_Project/" + name + extension, name, extension, kind);
        }

        private static List<AssetIssue> Evaluate(ValidatorAsset asset, AssetValidatorRules rules = null)
        {
            var issues = new List<AssetIssue>();
            AssetRuleSet.Evaluate(asset, rules ?? Rules, issues);
            return issues;
        }

        // ---- Names ----

        [TestCase("brick wall", "brick_wall")]
        [TestCase("brick - wall", "brick_wall")]
        [TestCase("brick__wall", "brick_wall")]
        [TestCase("café", "caf")]
        [TestCase("___", "Asset")]
        [TestCase("Brick_01", "Brick_01")]
        public void SanitizeName_ReplacesUnsafeCharacters(string input, string expected)
        {
            Assert.AreEqual(expected, AssetRuleSet.SanitizeName(input));
        }

        [TestCase("brick", AssetKind.Texture, "T_brick")]
        [TestCase("T_brick", AssetKind.Texture, "T_brick")]
        [TestCase("t_brick", AssetKind.Texture, "T_brick")]
        [TestCase("brick wall", AssetKind.Material, "M_brick_wall")]
        [TestCase("rock", AssetKind.Model, "SM_rock")]
        [TestCase("rock", AssetKind.Audio, "rock")]
        public void SuggestName_AppliesPrefixAndSanitizing(string name, AssetKind kind, string expected)
        {
            Assert.AreEqual(expected, AssetRuleSet.SuggestName(name, kind, Rules));
        }

        [Test]
        public void Naming_CorrectName_HasNoIssues()
        {
            Assert.IsEmpty(Evaluate(Asset("T_Brick", AssetKind.Texture)));
        }

        [Test]
        public void Naming_MissingPrefix_IsWarningWithRenameFix()
        {
            var issues = Evaluate(Asset("Brick", AssetKind.Texture));

            var issue = issues.Single(i => i.RuleId == AssetRuleSet.RuleNamingPrefix);
            Assert.AreEqual(IssueSeverity.Warning, issue.Severity);
            Assert.AreEqual(AssetFixKind.Rename, issue.Fix.Kind);
            Assert.AreEqual("T_Brick", issue.Fix.NewName);
        }

        [Test]
        public void Naming_UnsafeNameAndMissingPrefix_ShareTheSameFix()
        {
            var issues = Evaluate(Asset("brick wall", AssetKind.Texture));

            Assert.AreEqual(2, issues.Count);
            Assert.IsTrue(issues.All(i => i.Fix.NewName == "T_brick_wall"));
        }

        [Test]
        public void Naming_KindsWithoutPrefixRule_OnlyCheckCharacters()
        {
            Assert.IsEmpty(Evaluate(Asset("Footstep", AssetKind.Audio, ".wav")));
            Assert.AreEqual(1, Evaluate(Asset("foot step", AssetKind.Audio, ".wav")).Count);
        }

        [Test]
        public void Naming_OtherKind_IsNeverChecked()
        {
            Assert.IsEmpty(Evaluate(Asset("my script!", AssetKind.Other, ".cs")));
        }

        // ---- Textures ----

        [TestCase(1024, 4096, 0)]
        [TestCase(4096, 4096, 0)]
        [TestCase(8192, 4096, 1)]
        [TestCase(8192, 0, 0)]
        public void Texture_MaxSize_IsFlaggedAboveTheLimit(int maxSize, int limit, int expectedIssues)
        {
            var rules = new AssetValidatorRules(null, false, limit, false, false, null, null);
            var asset = Asset("T_Big", AssetKind.Texture);
            asset.Texture = new TextureData(maxSize, false, false, false);

            var issues = Evaluate(asset, rules);

            Assert.AreEqual(expectedIssues, issues.Count);
            if (expectedIssues > 0)
            {
                Assert.AreEqual(AssetFixKind.SetTextureMaxSize, issues[0].Fix.Kind);
                Assert.AreEqual(4096, issues[0].Fix.Value);
            }
        }

        [TestCase(4096, 4096)]
        [TestCase(3000, 2048)]
        [TestCase(33, 32)]
        [TestCase(1, 32)]
        [TestCase(99999, 16384)]
        public void ClampTextureSize_ReturnsLargestValidSizeWithinTheLimit(int limit, int expected)
        {
            Assert.AreEqual(expected, AssetRuleSet.ClampTextureSize(limit));
        }

        [Test]
        public void Texture_Uncompressed_IsFlaggedUnlessExempt()
        {
            var plain = Asset("T_A", AssetKind.Texture);
            plain.Texture = new TextureData(1024, true, false, false);
            var sprite = Asset("T_B", AssetKind.Texture);
            sprite.Texture = new TextureData(1024, true, true, false);

            var plainIssues = Evaluate(plain);

            Assert.AreEqual(AssetRuleSet.RuleTextureUncompressed, plainIssues.Single().RuleId);
            Assert.AreEqual(AssetFixKind.SetTextureCompressed, plainIssues.Single().Fix.Kind);
            Assert.IsEmpty(Evaluate(sprite));
        }

        [Test]
        public void Texture_ReadWrite_IsFlaggedWithoutFix()
        {
            var asset = Asset("T_A", AssetKind.Texture);
            asset.Texture = new TextureData(1024, false, false, true);

            var issue = Evaluate(asset).Single();

            Assert.AreEqual(AssetRuleSet.RuleTextureReadWrite, issue.RuleId);
            Assert.IsFalse(issue.IsFixable);
        }

        [Test]
        public void Model_ReadWrite_IsFlaggedOnlyWhenEnabled()
        {
            var readable = Asset("SM_A", AssetKind.Model, ".fbx");
            readable.Model = new ModelData(true);
            var closed = Asset("SM_B", AssetKind.Model, ".fbx");
            closed.Model = new ModelData(false);

            Assert.AreEqual(AssetRuleSet.RuleModelReadWrite, Evaluate(readable).Single().RuleId);
            Assert.IsEmpty(Evaluate(closed));
        }

        [Test]
        public void ImportChecks_CanBeSwitchedOff()
        {
            var rules = new AssetValidatorRules(null, false, 0, false, false, null, null);
            var asset = Asset("anything goes", AssetKind.Texture);
            asset.Texture = new TextureData(16384, true, false, true);

            Assert.IsEmpty(Evaluate(asset, rules));
        }

        // ---- Root folders ----

        [Test]
        public void RootEntries_OnlyUnknownOnesAreReported()
        {
            var issues = new List<AssetIssue>();

            AssetRuleSet.EvaluateRootEntries(new[] { "_Project", "_project", "ThirdParty", "Scenes", "Readme.asset" }, Rules, issues);

            CollectionAssert.AreEqual(new[] { "Assets/Scenes", "Assets/Readme.asset" }, issues.Select(i => i.AssetPath));
            Assert.IsTrue(issues.All(i => i.Severity == IssueSeverity.Info));
        }

        // ---- References ----

        [Test]
        public void ReferenceIssues_MissingAssetsAndScripts_AreErrors()
        {
            var issues = new List<AssetIssue>();
            var scan = new ReferenceScanResult(new[] { "a", "b", "c", "d" }, 2);

            AssetRuleSet.AddReferenceIssues("Assets/X.prefab", scan, issues);

            Assert.AreEqual(2, issues.Count);
            Assert.IsTrue(issues.All(i => i.Severity == IssueSeverity.Error));
            StringAssert.Contains("and 1 more", issues[0].Message);
        }

        [Test]
        public void ReferenceIssues_CleanScan_AddsNothing()
        {
            var issues = new List<AssetIssue>();

            AssetRuleSet.AddReferenceIssues("Assets/X.prefab", new ReferenceScanResult(new string[0], 0), issues);

            Assert.IsEmpty(issues);
        }

        // ---- Rules object ----

        [TestCase("Assets/ThirdParty/Lib/T.png", true)]
        [TestCase("Assets/ThirdParty", true)]
        [TestCase("Assets/ThirdPartyOther/T.png", false)]
        [TestCase("Assets/_Project/T.png", false)]
        public void IsIgnored_MatchesWholeFolders(string path, bool expected)
        {
            Assert.AreEqual(expected, Rules.IsIgnored(path));
        }

        [Test]
        public void Rules_AcceptFoldersWithOrWithoutAssetsPrefix()
        {
            var rules = new AssetValidatorRules(null, false, 0, false, false, new[] { "Assets/Art", "Sound" }, new[] { "Art/Old" });

            Assert.IsTrue(rules.IsAllowedRoot("Art"));
            Assert.IsTrue(rules.IsAllowedRoot("Sound"));
            Assert.IsTrue(rules.IsIgnored("Assets/Art/Old/x.png"));
        }
    }
}
