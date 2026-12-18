using NUnit.Framework;
using Studio.Editor.Core;

namespace Studio.Editor.Tests
{
    public sealed class StudioCatalogTests
    {
        private const string Repository = "https://github.com/jscode-es/studio-tools.git";

        private static string Json(string modules, int schemaVersion = 1, string repository = Repository)
        {
            return "{ \"schemaVersion\": " + schemaVersion + ", \"repository\": \"" + repository + "\", \"modules\": [" + modules + "] }";
        }

        private static string Module(
            string packageName = "com.studio.assets",
            string version = "1.2.0",
            string category = "Assets",
            string extra = "")
        {
            return "{ \"packageName\": \"" + packageName + "\", \"displayName\": \"Assets\", \"description\": \"d\", " +
                   "\"category\": \"" + category + "\", \"version\": \"" + version + "\"" + extra + " }";
        }

        [Test]
        public void TryParse_EmptyCatalog_Succeeds()
        {
            Assert.IsTrue(StudioCatalog.TryParse(Json(string.Empty), out var catalog, out var error));
            Assert.IsNull(error);
            Assert.AreEqual(0, catalog.Entries.Count);
            Assert.AreEqual(Repository, catalog.Repository);
        }

        [Test]
        public void TryParse_ValidEntry_ReadsAllFields()
        {
            var json = Json(Module(extra: ", \"minCoreVersion\": \"0.1.0\""));

            Assert.IsTrue(StudioCatalog.TryParse(json, out var catalog, out _));

            var entry = catalog.Find("com.studio.assets");
            Assert.IsNotNull(entry);
            Assert.AreEqual(StudioCategory.Assets, entry.Category);
            Assert.AreEqual("1.2.0", entry.Version.ToString());
            Assert.AreEqual("Packages/com.studio.assets", entry.Path);
            Assert.AreEqual("0.1.0", entry.MinCoreVersion.Value.ToString());
        }

        [Test]
        public void GetInstallUrl_UsesSubfolderAndVersionTag()
        {
            StudioCatalog.TryParse(Json(Module()), out var catalog, out _);

            var url = catalog.GetInstallUrl(catalog.Find("com.studio.assets"));

            Assert.AreEqual(Repository + "?path=/Packages/com.studio.assets#com.studio.assets-v1.2.0", url);
        }

        [TestCase("")]
        [TestCase("not json")]
        [TestCase("   ")]
        public void TryParse_InvalidJson_Fails(string json)
        {
            Assert.IsFalse(StudioCatalog.TryParse(json, out var catalog, out var error));
            Assert.IsNull(catalog);
            Assert.IsNotEmpty(error);
        }

        [Test]
        public void TryParse_UnsupportedSchema_Fails()
        {
            Assert.IsFalse(StudioCatalog.TryParse(Json(string.Empty, schemaVersion: 2), out _, out var error));
            StringAssert.Contains("schema", error);
        }

        [TestCase("http://example.com/repo.git")]
        [TestCase("")]
        [TestCase("https://example.com/repo.git?path=/x")]
        [TestCase("https://example.com/repo.git#main")]
        public void TryParse_UnsafeRepository_Fails(string repository)
        {
            Assert.IsFalse(StudioCatalog.TryParse(Json(string.Empty, repository: repository), out _, out _));
        }

        [Test]
        public void TryParse_InvalidEntries_AreSkippedWithWarnings()
        {
            var modules = string.Join(",",
                Module("com.studio.ok"),
                Module("com.studio.badversion", version: "1.0"),
                Module("com.studio.badcategory", category: "Nope"),
                Module("Bad Name"),
                Module("com.studio.badpath", extra: ", \"path\": \"../escape\""),
                Module("com.studio.badmin", extra: ", \"minCoreVersion\": \"x\""));

            Assert.IsTrue(StudioCatalog.TryParse(Json(modules), out var catalog, out _));

            Assert.AreEqual(1, catalog.Entries.Count);
            Assert.AreEqual("com.studio.ok", catalog.Entries[0].PackageName);
            Assert.AreEqual(5, catalog.Warnings.Count);
        }

        [Test]
        public void TryParse_DuplicatePackage_KeepsFirstAndWarns()
        {
            var modules = Module() + "," + Module(version: "9.9.9");

            Assert.IsTrue(StudioCatalog.TryParse(Json(modules), out var catalog, out _));

            Assert.AreEqual(1, catalog.Entries.Count);
            Assert.AreEqual("1.2.0", catalog.Entries[0].Version.ToString());
            Assert.AreEqual(1, catalog.Warnings.Count);
        }

        [Test]
        public void GetTagName_CombinesPackageAndVersion()
        {
            StudioVersion.TryParse("0.3.1", out var version);

            Assert.AreEqual("com.studio.tools-v0.3.1", StudioCatalog.GetTagName("com.studio.tools", version));
        }

        [Test]
        public void GetInstallUrl_WithVersion_PinsThatVersionTag()
        {
            StudioCatalog.TryParse(Json(Module()), out var catalog, out _);
            StudioVersion.TryParse("1.1.0", out var older);

            var url = catalog.GetInstallUrl(catalog.Find("com.studio.assets"), older);

            Assert.AreEqual(Repository + "?path=/Packages/com.studio.assets#com.studio.assets-v1.1.0", url);
        }

        [Test]
        public void ParseTagList_ReadsLightweightAndAnnotatedTags()
        {
            var output = "b6bfcf1d\trefs/tags/com.studio.assets-v0.3.0\n" +
                         "6c062a59\trefs/tags/com.studio.assets-v0.3.0^{}\r\n" +
                         "ccb2562d\trefs/tags/com.studio.project-v0.2.0\n" +
                         "aaaaaaaa\trefs/heads/main\n" +
                         "not a line\n";

            var tags = StudioCatalog.ParseTagList(output);

            Assert.AreEqual(2, tags.Count);
            Assert.IsTrue(tags.Contains("com.studio.assets-v0.3.0"));
            Assert.IsTrue(tags.Contains("com.studio.project-v0.2.0"));
        }

        [TestCase("")]
        [TestCase(null)]
        public void ParseTagList_EmptyOutput_ReturnsNoTags(string output)
        {
            Assert.AreEqual(0, StudioCatalog.ParseTagList(output).Count);
        }

        [Test]
        public void TryGetPublishedVersion_NewestTagNotAboveCatalogVersion()
        {
            StudioVersion.TryParse("0.1.4", out var latest);
            var tags = new[]
            {
                "com.studio.scenes-v0.1.2",
                "com.studio.scenes-v0.1.3",
                "com.studio.scenes-v0.2.0",
                "com.studio.assets-v0.1.9",
                "com.studio.scenes-vnot-a-version",
            };

            Assert.IsTrue(StudioCatalog.TryGetPublishedVersion("com.studio.scenes", latest, tags, out var version));
            Assert.AreEqual("0.1.3", version.ToString());
        }

        [Test]
        public void TryGetPublishedVersion_CatalogVersionTagged_ReturnsIt()
        {
            StudioVersion.TryParse("0.1.4", out var latest);

            Assert.IsTrue(StudioCatalog.TryGetPublishedVersion(
                "com.studio.scenes", latest, new[] { "com.studio.scenes-v0.1.4" }, out var version));
            Assert.AreEqual("0.1.4", version.ToString());
        }

        [Test]
        public void TryGetPublishedVersion_NoTagForPackage_ReturnsFalse()
        {
            StudioVersion.TryParse("0.1.4", out var latest);

            Assert.IsFalse(StudioCatalog.TryGetPublishedVersion(
                "com.studio.scenes", latest, new[] { "com.studio.assets-v0.1.4" }, out _));
            Assert.IsFalse(StudioCatalog.TryGetPublishedVersion("com.studio.scenes", latest, null, out _));
        }
    }
}
