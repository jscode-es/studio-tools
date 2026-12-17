using System.Collections.Generic;
using NUnit.Framework;

namespace Studio.Editor.Modules.BuildManager.Tests
{
    public sealed class BuildSizeTests
    {
        private static BuildSizeAsset Asset(string path, string type, long bytes)
        {
            return new BuildSizeAsset { path = path, type = type, bytes = bytes };
        }

        private static BuildSizeReport Report(long total, params BuildSizeAsset[] assets)
        {
            return BuildSizeAnalyzer.Create(assets, null, total);
        }

        [Test]
        public void Create_MergesSamePathAndType_AndSortsLargestFirst()
        {
            var report = Report(
                1000,
                Asset("Assets/a.png", "UnityEngine.Texture2D", 100),
                Asset("Assets/b.fbx", "UnityEngine.Mesh", 300),
                Asset("Assets/a.png", "UnityEngine.Texture2D", 50));

            Assert.AreEqual(2, report.assets.Count);
            Assert.AreEqual("Assets/b.fbx", report.assets[0].path);
            Assert.AreEqual(150, report.assets[1].bytes);
            Assert.AreEqual("Texture2D", report.assets[1].type);
            Assert.AreEqual(450, report.assetBytes);
            Assert.AreEqual(550, report.OtherBytes);
        }

        [Test]
        public void Create_KeepsTheSameAssetOfDifferentTypesApart()
        {
            var report = Report(
                100,
                Asset("Assets/hero.fbx", "Mesh", 40),
                Asset("Assets/hero.fbx", "AnimationClip", 20));

            Assert.AreEqual(2, report.assets.Count);
        }

        [Test]
        public void Create_NormalizesSeparators_AndNamesGeneratedAssets()
        {
            var report = Report(100, Asset("Assets\\Art\\a.png", "Texture2D", 10), Asset(string.Empty, "Shader", 5));

            Assert.AreEqual("Assets/Art/a.png", report.assets[0].path);
            Assert.AreEqual(BuildSizeAnalyzer.GeneratedPath, report.assets[1].path);
        }

        [Test]
        public void Create_CapsTheList_ButKeepsExactTotals()
        {
            var raw = new List<BuildSizeAsset>();
            for (var i = 0; i < 10; i++)
            {
                raw.Add(Asset("Assets/f" + i + ".png", "Texture2D", 10 + i));
            }

            var report = BuildSizeAnalyzer.Create(raw, null, 500, 4);

            Assert.AreEqual(4, report.assets.Count);
            Assert.AreEqual(6, report.omittedCount);
            Assert.IsTrue(report.IsTruncated);
            Assert.AreEqual(10 * 10 + 45, report.assetBytes);
            Assert.AreEqual(report.assetBytes, SumListed(report) + report.omittedBytes);
        }

        [Test]
        public void Create_TotalIsNeverSmallerThanTheAssets()
        {
            var report = Report(5, Asset("Assets/a.png", "Texture2D", 100));

            Assert.AreEqual(100, report.totalBytes);
            Assert.AreEqual(0, report.OtherBytes);
        }

        [Test]
        public void Create_IgnoresNullAndNegativeEntries()
        {
            var report = BuildSizeAnalyzer.Create(new[] { null, Asset("Assets/a.png", "Texture2D", -50) }, null, 10);

            Assert.AreEqual(1, report.assets.Count);
            Assert.AreEqual(0, report.assets[0].bytes);
        }

        [TestCase("Assets/a.png", "UnityEngine.Texture2D", BuildSizeCategories.Textures)]
        [TestCase("Assets/hero.fbx", "UnityEngine.Mesh", BuildSizeCategories.Meshes)]
        [TestCase("Assets/hero.fbx", "UnityEngine.AnimationClip", BuildSizeCategories.Animation)]
        [TestCase("Assets/music.ogg", "", BuildSizeCategories.Audio)]
        [TestCase("Assets/Lit.shadergraph", "", BuildSizeCategories.Shaders)]
        [TestCase("Assets/level.unity", "", BuildSizeCategories.ScenesAndPrefabs)]
        [TestCase("Assets/data.bytes", "", BuildSizeCategories.Data)]
        [TestCase("Assets/unknown.xyz", "", BuildSizeCategories.Other)]
        [TestCase("", "", BuildSizeCategories.Other)]
        public void Category_UsesTheTypeFirstAndTheExtensionAfter(string path, string type, string expected)
        {
            Assert.AreEqual(expected, BuildSizeCategories.Of(path, type));
        }

        [Test]
        public void ByCategory_SumsAndSorts()
        {
            var report = Report(
                1000,
                Asset("Assets/a.png", "Texture2D", 100),
                Asset("Assets/b.png", "Texture2D", 200),
                Asset("Assets/c.wav", "AudioClip", 250));

            var groups = BuildSizeAnalyzer.ByCategory(report);

            Assert.AreEqual(2, groups.Count);
            Assert.AreEqual(BuildSizeCategories.Textures, groups[0].Name);
            Assert.AreEqual(300, groups[0].Bytes);
            Assert.AreEqual(2, groups[0].Count);
            Assert.AreEqual(BuildSizeCategories.Audio, groups[1].Name);
        }

        [Test]
        public void ByCategory_ShowsTheAssetsLeftOutOfTheList()
        {
            var raw = new List<BuildSizeAsset>
            {
                Asset("Assets/a.png", "Texture2D", 100),
                Asset("Assets/b.png", "Texture2D", 1),
            };
            var report = BuildSizeAnalyzer.Create(raw, null, 200, 1);

            var groups = BuildSizeAnalyzer.ByCategory(report);

            Assert.AreEqual(2, groups.Count);
            Assert.AreEqual(1, groups[1].Bytes);
        }

        [TestCase("Assets/Art/Hero/body.png", 2, "Assets/Art")]
        [TestCase("Assets/Art/Hero/body.png", 3, "Assets/Art/Hero")]
        [TestCase("Assets/Art/Hero/body.png", 9, "Assets/Art/Hero")]
        [TestCase("Assets/body.png", 3, "Assets")]
        [TestCase("body.png", 2, "(root)")]
        [TestCase("(generated)", 2, "(generated)")]
        public void FolderOf_TakesTheFirstFolders(string path, int depth, string expected)
        {
            Assert.AreEqual(expected, BuildSizeAnalyzer.FolderOf(path, depth));
        }

        [Test]
        public void Filter_RequiresEveryWord_AndSearchesTypeAndCategory()
        {
            var report = Report(
                1000,
                Asset("Assets/Art/hero.png", "Texture2D", 100),
                Asset("Assets/Art/villain.png", "Texture2D", 90),
                Asset("Assets/Audio/hero.wav", "AudioClip", 80));

            Assert.AreEqual(2, BuildSizeAnalyzer.Filter(report, "hero").Count);
            Assert.AreEqual(1, BuildSizeAnalyzer.Filter(report, "hero art").Count);
            Assert.AreEqual(1, BuildSizeAnalyzer.Filter(report, "audioclip").Count);
            Assert.AreEqual(2, BuildSizeAnalyzer.Filter(report, "textures").Count);
            Assert.AreEqual(3, BuildSizeAnalyzer.Filter(report, "  ").Count);
            Assert.AreEqual(0, BuildSizeAnalyzer.Filter(report, "nothing").Count);
        }

        [Test]
        public void Compare_ReportsAddedRemovedGrewAndShrank()
        {
            var before = Report(
                1000,
                Asset("Assets/same.png", "Texture2D", 100),
                Asset("Assets/grow.png", "Texture2D", 100),
                Asset("Assets/shrink.png", "Texture2D", 100),
                Asset("Assets/gone.wav", "AudioClip", 50));
            var after = Report(
                1180,
                Asset("Assets/same.png", "Texture2D", 100),
                Asset("Assets/grow.png", "Texture2D", 160),
                Asset("Assets/shrink.png", "Texture2D", 90),
                Asset("Assets/new.fbx", "Mesh", 120));

            var comparison = BuildSizeComparer.Compare(before, after);

            Assert.AreEqual(4, comparison.Assets.Count);
            Assert.AreEqual("Assets/new.fbx", comparison.Assets[0].Path);
            Assert.AreEqual(BuildSizeChange.Added, comparison.Assets[0].Change);
            Assert.AreEqual(BuildSizeChange.Grew, Find(comparison, "Assets/grow.png").Change);
            Assert.AreEqual(BuildSizeChange.Shrank, Find(comparison, "Assets/shrink.png").Change);
            Assert.AreEqual(BuildSizeChange.Removed, Find(comparison, "Assets/gone.wav").Change);
            Assert.AreEqual(-50, Find(comparison, "Assets/gone.wav").Delta);
            Assert.IsNull(Find(comparison, "Assets/same.png"));
            Assert.AreEqual(180, comparison.TotalDelta);
            Assert.AreEqual(18d, comparison.TotalDeltaPercent, 0.0001d);
            Assert.IsFalse(comparison.IsApproximate);
        }

        [Test]
        public void Compare_SortsByTheSizeOfTheChange_NotItsSign()
        {
            var before = Report(1000, Asset("Assets/a.png", "Texture2D", 500), Asset("Assets/b.png", "Texture2D", 10));
            var after = Report(1000, Asset("Assets/a.png", "Texture2D", 100), Asset("Assets/b.png", "Texture2D", 60));

            var comparison = BuildSizeComparer.Compare(before, after);

            Assert.AreEqual("Assets/a.png", comparison.Assets[0].Path);
            Assert.AreEqual("Assets/b.png", comparison.Assets[1].Path);
        }

        [Test]
        public void Compare_SumsCategories()
        {
            var before = Report(1000, Asset("Assets/a.png", "Texture2D", 100), Asset("Assets/c.wav", "AudioClip", 50));
            var after = Report(1000, Asset("Assets/a.png", "Texture2D", 300), Asset("Assets/c.wav", "AudioClip", 50));

            var comparison = BuildSizeComparer.Compare(before, after);

            Assert.AreEqual(1, comparison.Categories.Count);
            Assert.AreEqual(BuildSizeCategories.Textures, comparison.Categories[0].Category);
            Assert.AreEqual(200, comparison.Categories[0].Delta);
        }

        [Test]
        public void Compare_IsApproximateWhenAListWasCut()
        {
            var raw = new List<BuildSizeAsset>
            {
                Asset("Assets/a.png", "Texture2D", 100),
                Asset("Assets/b.png", "Texture2D", 1),
            };
            var cut = BuildSizeAnalyzer.Create(raw, null, 200, 1);
            var full = Report(200, Asset("Assets/a.png", "Texture2D", 100));

            Assert.IsTrue(BuildSizeComparer.Compare(full, cut).IsApproximate);
        }

        [Test]
        public void Compare_RejectsNullReports()
        {
            Assert.Throws<System.ArgumentNullException>(() => BuildSizeComparer.Compare(null, new BuildSizeReport()));
            Assert.Throws<System.ArgumentNullException>(() => BuildSizeComparer.Compare(new BuildSizeReport(), null));
        }

        [Test]
        public void Compare_PercentIsZeroWhenTheOldBuildHadNoSize()
        {
            var comparison = BuildSizeComparer.Compare(new BuildSizeReport(), Report(100, Asset("Assets/a.png", "Texture2D", 100)));

            Assert.AreEqual(0d, comparison.TotalDeltaPercent);
        }

        [TestCase(0L, "0 B")]
        [TestCase(1536L, "+1.5 KB")]
        [TestCase(-1048576L, "-1 MB")]
        public void Delta_ShowsTheSign(long bytes, string expected)
        {
            Assert.AreEqual(expected, BuildSizeText.Delta(bytes));
        }

        [TestCase(4.123d, "+4.1%")]
        [TestCase(-2.5d, "-2.5%")]
        [TestCase(0d, "0.0%")]
        public void Percent_UsesOneDecimalAndTheInvariantCulture(double value, string expected)
        {
            Assert.AreEqual(expected, BuildSizeText.Percent(value));
        }

        [Test]
        public void Share_HandlesAnEmptyBuild()
        {
            Assert.AreEqual("0%", BuildSizeText.Share(10, 0));
            Assert.AreEqual("25.0%", BuildSizeText.Share(25, 100));
        }

        [Test]
        public void Label_NamesTheBuild()
        {
            var report = new BuildSizeReport { profileName = "Windows", version = "1.2.0", buildNumber = 14 };

            Assert.AreEqual("Windows v1.2.0 (14)", BuildSizeText.Label(report));
        }

        [Test]
        public void AssetsCsv_QuotesFieldsWithCommasAndQuotes()
        {
            var report = Report(1000, Asset("Assets/a, \"b\".png", "Texture2D", 100));

            var lines = BuildSizeText.AssetsCsv(report).Split('\n');

            Assert.AreEqual("path,type,category,bytes,share", lines[0].TrimEnd('\r'));
            Assert.AreEqual("\"Assets/a, \"\"b\"\".png\",Texture2D,Textures,100,10.0%", lines[1].TrimEnd('\r'));
        }

        [Test]
        public void ChangesCsv_ListsEveryChange()
        {
            var before = Report(100, Asset("Assets/a.png", "Texture2D", 10));
            var after = Report(100, Asset("Assets/a.png", "Texture2D", 30));

            var csv = BuildSizeText.ChangesCsv(BuildSizeComparer.Compare(before, after));

            StringAssert.Contains("Assets/a.png,Texture2D,Grew,10,30,20", csv);
        }

        [Test]
        public void Json_RoundTrips()
        {
            var report = Report(1000, Asset("Assets/a.png", "Texture2D", 100));
            report.profileName = "Windows";
            report.buildNumber = 3;

            var copy = BuildSizeReport.FromJson(report.ToJson());

            Assert.AreEqual("Windows", copy.profileName);
            Assert.AreEqual(3, copy.buildNumber);
            Assert.AreEqual(1, copy.assets.Count);
            Assert.AreEqual(100, copy.assets[0].bytes);
        }

        [TestCase("")]
        [TestCase("   ")]
        [TestCase("not json")]
        public void FromJson_ReturnsNullForUnusableText(string json)
        {
            Assert.IsNull(BuildSizeReport.FromJson(json));
        }

        private static long SumListed(BuildSizeReport report)
        {
            long sum = 0;
            foreach (var asset in report.assets)
            {
                sum += asset.bytes;
            }

            return sum;
        }

        private static BuildSizeDelta Find(BuildSizeComparison comparison, string path)
        {
            foreach (var asset in comparison.Assets)
            {
                if (asset.Path == path)
                {
                    return asset;
                }
            }

            return null;
        }
    }
}
