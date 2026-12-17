using NUnit.Framework;
using Studio.Runtime.Streaming;

namespace Studio.Editor.Modules.Streaming.Tests
{
    public sealed class StreamingGridTests
    {
        [Test]
        public void CellAt_UsesFloor_SoNegativeCoordinatesGoToNegativeCells()
        {
            Assert.AreEqual(new CellCoord(-1, -1), StreamingGrid.CellAt(-1f, -1f, 100f, 0f, 0f));
            Assert.AreEqual(new CellCoord(0, 0), StreamingGrid.CellAt(0f, 99.9f, 100f, 0f, 0f));
            Assert.AreEqual(new CellCoord(1, 0), StreamingGrid.CellAt(100f, 0f, 100f, 0f, 0f));
        }

        [Test]
        public void CellAt_RespectsTheOrigin()
        {
            Assert.AreEqual(new CellCoord(0, 0), StreamingGrid.CellAt(50f, 50f, 100f, 50f, 50f));
            Assert.AreEqual(new CellCoord(-1, 0), StreamingGrid.CellAt(49f, 50f, 100f, 50f, 50f));
        }

        [Test]
        public void Bounds_AndCenter_MatchTheCell()
        {
            StreamingGrid.Bounds(new CellCoord(-1, 2), 100f, 0f, 0f, out var minX, out var minZ, out var maxX, out var maxZ);
            Assert.AreEqual(-100f, minX, 0.001f);
            Assert.AreEqual(200f, minZ, 0.001f);
            Assert.AreEqual(0f, maxX, 0.001f);
            Assert.AreEqual(300f, maxZ, 0.001f);

            StreamingGrid.Center(new CellCoord(-1, 2), 100f, 0f, 0f, out var x, out var z);
            Assert.AreEqual(-50f, x, 0.001f);
            Assert.AreEqual(250f, z, 0.001f);
        }

        [Test]
        public void DistanceToCell_IsZeroInside_AndMeasuredToTheEdgeOutside()
        {
            Assert.AreEqual(0f, StreamingGrid.DistanceToCell(50f, 50f, new CellCoord(0, 0), 100f, 0f, 0f), 0.001f);
            Assert.AreEqual(200f, StreamingGrid.DistanceToCell(0f, 50f, new CellCoord(2, 0), 100f, 0f, 0f), 0.001f);
            Assert.AreEqual(141.42f, StreamingGrid.DistanceToCell(0f, 0f, new CellCoord(1, 1), 100f, 0f, 0f), 0.01f);
        }
    }
}
