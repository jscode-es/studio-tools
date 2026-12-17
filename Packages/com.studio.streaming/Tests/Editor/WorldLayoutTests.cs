using System;
using NUnit.Framework;
using Studio.Runtime.Streaming;

namespace Studio.Editor.Modules.Streaming.Tests
{
    public sealed class WorldLayoutTests
    {
        [Test]
        public void UnloadRadius_IsNeverBelowTheLoadRadius()
        {
            var layout = new WorldLayout(100f, 0f, 0f, new[] { 100f }, new[] { 50f });
            Assert.AreEqual(100f, layout.UnloadRadius(0), 0.001f);
        }

        [Test]
        public void Constructor_RejectsABadCellSize()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new WorldLayout(0f, 0f, 0f, new[] { 100f }, new[] { 150f }));
        }

        [Test]
        public void Constructor_RejectsMismatchedRadii()
        {
            Assert.Throws<ArgumentException>(() => new WorldLayout(100f, 0f, 0f, new[] { 100f, 50f }, new[] { 150f }));
        }

        [Test]
        public void AddCell_RejectsALayerThatDoesNotExist()
        {
            var layout = new WorldLayout(100f, 0f, 0f, new[] { 100f }, new[] { 150f });
            Assert.Throws<ArgumentOutOfRangeException>(() => layout.AddCell(new CellCoord(0, 0), 1));
        }

        [Test]
        public void AddCell_KeepsEachLayerOnce_AndHasFindsIt()
        {
            var layout = new WorldLayout(100f, 0f, 0f, new[] { 100f, 50f }, new[] { 150f, 80f });
            layout.AddCell(new CellCoord(0, 0), 1);
            layout.AddCell(new CellCoord(0, 0), 1);
            layout.AddCell(new CellCoord(0, 0), 0);

            Assert.AreEqual(1, layout.CellCount);
            Assert.IsTrue(layout.Has(new CellLayerKey(new CellCoord(0, 0), 0)));
            Assert.IsTrue(layout.Has(new CellLayerKey(new CellCoord(0, 0), 1)));
            Assert.IsFalse(layout.Has(new CellLayerKey(new CellCoord(1, 0), 0)));
        }
    }
}
