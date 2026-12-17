using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace Studio.Editor.Modules.ProjectExplorer.Tests
{
    public sealed class ProjectExplorerTests
    {
        private static AssetGraph Graph(params (string path, string[] uses)[] entries)
        {
            var graph = new AssetGraph();
            foreach (var entry in entries)
            {
                graph.Add(entry.path, entry.uses);
            }

            return graph;
        }

        [Test]
        public void Graph_RecordsBothDirections_AndIgnoresSelfReferences()
        {
            var graph = Graph(
                ("Assets/Level.unity", new[] { "Assets/Level.unity", "Assets/Hero.prefab", "Assets/Hero.prefab" }),
                ("Assets/Hero.prefab", new[] { "Assets/Hero.mat" }),
                ("Assets/Hero.mat", new string[0]));

            CollectionAssert.AreEquivalent(new[] { "Assets/Hero.prefab" }, graph.Uses("Assets/Level.unity"));
            CollectionAssert.AreEquivalent(new[] { "Assets/Level.unity" }, graph.UsedBy("Assets/Hero.prefab"));
            CollectionAssert.AreEquivalent(new[] { "Assets/Hero.prefab" }, graph.UsedBy("Assets/Hero.mat"));
            Assert.AreEqual(3, graph.AssetCount);
            Assert.IsTrue(graph.Contains("Assets/Hero.mat"));
            Assert.IsFalse(graph.Contains("Assets/Other.png"));
        }

        [Test]
        public void Graph_AnswersEmptyForUnknownAssets()
        {
            var graph = new AssetGraph();

            Assert.IsEmpty(graph.Uses("Assets/x.png"));
            Assert.IsEmpty(graph.UsedBy("Assets/x.png"));
            Assert.IsEmpty(graph.Uses(null));
            Assert.IsFalse(graph.Contains(null));
        }

        [Test]
        public void Graph_RejectsAnEmptyPath()
        {
            Assert.Throws<ArgumentException>(() => new AssetGraph().Add(string.Empty, null));
        }

        [Test]
        public void Graph_AddCanBeCalledAgainForTheSameAsset()
        {
            var graph = new AssetGraph();
            graph.Add("Assets/a.prefab", new[] { "Assets/b.mat" });
            graph.Add("Assets/a.prefab", new[] { "Assets/c.mat" });

            Assert.AreEqual(2, graph.Uses("Assets/a.prefab").Count);
        }

        [Test]
        public void Reachable_FollowsReferencesAndSurvivesCycles()
        {
            var graph = Graph(
                ("Assets/Level.unity", new[] { "Assets/A.prefab" }),
                ("Assets/A.prefab", new[] { "Assets/B.mat" }),
                ("Assets/B.mat", new[] { "Assets/A.prefab", "Assets/T.png" }),
                ("Assets/T.png", new string[0]),
                ("Assets/Orphan.png", new string[0]));

            var reached = graph.Reachable(new[] { "Assets/Level.unity" });

            CollectionAssert.AreEquivalent(
                new[] { "Assets/Level.unity", "Assets/A.prefab", "Assets/B.mat", "Assets/T.png" },
                reached);
        }

        [Test]
        public void Reachable_IgnoresEmptyRoots()
        {
            var graph = new AssetGraph();

            Assert.IsEmpty(graph.Reachable(new[] { string.Empty, null }));
            Assert.IsEmpty(graph.Reachable(null));
        }

        [TestCase("Assets/Scripts/Player.cs", true)]
        [TestCase("Assets/Scripts/Player.CS", true)]
        [TestCase("Assets/Plugins/Native/lib.dll", true)]
        [TestCase("Assets/Tools/Editor/Gizmo.png", true)]
        [TestCase("Assets/_Project/Settings/URP.asset", true)]
        [TestCase("Assets/Art/Hero.png", false)]
        [TestCase("Assets/Editors/Hero.png", false)]
        [TestCase("Assets/Art/Settings", false)]
        [TestCase("", true)]
        public void Filters_IgnoreByExtensionAndFolder(string path, bool ignored)
        {
            Assert.AreEqual(ignored, ExplorerFilters.Defaults().IsIgnored(path));
        }

        [Test]
        public void Filters_AcceptExtensionsWithOrWithoutTheDot_AndSkipBlanks()
        {
            var filters = new ExplorerFilters(new[] { "psd", ".tmp", " ", null }, new[] { " Old/ ", string.Empty }, null);

            Assert.IsTrue(filters.IsIgnored("Assets/a.psd"));
            Assert.IsTrue(filters.IsIgnored("Assets/a.tmp"));
            Assert.IsTrue(filters.IsIgnored("Assets/Old/a.png"));
            Assert.IsFalse(filters.IsIgnored("Assets/a.png"));
        }

        [Test]
        public void Filters_RootsAreResourcesStreamingAssetsAndTheExtraOnes()
        {
            var filters = new ExplorerFilters(null, null, new[] { "Assets/Addressable", "Assets/Data/config.json\\" });

            Assert.IsTrue(filters.IsRoot("Assets/Game/Resources/Sfx/jump.wav"));
            Assert.IsTrue(filters.IsRoot("Assets/StreamingAssets/data.bin"));
            Assert.IsTrue(filters.IsRoot("Assets/Addressable/Hero.prefab"));
            Assert.IsTrue(filters.IsRoot("Assets/Data/config.json"));
            Assert.IsFalse(filters.IsRoot("Assets/AddressableOther/Hero.prefab"));
            Assert.IsFalse(filters.IsRoot("Assets/Art/Hero.png"));
            Assert.IsFalse(filters.IsRoot(string.Empty));
        }

        [Test]
        public void Unused_ReportsWhatNothingReaches_SortedAndWithoutIgnoredOnes()
        {
            var assets = new[]
            {
                "Assets/Level.unity",
                "Assets/Hero.prefab",
                "Assets/Zebra.png",
                "Assets/Apple.png",
                "Assets/Script.cs",
                "Assets/Res/Resources/Loaded.png",
                "Assets/Res/Resources/Used.png",
                "Assets/Used.png",
            };
            var graph = Graph(
                ("Assets/Level.unity", new[] { "Assets/Hero.prefab" }),
                ("Assets/Hero.prefab", new[] { "Assets/Used.png" }),
                ("Assets/Res/Resources/Loaded.png", new string[0]));

            var unused = UnusedAssetFinder.Find(assets, graph, new[] { "Assets/Level.unity" }, ExplorerFilters.Defaults());

            CollectionAssert.AreEqual(new[] { "Assets/Apple.png", "Assets/Zebra.png" }, unused);
        }

        [Test]
        public void Unused_ResourcesAssetsAreRootsAndTheirReferencesAreUsed()
        {
            var assets = new[] { "Assets/Resources/Menu.prefab", "Assets/Menu.mat", "Assets/Stray.mat" };
            var graph = Graph(("Assets/Resources/Menu.prefab", new[] { "Assets/Menu.mat" }));

            var unused = UnusedAssetFinder.Find(assets, graph, null, ExplorerFilters.Defaults());

            CollectionAssert.AreEqual(new[] { "Assets/Stray.mat" }, unused);
        }

        [Test]
        public void Unused_WithoutRootsEverythingExceptResourcesIsUnused()
        {
            var assets = new[] { "Assets/a.png", "Assets/b.png" };

            var unused = UnusedAssetFinder.Find(assets, new AssetGraph(), null, ExplorerFilters.Defaults());

            Assert.AreEqual(2, unused.Count);
        }

        [Test]
        public void Unused_RejectsNullGraphAndFilters()
        {
            Assert.Throws<ArgumentNullException>(() => UnusedAssetFinder.Find(null, null, null, ExplorerFilters.Defaults()));
            Assert.Throws<ArgumentNullException>(() => UnusedAssetFinder.Find(null, new AssetGraph(), null, null));
        }

        [Test]
        public void GraphScan_ReadsEveryAssetInSteps()
        {
            var assets = Enumerable.Range(0, 50).Select(i => "Assets/a" + i + ".png").ToList();
            var calls = 0;
            var scan = new GraphScan(assets, path =>
            {
                calls++;
                return new[] { "Assets/shared.mat" };
            });

            Assert.IsFalse(scan.IsComplete);
            var guard = 0;
            while (!scan.Step(0) && guard++ < 1000)
            {
            }

            Assert.IsTrue(scan.IsComplete);
            Assert.AreEqual(50, calls);
            Assert.AreEqual(50, scan.Done);
            Assert.AreEqual(1f, scan.Progress);
            Assert.AreEqual(50, scan.Graph.UsedBy("Assets/shared.mat").Count);
        }

        [Test]
        public void GraphScan_AnEmptyListIsCompleteAtOnce()
        {
            var scan = new GraphScan(new List<string>(), _ => null);

            Assert.IsTrue(scan.Step(5));
            Assert.AreEqual(1f, scan.Progress);
        }

        [Test]
        public void Duplicates_GroupsFilesWithTheSameSizeAndContent()
        {
            var contents = new Dictionary<string, string>
            {
                { "Assets/a.png", "AAA" },
                { "Assets/b.png", "AAA" },
                { "Assets/c.png", "BBB" },
                { "Assets/d.png", "AAA" },
                { "Assets/e.png", "ZZZ" },
            };
            var candidates = new[]
            {
                new DuplicateCandidate("Assets/a.png", 100),
                new DuplicateCandidate("Assets/b.png", 100),
                new DuplicateCandidate("Assets/c.png", 100),
                new DuplicateCandidate("Assets/d.png", 100),
                new DuplicateCandidate("Assets/e.png", 999),
            };
            var hashed = new List<string>();
            var scan = new DuplicateScan(candidates, path =>
            {
                hashed.Add(path);
                return contents[path];
            }, 0);

            while (!scan.Step(0))
            {
            }

            Assert.AreEqual(1, scan.Groups.Count);
            CollectionAssert.AreEqual(new[] { "Assets/a.png", "Assets/b.png", "Assets/d.png" }, scan.Groups[0].Paths);
            Assert.AreEqual(100, scan.Groups[0].Size);
            Assert.AreEqual(200, scan.Groups[0].WastedBytes);
            CollectionAssert.DoesNotContain(hashed, "Assets/e.png");
        }

        [Test]
        public void Duplicates_SortMostWastefulFirst()
        {
            var candidates = new[]
            {
                new DuplicateCandidate("Assets/small1.png", 10),
                new DuplicateCandidate("Assets/small2.png", 10),
                new DuplicateCandidate("Assets/big1.png", 5000),
                new DuplicateCandidate("Assets/big2.png", 5000),
            };
            var scan = new DuplicateScan(candidates, path => path.Contains("small") ? "s" : "b", 0);

            while (!scan.Step(0))
            {
            }

            Assert.AreEqual(2, scan.Groups.Count);
            Assert.AreEqual(5000, scan.Groups[0].Size);
        }

        [Test]
        public void Duplicates_SkipSmallEmptyAndUnreadableFiles()
        {
            var candidates = new[]
            {
                new DuplicateCandidate("Assets/tiny1.png", 10),
                new DuplicateCandidate("Assets/tiny2.png", 10),
                new DuplicateCandidate("Assets/empty1.png", 0),
                new DuplicateCandidate("Assets/empty2.png", 0),
                new DuplicateCandidate("Assets/bad1.png", 500),
                new DuplicateCandidate("Assets/bad2.png", 500),
                null,
            };
            var scan = new DuplicateScan(candidates, path => path.Contains("bad") ? null : "x", 100);

            while (!scan.Step(0))
            {
            }

            Assert.IsEmpty(scan.Groups);
            Assert.AreEqual(2, scan.Total);
        }

        [Test]
        public void Duplicates_GroupsAreEmptyUntilTheScanIsComplete()
        {
            var scan = new DuplicateScan(new[] { new DuplicateCandidate("Assets/a.png", 10), new DuplicateCandidate("Assets/b.png", 10) }, _ => "x", 0);

            Assert.IsEmpty(scan.Groups);
            Assert.IsFalse(scan.IsComplete);
            Assert.IsFalse(scan.Step(0));
            Assert.IsEmpty(scan.Groups);
            Assert.IsTrue(scan.Step(0));
            Assert.AreEqual(1, scan.Groups.Count);
        }

        [TestCase(0L, "0 B")]
        [TestCase(1536L, "1.5 KB")]
        [TestCase(5L * 1024 * 1024, "5 MB")]
        [TestCase(-1L, "0 B")]
        public void Format_Size(long bytes, string expected)
        {
            Assert.AreEqual(expected, ExplorerFormat.Size(bytes));
        }

        [TestCase("Assets/Art/Hero.png", "Hero.png", "Assets/Art")]
        [TestCase("Hero.png", "Hero.png", "")]
        [TestCase("", "", "")]
        public void Format_SplitsNameAndFolder(string path, string name, string folder)
        {
            Assert.AreEqual(name, ExplorerFormat.NameOf(path));
            Assert.AreEqual(folder, ExplorerFormat.FolderOf(path));
        }
    }
}
