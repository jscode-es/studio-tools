using System.Collections.Generic;
using NUnit.Framework;
using Studio.Runtime.AI.BehaviourTree;
using UnityEngine;

namespace Studio.Editor.Modules.BehaviourTree.Tests
{
    public sealed class BtGraphTests
    {
        private static List<BtNode> Nodes(params BtNode[] nodes) => new List<BtNode>(nodes);

        [Test]
        public void TryConnect_LinksParentAndChild()
        {
            var parent = new BtSequence();
            var child = new BtWait();
            var nodes = Nodes(parent, child);

            Assert.IsTrue(BtGraph.TryConnect(nodes, parent.Id, child.Id, out var error), error);

            CollectionAssert.AreEqual(new[] { child.Id }, parent.ChildIds);
            Assert.AreSame(parent, BtGraph.FindParent(nodes, child.Id));
        }

        [Test]
        public void TryConnect_MovesAChildFromItsPreviousParent()
        {
            var first = new BtSequence();
            var second = new BtSelector();
            var child = new BtWait();
            var nodes = Nodes(first, second, child);
            BtGraph.TryConnect(nodes, first.Id, child.Id, out _);

            Assert.IsTrue(BtGraph.TryConnect(nodes, second.Id, child.Id, out _));

            Assert.AreEqual(0, first.ChildIds.Count);
            Assert.AreEqual(1, second.ChildIds.Count);
        }

        [Test]
        public void TryConnect_RefusesASecondChildOnADecorator()
        {
            var inverter = new BtInverter();
            var a = new BtWait();
            var b = new BtWait();
            var nodes = Nodes(inverter, a, b);
            BtGraph.TryConnect(nodes, inverter.Id, a.Id, out _);

            Assert.IsFalse(BtGraph.TryConnect(nodes, inverter.Id, b.Id, out var error));
            StringAssert.Contains("only 1 child", error);
            Assert.AreEqual(1, inverter.ChildIds.Count);
        }

        [Test]
        public void TryConnect_RefusesLoops()
        {
            var top = new BtSequence();
            var below = new BtSelector();
            var nodes = Nodes(top, below);
            BtGraph.TryConnect(nodes, top.Id, below.Id, out _);

            Assert.IsFalse(BtGraph.TryConnect(nodes, below.Id, top.Id, out var error));
            StringAssert.Contains("loop", error);
            Assert.IsFalse(BtGraph.TryConnect(nodes, top.Id, top.Id, out _));
        }

        [Test]
        public void TryConnect_RefusesTheRootAsChild_AndLeavesAsParents()
        {
            var root = new BtRoot();
            var sequence = new BtSequence();
            var leaf = new BtWait();
            var other = new BtWait();
            var nodes = Nodes(root, sequence, leaf, other);

            Assert.IsFalse(BtGraph.TryConnect(nodes, sequence.Id, root.Id, out _));
            Assert.IsFalse(BtGraph.TryConnect(nodes, leaf.Id, other.Id, out _));
        }

        [Test]
        public void TryConnect_RefusesTheSameConnectionTwice_AndMissingNodes()
        {
            var parent = new BtSequence();
            var child = new BtWait();
            var nodes = Nodes(parent, child);
            BtGraph.TryConnect(nodes, parent.Id, child.Id, out _);

            Assert.IsFalse(BtGraph.TryConnect(nodes, parent.Id, child.Id, out _));
            Assert.IsFalse(BtGraph.TryConnect(nodes, parent.Id, "missing", out _));
        }

        [Test]
        public void Disconnect_RemovesTheLink()
        {
            var parent = new BtSequence();
            var child = new BtWait();
            var nodes = Nodes(parent, child);
            BtGraph.TryConnect(nodes, parent.Id, child.Id, out _);

            Assert.IsTrue(BtGraph.Disconnect(nodes, child.Id));

            Assert.AreEqual(0, parent.ChildIds.Count);
            Assert.IsFalse(BtGraph.Disconnect(nodes, child.Id));
        }

        [Test]
        public void RemoveNode_RemovesTheLinksToIt_AndKeepsItsChildren()
        {
            var top = new BtSequence();
            var middle = new BtSelector();
            var leaf = new BtWait();
            var nodes = Nodes(top, middle, leaf);
            BtGraph.TryConnect(nodes, top.Id, middle.Id, out _);
            BtGraph.TryConnect(nodes, middle.Id, leaf.Id, out _);

            Assert.IsTrue(BtGraph.RemoveNode(nodes, middle.Id));

            Assert.AreEqual(2, nodes.Count);
            Assert.AreEqual(0, top.ChildIds.Count);
            Assert.IsNull(BtGraph.FindParent(nodes, leaf.Id));
            Assert.IsFalse(BtGraph.RemoveNode(nodes, middle.Id));
        }

        [Test]
        public void SortChildrenByPosition_OrdersLeftToRight()
        {
            var parent = new BtSequence();
            var left = new BtWait { Position = new Vector2(-100f, 100f) };
            var middle = new BtWait { Position = new Vector2(0f, 100f) };
            var right = new BtWait { Position = new Vector2(100f, 100f) };
            var nodes = Nodes(parent, right, left, middle);
            BtGraph.TryConnect(nodes, parent.Id, right.Id, out _);
            BtGraph.TryConnect(nodes, parent.Id, left.Id, out _);
            BtGraph.TryConnect(nodes, parent.Id, middle.Id, out _);

            BtGraph.SortChildrenByPosition(nodes);

            CollectionAssert.AreEqual(new[] { left.Id, middle.Id, right.Id }, parent.ChildIds);
        }

        [Test]
        public void SortChildrenByPosition_KeepsTheOrderOfEqualPositions()
        {
            var parent = new BtSequence();
            var a = new BtWait { Position = new Vector2(5f, 0f) };
            var b = new BtWait { Position = new Vector2(5f, 0f) };
            var nodes = Nodes(parent, a, b);
            BtGraph.TryConnect(nodes, parent.Id, b.Id, out _);
            BtGraph.TryConnect(nodes, parent.Id, a.Id, out _);

            BtGraph.SortChildrenByPosition(nodes);

            CollectionAssert.AreEqual(new[] { b.Id, a.Id }, parent.ChildIds);
        }

        [Test]
        public void AutoLayout_PutsChildrenBelowTheirParent_AndCentresTheParent()
        {
            var root = new BtRoot();
            var sequence = new BtSequence();
            var a = new BtWait();
            var b = new BtWait();
            var nodes = Nodes(root, sequence, a, b);
            BtGraph.TryConnect(nodes, root.Id, sequence.Id, out _);
            BtGraph.TryConnect(nodes, sequence.Id, a.Id, out _);
            BtGraph.TryConnect(nodes, sequence.Id, b.Id, out _);

            BtGraph.AutoLayout(nodes, root.Id, 200f, 100f);

            Assert.AreEqual(new Vector2(100f, 0f), root.Position);
            Assert.AreEqual(new Vector2(100f, 100f), sequence.Position);
            Assert.AreEqual(new Vector2(0f, 200f), a.Position);
            Assert.AreEqual(new Vector2(200f, 200f), b.Position);
        }

        [Test]
        public void AutoLayout_PutsUnconnectedNodesInARowToTheRight()
        {
            var root = new BtRoot();
            var child = new BtWait();
            var orphan = new BtWait();
            var nodes = Nodes(root, child, orphan);
            BtGraph.TryConnect(nodes, root.Id, child.Id, out _);

            BtGraph.AutoLayout(nodes, root.Id, 200f, 100f);

            Assert.AreEqual(new Vector2(200f, 0f), orphan.Position);
        }

        [Test]
        public void Index_IgnoresNullNodes()
        {
            var node = new BtWait();

            var index = BtGraph.Index(new List<BtNode> { null, node });

            Assert.AreEqual(1, index.Count);
            Assert.AreSame(node, index[node.Id]);
        }
    }
}
