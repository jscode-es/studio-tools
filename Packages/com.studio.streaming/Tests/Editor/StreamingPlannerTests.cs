using System.Collections.Generic;
using NUnit.Framework;
using Studio.Runtime.Streaming;

namespace Studio.Editor.Modules.Streaming.Tests
{
    public sealed class StreamingPlannerTests
    {
        private static readonly CellLayerKey[] None = new CellLayerKey[0];

        private static WorldLayout Row(params int[] cellsX)
        {
            var layout = new WorldLayout(100f, 0f, 0f, new[] { 150f }, new[] { 250f });
            for (var i = 0; i < cellsX.Length; i++)
            {
                layout.AddCell(new CellCoord(cellsX[i], 0), 0);
            }

            return layout;
        }

        private static CellLayerKey Key(int x, int layer = 0) => new CellLayerKey(new CellCoord(x, 0), layer);

        private static StreamingFocus At(float x, float z) => new StreamingFocus(x, z, 0f, 0f, 0f);

        [Test]
        public void LoadsTheCellsInsideTheLoadRadius()
        {
            var plan = StreamingPlanner.Build(Row(0, 1, 3, 5), At(50f, 50f), None, None, None, 10);

            CollectionAssert.AreEqual(new[] { Key(0), Key(1) }, plan.Load);
            CollectionAssert.IsEmpty(plan.Unload);
        }

        [Test]
        public void KeepsALoadedCellBetweenTheLoadAndUnloadRadii()
        {
            // Cell 3 is 250 m away: beyond the load radius (150) but not beyond the unload radius (250).
            var plan = StreamingPlanner.Build(Row(0, 3), At(50f, 50f), new[] { Key(3) }, None, None, 10);

            CollectionAssert.DoesNotContain(plan.Unload, Key(3));
            CollectionAssert.DoesNotContain(plan.Load, Key(3));
        }

        [Test]
        public void UnloadsACellBeyondTheUnloadRadius()
        {
            var plan = StreamingPlanner.Build(Row(0, 5), At(50f, 50f), new[] { Key(0), Key(5) }, None, None, 10);

            CollectionAssert.AreEqual(new[] { Key(5) }, plan.Unload);
        }

        [Test]
        public void UnloadsTheFarthestFirst()
        {
            var plan = StreamingPlanner.Build(Row(0, 6, 8), At(50f, 50f), new[] { Key(6), Key(8) }, None, None, 10);

            CollectionAssert.AreEqual(new[] { Key(8), Key(6) }, plan.Unload);
        }

        [Test]
        public void LoadsTheCellAheadFirst_WhenTheFocusIsMoving()
        {
            var focus = new StreamingFocus(150f, 50f, 1f, 0f, 100f);
            var plan = StreamingPlanner.Build(Row(0, 1, 2), focus, new[] { Key(1) }, None, None, 1);

            CollectionAssert.AreEqual(new[] { Key(2) }, plan.Load);
        }

        [Test]
        public void Loads_NearestFirst_WithoutLookAhead()
        {
            var plan = StreamingPlanner.Build(Row(0, 1), At(150f, 50f), None, None, None, 1);

            Assert.AreEqual(Key(1), plan.Load[0]);
        }

        [Test]
        public void TheLimitCountsLoadsAlreadyInFlight()
        {
            var plan = StreamingPlanner.Build(Row(0, 1, 2), At(50f, 50f), None, new[] { Key(0) }, None, 2);

            Assert.AreEqual(1, plan.Load.Count);
            CollectionAssert.DoesNotContain(plan.Load, Key(0));
        }

        [Test]
        public void LoadsNothing_WhenTheLimitIsAlreadyReached()
        {
            var plan = StreamingPlanner.Build(Row(0, 1, 2), At(50f, 50f), None, new[] { Key(0), Key(1) }, None, 2);

            CollectionAssert.IsEmpty(plan.Load);
        }

        [Test]
        public void IgnoresKeysThatFailed()
        {
            var plan = StreamingPlanner.Build(Row(0, 1), At(50f, 50f), None, None, new[] { Key(0) }, 10);

            CollectionAssert.AreEqual(new[] { Key(1) }, plan.Load);
        }

        [Test]
        public void EachLayerUsesItsOwnRadii()
        {
            var layout = new WorldLayout(100f, 0f, 0f, new[] { 150f, 50f }, new[] { 250f, 100f });
            layout.AddCell(new CellCoord(2, 0), 0);
            layout.AddCell(new CellCoord(2, 0), 1);

            // The focus is 150 m from cell 2: inside the first layer's load radius, outside the second's.
            var plan = StreamingPlanner.Build(layout, At(50f, 50f), None, None, None, 10);

            CollectionAssert.AreEqual(new[] { Key(2, 0) }, plan.Load);
        }

        [Test]
        public void ALoadedLayerUnloadsOnItsOwnRadius_WhileAnotherStays()
        {
            var layout = new WorldLayout(100f, 0f, 0f, new[] { 150f, 50f }, new[] { 250f, 100f });
            layout.AddCell(new CellCoord(2, 0), 0);
            layout.AddCell(new CellCoord(2, 0), 1);

            var plan = StreamingPlanner.Build(layout, At(50f, 50f), new List<CellLayerKey> { Key(2, 0), Key(2, 1) }, None, None, 10);

            CollectionAssert.AreEqual(new[] { Key(2, 1) }, plan.Unload);
        }

        [Test]
        public void NeverUnloadsACellThatIsStillLoading()
        {
            var plan = StreamingPlanner.Build(Row(5), At(50f, 50f), None, new[] { Key(5) }, None, 10);

            CollectionAssert.IsEmpty(plan.Unload);
        }
    }
}
