using System.Linq;
using NUnit.Framework;

namespace Studio.Editor.Modules.Streaming.Tests
{
    public sealed class TerrainSplitPlanTests
    {
        [Test]
        public void ASquareTerrainThatDividesWellIsValid()
        {
            var plan = TerrainSplitPlan.Create(513, 512, 1000f, 1000f, 4, 250f);

            Assert.IsTrue(plan.IsValid, string.Join(" ", plan.Problems));
            Assert.AreEqual(129, plan.TileHeightmapResolution);
            Assert.AreEqual(128, plan.TileAlphamapResolution);
            Assert.AreEqual(250f, plan.TileSize, 0.001f);
            Assert.AreEqual(16, plan.TileCount);
        }

        [Test]
        public void TilesShareTheirEdgeSamples()
        {
            var plan = TerrainSplitPlan.Create(513, 512, 1000f, 1000f, 4, 250f);

            Assert.AreEqual(0, plan.HeightOffset(0));
            Assert.AreEqual(128, plan.HeightOffset(1));
            Assert.AreEqual(384, plan.HeightOffset(3));
            Assert.AreEqual(256, plan.AlphaOffset(2));
        }

        [Test]
        public void ItRejectsAHeightmapThatDoesNotDivide()
        {
            var plan = TerrainSplitPlan.Create(513, 512, 1000f, 1000f, 3, 250f);

            Assert.IsFalse(plan.IsValid);
            Assert.IsTrue(plan.Problems.Any(p => p.Contains("heightmap")));
        }

        [Test]
        public void ItRejectsTooFewOrTooManyTiles()
        {
            Assert.IsFalse(TerrainSplitPlan.Create(513, 512, 1000f, 1000f, 1, 250f).IsValid);
            Assert.IsFalse(TerrainSplitPlan.Create(513, 512, 1000f, 1000f, 17, 250f).IsValid);
        }

        [Test]
        public void ItRejectsATerrainThatIsNotSquare()
        {
            var plan = TerrainSplitPlan.Create(513, 512, 1000f, 500f, 4, 250f);

            Assert.IsFalse(plan.IsValid);
            Assert.IsTrue(plan.Problems.Any(p => p.Contains("square")));
        }

        [Test]
        public void ItRejectsTilesThatWouldBeTooSmall()
        {
            var plan = TerrainSplitPlan.Create(65, 64, 1000f, 1000f, 4, 250f);

            Assert.IsFalse(plan.IsValid);
        }

        [Test]
        public void ItMentionsWhenTilesAndCellsDoNotLineUp()
        {
            var plan = TerrainSplitPlan.Create(513, 512, 1000f, 1000f, 4, 100f);

            Assert.IsTrue(plan.IsValid);
            Assert.IsTrue(plan.Notes.Any(n => n.Contains("line up")));
        }
    }
}
