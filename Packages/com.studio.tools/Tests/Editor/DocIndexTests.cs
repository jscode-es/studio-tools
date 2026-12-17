using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Studio.Editor.Core;

namespace Studio.Editor.Tests
{
    public sealed class DocIndexTests
    {
        private sealed class MemoryFiles : IDocFileSystem
        {
            private readonly Dictionary<string, string> _files = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            public void Add(string path, string text) => _files[Path.GetFullPath(path)] = text;

            public bool FileExists(string path) => _files.ContainsKey(Path.GetFullPath(path));

            public string ReadAllText(string path) => _files[Path.GetFullPath(path)];

            public IReadOnlyList<string> ListFiles(string directory, string searchPattern)
            {
                var folder = Path.GetFullPath(directory);
                var extension = searchPattern.TrimStart('*');
                return _files.Keys
                    .Where(path => string.Equals(Path.GetDirectoryName(path), folder, StringComparison.OrdinalIgnoreCase)
                        && path.EndsWith(extension, StringComparison.OrdinalIgnoreCase))
                    .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
                    .ToList();
            }
        }

        private static string Root(string name) => Path.Combine(Path.GetTempPath(), "studio-doc-tests", name);

        private static DocPackageSource Source(string name, string display, StudioCategory? category)
            => new DocPackageSource(name, display, Root(name), category);

        [Test]
        public void Build_UsesTheReadmeAsTheMainPageAndTheFolderAsFurtherPages()
        {
            var files = new MemoryFiles();
            files.Add(Path.Combine(Root("com.studio.inventory"), "README.md"), "# Studio Inventory\nText");
            files.Add(Path.Combine(Root("com.studio.inventory"), "Documentation~", "advanced.md"), "# Advanced use\n");
            files.Add(Path.Combine(Root("com.studio.inventory"), "Documentation~", "notes.md"), "No heading here");

            var index = DocIndex.Build(new[] { Source("com.studio.inventory", "Studio Inventory", StudioCategory.Gameplay) }, files);

            var package = index.FindPackage("com.studio.inventory");
            Assert.AreEqual("Inventory", package.Label);
            Assert.AreEqual(3, package.Pages.Count);
            Assert.IsTrue(package.MainPage.IsMain);
            Assert.AreEqual("Studio Inventory", package.MainPage.Title);
            Assert.AreEqual("Advanced use", package.Pages[1].Title);
            Assert.AreEqual("notes", package.Pages[2].Title);
            Assert.AreEqual("com.studio.inventory/README.md", package.MainPage.Id);
        }

        [Test]
        public void Build_AFolderPageIsTheMainPageWhenThereIsNoReadme()
        {
            var files = new MemoryFiles();
            files.Add(Path.Combine(Root("com.studio.x"), "Documentation~", "guide.md"), "# Guide");

            var index = DocIndex.Build(new[] { Source("com.studio.x", "Studio X", null) }, files);

            Assert.IsTrue(index.FindPackage("com.studio.x").MainPage.IsMain);
        }

        [Test]
        public void Build_OrdersPackagesByCategoryThenName()
        {
            var files = new MemoryFiles();
            var sources = new[]
            {
                Source("com.studio.none", "Studio Zeta", null),
                Source("com.studio.sound", "Studio Sound", StudioCategory.Audio),
                Source("com.studio.save", "Studio Save System", StudioCategory.Gameplay),
                Source("com.studio.inventory", "Studio Inventory", StudioCategory.Gameplay),
                Source("com.studio.project", "Studio Project", StudioCategory.Project)
            };

            var index = DocIndex.Build(sources, files);

            CollectionAssert.AreEqual(
                new[] { "Project", "Inventory", "Save System", "Sound", "Zeta" },
                index.Packages.Select(package => package.Label).ToArray());
        }

        [Test]
        public void LabelFor_DropsTheStudioPrefixAndNamesTheCore()
        {
            Assert.AreEqual("Studio core", DocIndex.LabelFor(Source(StudioPaths.PackageName, "Studio", null)));
            Assert.AreEqual("UI Kit", DocIndex.LabelFor(Source("com.studio.uikit", "Studio UI Kit", null)));
            Assert.AreEqual("Other tool", DocIndex.LabelFor(Source("com.studio.other", "Other tool", null)));
            Assert.AreEqual("com.studio.bare", DocIndex.LabelFor(Source("com.studio.bare", "", null)));
        }

        [Test]
        public void Search_NeedsEveryWordAndPutsTitleMatchesFirst()
        {
            var files = new MemoryFiles();
            files.Add(Path.Combine(Root("com.studio.a"), "README.md"), "# Alpha\nThe weight of each item.");
            files.Add(Path.Combine(Root("com.studio.b"), "README.md"), "# Weight tool\nSomething else about items.");
            files.Add(Path.Combine(Root("com.studio.c"), "README.md"), "# Gamma\nNothing.");
            var index = DocIndex.Build(new[]
            {
                Source("com.studio.a", "Studio Alpha", null),
                Source("com.studio.b", "Studio Beta", null),
                Source("com.studio.c", "Studio Gamma", null)
            }, files);

            var results = index.Search("weight");
            CollectionAssert.AreEqual(new[] { "Weight tool", "Alpha" }, results.Select(page => page.Title).ToArray());

            CollectionAssert.AreEqual(new[] { "Alpha" }, index.Search("weight each").Select(page => page.Title).ToArray());
            Assert.AreEqual(0, index.Search("   ").Count);
            Assert.AreEqual(0, index.Search("missing").Count);
        }

        [Test]
        public void Resolve_FindsARelativePageAndIgnoresOtherTargets()
        {
            var files = new MemoryFiles();
            files.Add(Path.Combine(Root("com.studio.a"), "README.md"), "# Alpha");
            files.Add(Path.Combine(Root("com.studio.a"), "Documentation~", "more.md"), "# More");
            var index = DocIndex.Build(new[] { Source("com.studio.a", "Studio Alpha", null) }, files);
            var main = index.FindPackage("com.studio.a").MainPage;

            Assert.AreEqual("More", index.Resolve(main, "Documentation~/more.md").Title);
            Assert.AreEqual("More", index.Resolve(main, "Documentation~/more.md#top").Title);
            Assert.AreEqual("Alpha", index.Resolve(index.FindPage("com.studio.a/more.md"), "../README.md").Title);
            Assert.IsNull(index.Resolve(main, "https://example.com/more.md"));
            Assert.IsNull(index.Resolve(main, "Documentation~/missing.md"));
            Assert.IsNull(index.Resolve(main, string.Empty));
        }

        [Test]
        public void Build_PutsTheChangelogLast()
        {
            var files = new MemoryFiles();
            files.Add(Path.Combine(Root("com.studio.a"), "README.md"), "# Alpha");
            files.Add(Path.Combine(Root("com.studio.a"), "CHANGELOG.md"), "# Changelog");
            files.Add(Path.Combine(Root("com.studio.a"), "Documentation~", "guide.md"), "# Guide");

            var index = DocIndex.Build(new[] { Source("com.studio.a", "Studio Alpha", null) }, files);

            CollectionAssert.AreEqual(
                new[] { "Alpha", "Guide", "Changelog" },
                index.FindPackage("com.studio.a").Pages.Select(page => page.Title).ToArray());
        }

        [Test]
        public void Build_ReadsTheScreenshotList()
        {
            var files = new MemoryFiles();
            files.Add(Path.Combine(Root("com.studio.a"), "README.md"), "# Alpha");
            files.Add(
                Path.Combine(Root("com.studio.a"), "Documentation~", DocScreenshots.FileName),
                "{\"shots\":[{\"image\":\"Documentation~/images/a.png\",\"menu\":\"Studio/Gameplay/A\",\"width\":800,\"height\":600}]}");

            var index = DocIndex.Build(new[] { Source("com.studio.a", "Studio Alpha", null) }, files);

            var shots = index.FindPackage("com.studio.a").Screenshots;
            Assert.AreEqual(1, shots.Count);
            Assert.AreEqual("Studio/Gameplay/A", shots[0].menu);
        }
    }

    public sealed class DocScreenshotsTests
    {
        [Test]
        public void Parse_SkipsIncompleteEntriesAndKeepsDefaults()
        {
            var shots = DocScreenshots.Parse(
                "{\"shots\":[{\"image\":\"a.png\",\"menu\":\"Studio/A\"},{\"image\":\"b.png\"},{\"menu\":\"Studio/C\"}]}");

            Assert.AreEqual(1, shots.Count);
            Assert.AreEqual(900, shots[0].width);
            Assert.AreEqual(680, shots[0].height);
        }

        [Test]
        public void Parse_ClampsTheSize()
        {
            var shots = DocScreenshots.Parse("{\"shots\":[{\"image\":\"a.png\",\"menu\":\"Studio/A\",\"width\":50,\"height\":99999}]}");

            Assert.AreEqual(320, shots[0].width);
            Assert.AreEqual(1600, shots[0].height);
        }

        [TestCase("")]
        [TestCase("   ")]
        [TestCase("not json")]
        [TestCase("{}")]
        public void Parse_ANoisyFileGivesNoEntries(string json)
        {
            Assert.AreEqual(0, DocScreenshots.Parse(json).Count);
        }
    }
}
