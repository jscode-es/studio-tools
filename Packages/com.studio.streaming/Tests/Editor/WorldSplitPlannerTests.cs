using System;
using System.Collections.Generic;
using NUnit.Framework;
using Studio.Runtime.Streaming;

namespace Studio.Editor.Modules.Streaming.Tests
{
    public sealed class WorldSplitPlannerTests
    {
        private static SplitItem Box(string name, float x, float z, float half, int layer = 0)
        {
            return new SplitItem(name, layer, x - half, z - half, x + half, z + half);
        }

        [Test]
        public void AssignsEachObjectToTheCellOfItsCentre()
        {
            var items = new List<SplitItem> { Box("A", 50f, 50f, 5f), Box("B", 150f, 50f, 5f), Box("C", -50f, -50f, 5f) };

            var plan = WorldSplitPlanner.Build(items, 100f, 0f, 0f, 1f);

            Assert.AreEqual(3, plan.Cells.Count);
            Assert.AreEqual(new CellCoord(-1, -1), plan.Cells[0].Cell);
            Assert.AreEqual(new CellCoord(0, 0), plan.Cells[1].Cell);
            Assert.AreEqual(new CellCoord(1, 0), plan.Cells[2].Cell);
            Assert.AreEqual(3, plan.ItemCount);
        }

        [Test]
        public void ObjectsInTheSameCellAndLayerShareAScene()
        {
            var items = new List<SplitItem> { Box("A", 10f, 10f, 2f), Box("B", 80f, 80f, 2f) };

            var plan = WorldSplitPlanner.Build(items, 100f, 0f, 0f, 1f);

            Assert.AreEqual(1, plan.Cells.Count);
            CollectionAssert.AreEqual(new[] { 0, 1 }, plan.Cells[0].ItemIndexes);
        }

        [Test]
        public void LayersOfTheSameCellGetTheirOwnScenes()
        {
            var items = new List<SplitItem> { Box("Ground", 50f, 50f, 5f, 0), Box("Props", 50f, 50f, 5f, 1) };

            var plan = WorldSplitPlanner.Build(items, 100f, 0f, 0f, 1f);

            Assert.AreEqual(2, plan.Cells.Count);
            Assert.AreEqual(0, plan.Cells[0].Layer);
            Assert.AreEqual(1, plan.Cells[1].Layer);
        }

        [Test]
        public void ReportsObjectsThatStickOutByMoreThanTheTolerance()
        {
            var items = new List<SplitItem> { Box("Small", 50f, 50f, 10f), Box("Wall", 50f, 50f, 70f) };

            var plan = WorldSplitPlanner.Build(items, 100f, 0f, 0f, 1f);

            Assert.AreEqual(1, plan.Crossing.Count);
            Assert.AreEqual(1, plan.Crossing[0].ItemIndex);
            Assert.AreEqual(20f, plan.Crossing[0].Overshoot, 0.01f);
        }

        [Test]
        public void ATinyOvershootIsWithinTheTolerance()
        {
            var items = new List<SplitItem> { new SplitItem("Edge", 0, -0.5f, 10f, 20f, 20f) };

            var plan = WorldSplitPlanner.Build(items, 100f, 0f, 0f, 1f);

            CollectionAssert.IsEmpty(plan.Crossing);
        }

        [Test]
        public void ThrowsForACellSizeOfZero()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => WorldSplitPlanner.Build(new List<SplitItem>(), 0f, 0f, 0f, 1f));
        }

        [Test]
        public void SceneFileName_KeepsTheSignOfNegativeCells_AndCleansTheNames()
        {
            Assert.AreEqual("My-World_-1_2_Props.unity", WorldSplitPlanner.SceneFileName("My World", new CellCoord(-1, 2), "Props"));
            Assert.AreEqual("World_0_0_Layer.unity", WorldSplitPlanner.SceneFileName(" ", new CellCoord(0, 0), "Layer"));
        }
    }
}
