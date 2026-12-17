using System.Linq;
using NUnit.Framework;
using Studio.Runtime.LevelDesign;
using UnityEngine;

namespace Studio.Editor.Modules.LevelDesign.Tests
{
    public sealed class BlockoutMetricsCheckTests
    {
        private static BlockoutMetricsData Metrics => new BlockoutMetricsData();

        private static int Warnings(BlockoutMeshParameters piece, BlockoutRole role = BlockoutRole.Generic)
        {
            return BlockoutMetricsCheck.Evaluate(piece, role, Metrics).Count(f => f.Severity == BlockoutFindingSeverity.Warning);
        }

        [Test]
        public void SlopeDegrees_IsFortyFiveForEqualRiseAndRun()
        {
            Assert.AreEqual(45f, BlockoutMetricsCheck.SlopeDegrees(2f, 2f), 0.001f);
        }

        [Test]
        public void Ramp_WithinTheMaxSlope_HasNoWarning()
        {
            var ramp = new BlockoutMeshParameters(BlockoutShape.Ramp, new Vector3(2f, 1f, 4f));

            Assert.AreEqual(0, Warnings(ramp));
        }

        [Test]
        public void Ramp_SteeperThanTheMaxSlope_Warns()
        {
            var ramp = new BlockoutMeshParameters(BlockoutShape.Ramp, new Vector3(2f, 3f, 2f));

            Assert.AreEqual(1, Warnings(ramp));
        }

        [Test]
        public void Stairs_WithHighSteps_Warn()
        {
            var stairs = new BlockoutMeshParameters(BlockoutShape.Stairs, new Vector3(2f, 2f, 4f), steps: 4);

            Assert.AreEqual(1, Warnings(stairs));
        }

        [Test]
        public void Stairs_WithComfortableSteps_DoNotWarn()
        {
            var stairs = new BlockoutMeshParameters(BlockoutShape.Stairs, new Vector3(2f, 2f, 4f), steps: 10);

            Assert.AreEqual(0, Warnings(stairs));
        }

        [Test]
        public void Stairs_TooShallow_Warn()
        {
            var stairs = new BlockoutMeshParameters(BlockoutShape.Stairs, new Vector3(2f, 1f, 1f), steps: 10);

            Assert.AreEqual(1, Warnings(stairs));
        }

        [Test]
        public void Door_TooLowOrNarrow_WarnsForBoth()
        {
            var door = new BlockoutMeshParameters(BlockoutShape.WallWithOpening, new Vector3(4f, 3f, 0.2f),
                openingWidth: 0.6f, openingHeight: 1.5f, openingSill: 0f);

            Assert.AreEqual(2, Warnings(door));
        }

        [Test]
        public void Window_IsNotCheckedAsADoor()
        {
            var window = new BlockoutMeshParameters(BlockoutShape.WallWithOpening, new Vector3(4f, 3f, 0.2f),
                openingWidth: 0.6f, openingHeight: 0.6f, openingSill: 1f);

            Assert.AreEqual(0, Warnings(window));
        }

        [Test]
        public void Cover_ReportsWhetherThePlayerCanJumpOntoIt()
        {
            var low = new BlockoutMeshParameters(BlockoutShape.Box, new Vector3(2f, 1f, 1f));
            var high = new BlockoutMeshParameters(BlockoutShape.Box, new Vector3(2f, 2f, 1f));

            var lowMessage = BlockoutMetricsCheck.Evaluate(low, BlockoutRole.Cover, Metrics).Single().Message;
            var highMessage = BlockoutMetricsCheck.Evaluate(high, BlockoutRole.Cover, Metrics).Single().Message;

            StringAssert.Contains("can jump", lowMessage);
            StringAssert.Contains("cannot jump", highMessage);
        }

        [Test]
        public void Walls_AreNotCheckedForJumping()
        {
            var wall = new BlockoutMeshParameters(BlockoutShape.Box, new Vector3(4f, 3f, 0.2f));

            Assert.IsEmpty(BlockoutMetricsCheck.Evaluate(wall, BlockoutRole.Wall, Metrics));
        }
    }
}
