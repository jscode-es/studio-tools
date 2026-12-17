using System;
using System.Linq;
using NUnit.Framework;
using Studio.Runtime.AI.BehaviourTree;
using UnityEngine;

namespace Studio.Editor.Modules.BehaviourTree.Tests
{
    public sealed class BtAssetAndCatalogTests
    {
        private BehaviourTreeAsset _asset;

        [SetUp]
        public void SetUp()
        {
            _asset = ScriptableObject.CreateInstance<BehaviourTreeAsset>();
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(_asset);
        }

        [Test]
        public void EnsureRoot_CreatesItOnce()
        {
            var first = _asset.EnsureRoot();
            var second = _asset.EnsureRoot();

            Assert.IsInstanceOf<BtRoot>(first);
            Assert.AreSame(first, second);
            Assert.AreEqual(1, _asset.Nodes.Count);
            Assert.AreSame(first, _asset.Root);
        }

        [Test]
        public void AddNode_CreatesANodeOfThatType_AtThePosition()
        {
            var node = _asset.AddNode(typeof(BtWait), new Vector2(10f, 20f));

            Assert.IsInstanceOf<BtWait>(node);
            Assert.AreEqual(new Vector2(10f, 20f), node.Position);
            Assert.AreSame(node, _asset.Find(node.Id));
        }

        [Test]
        public void AddNode_RejectsTypesThatAreNotConcreteNodes()
        {
            Assert.Throws<ArgumentException>(() => _asset.AddNode(typeof(BtNode), Vector2.zero));
            Assert.Throws<ArgumentException>(() => _asset.AddNode(typeof(string), Vector2.zero));
            Assert.Throws<ArgumentException>(() => _asset.AddNode(null, Vector2.zero));
        }

        [Test]
        public void RemoveNode_NeverRemovesTheRoot()
        {
            var root = _asset.EnsureRoot();
            var wait = _asset.AddNode(typeof(BtWait), Vector2.zero);

            Assert.IsFalse(_asset.RemoveNode(root.Id));
            Assert.IsTrue(_asset.RemoveNode(wait.Id));
            Assert.AreEqual(1, _asset.Nodes.Count);
        }

        [Test]
        public void ResolveAndTick_RunTheTree()
        {
            var root = _asset.EnsureRoot();
            var sequence = _asset.AddNode(typeof(BtSequence), Vector2.zero);
            var flag = _asset.AddNode(typeof(BtSetFlag), Vector2.zero);
            BtGraph.TryConnect(_asset.Nodes, root.Id, sequence.Id, out _);
            BtGraph.TryConnect(_asset.Nodes, sequence.Id, flag.Id, out _);
            _asset.Resolve();
            var context = BtTestSupport.Context();

            Assert.AreEqual(BtStatus.Success, _asset.Tick(context));
            Assert.IsTrue(context.Blackboard.GetBool("alerted"));
        }

        [Test]
        public void ATreeWithoutRoot_FailsInsteadOfThrowing()
        {
            Assert.AreEqual(BtStatus.Failure, _asset.Tick(BtTestSupport.Context()));
        }

        [Test]
        public void AnInstantiatedCopy_KeepsTheNodesAndTheirTypes_ButHasItsOwnState()
        {
            var root = _asset.EnsureRoot();
            var wait = (BtWait)_asset.AddNode(typeof(BtWait), Vector2.zero);
            wait.Seconds = 5f;
            BtGraph.TryConnect(_asset.Nodes, root.Id, wait.Id, out _);

            var copy = UnityEngine.Object.Instantiate(_asset);
            try
            {
                copy.Resolve();
                Assert.AreEqual(2, copy.Nodes.Count);
                Assert.IsInstanceOf<BtRoot>(copy.Root);
                var copiedWait = copy.Find(wait.Id) as BtWait;
                Assert.IsNotNull(copiedWait);
                Assert.AreNotSame(wait, copiedWait);
                Assert.AreEqual(5f, copiedWait.Seconds, 0.0001f);

                Assert.AreEqual(BtStatus.Running, copy.Tick(BtTestSupport.Context(0f)));
                Assert.IsTrue(copiedWait.IsRunning);
                Assert.IsFalse(wait.IsRunning);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(copy);
            }
        }

        [Test]
        public void Validate_ReportsTheStateOfTheTree()
        {
            _asset.EnsureRoot();

            var issues = _asset.Validate();

            Assert.IsTrue(issues.Any(issue => issue.Message.Contains("Root has no child")));
        }

        [Test]
        public void Catalog_ListsTheBuiltInNodes_WithoutTheRoot()
        {
            var types = BtNodeCatalog.All.Select(info => info.Type).ToList();

            CollectionAssert.Contains(types, typeof(BtSequence));
            CollectionAssert.Contains(types, typeof(BtMoveTo));
            CollectionAssert.DoesNotContain(types, typeof(BtRoot));
        }

        [Test]
        public void Catalog_EveryNodeCanBeCreatedByTheAsset()
        {
            foreach (var info in BtNodeCatalog.All)
            {
                BtNode node = null;
                Assert.DoesNotThrow(() => node = _asset.AddNode(info.Type, Vector2.zero), info.Type.Name);
                Assert.IsNotNull(node, info.Type.Name);
                Assert.IsFalse(string.IsNullOrEmpty(node.Id), info.Type.Name);
            }
        }

        [Test]
        public void Catalog_NamesAreUniqueWithinACategory()
        {
            var paths = BtNodeCatalog.All.Select(info => info.MenuPath).ToList();

            CollectionAssert.AreEquivalent(paths.Distinct().ToList(), paths);
        }

        [Test]
        public void Catalog_GroupsCompositesFirst()
        {
            Assert.AreEqual("Composite", BtNodeCatalog.All[0].Category);
        }

        [Test]
        public void EveryCatalogNode_HasAConsistentShape()
        {
            foreach (var info in BtNodeCatalog.All)
            {
                var node = _asset.AddNode(info.Type, Vector2.zero);
                var kind = BtNodeCatalog.KindOf(node);

                Assert.IsTrue(node.AcceptsParent, info.Type.Name);
                if (info.Category == "Composite")
                {
                    Assert.AreEqual(BtNodeKind.Composite, kind, info.Type.Name);
                }

                if (info.Category == "Action" || info.Category == "Condition")
                {
                    Assert.AreEqual(BtNodeKind.Leaf, kind, info.Type.Name);
                }
            }
        }

        [TestCase("BtMoveTo", "Move To")]
        [TestCase("BtSequence", "Sequence")]
        [TestCase("BtDetectTarget", "Detect Target")]
        [TestCase("PatrolAction", "Patrol Action")]
        [TestCase("Bt", "Bt")]
        [TestCase("Btrfs", "Btrfs")]
        [TestCase("", "")]
        public void Humanize_TurnsTypeNamesIntoLabels(string input, string expected)
        {
            Assert.AreEqual(expected, BtNodeInfo.Humanize(input));
        }

        [Test]
        public void NodeInfo_ReadsTheAttribute()
        {
            Assert.AreEqual("Move To", BtNodeInfo.NameOf(typeof(BtMoveTo)));
            Assert.AreEqual("Action", BtNodeInfo.CategoryOf(typeof(BtMoveTo)));
            Assert.IsNotEmpty(BtNodeInfo.DescriptionOf(typeof(BtMoveTo)));
            Assert.AreEqual(BtNodeInfo.DefaultCategory, BtNodeInfo.CategoryOf(typeof(ScriptedNode)));
        }
    }
}
