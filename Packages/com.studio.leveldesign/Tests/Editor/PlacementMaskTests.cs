using NUnit.Framework;
using UnityEngine;

namespace Studio.Editor.Modules.LevelDesign.Tests
{
    public sealed class PlacementMaskTests
    {
        private static Vector3 NormalAtSlope(float degrees)
        {
            var radians = degrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(radians), Mathf.Cos(radians), 0f);
        }

        [Test]
        public void Open_AllowsEverything()
        {
            var mask = PlacementMask.Open;

            Assert.IsTrue(mask.IsOpen);
            Assert.IsTrue(mask.Allows(new Vector3(0f, -500f, 0f), Vector3.up));
            Assert.IsTrue(mask.Allows(new Vector3(0f, 500f, 0f), Vector3.right));
            Assert.IsTrue(mask.Allows(Vector3.zero, Vector3.down));
        }

        [Test]
        public void SlopeOf_IsZeroOnFlatGroundAndNinetyOnAWall()
        {
            Assert.AreEqual(0f, PlacementMask.SlopeOf(Vector3.up), 0.001f);
            Assert.AreEqual(90f, PlacementMask.SlopeOf(Vector3.right), 0.001f);
            Assert.AreEqual(45f, PlacementMask.SlopeOf(NormalAtSlope(45f)), 0.01f);
        }

        [Test]
        public void SlopeOf_IgnoresTheLengthOfTheNormal()
        {
            Assert.AreEqual(45f, PlacementMask.SlopeOf(NormalAtSlope(45f) * 3f), 0.01f);
        }

        [Test]
        public void SlopeOf_TreatsAZeroNormalAsFlat()
        {
            Assert.AreEqual(0f, PlacementMask.SlopeOf(Vector3.zero), 0.001f);
        }

        [Test]
        public void MaxSlope_KeepsPrefabsOffSteepSurfaces()
        {
            var mask = new PlacementMask(0f, 30f, false, 0f, 0f);

            Assert.IsTrue(mask.Allows(Vector3.zero, NormalAtSlope(10f)));
            Assert.IsTrue(mask.Allows(Vector3.zero, NormalAtSlope(30f - 0.5f)));
            Assert.IsFalse(mask.Allows(Vector3.zero, NormalAtSlope(40f)));
        }

        [Test]
        public void MinSlope_KeepsPrefabsOffFlatGround()
        {
            var mask = new PlacementMask(40f, 90f, false, 0f, 0f);

            Assert.IsFalse(mask.Allows(Vector3.zero, Vector3.up));
            Assert.IsFalse(mask.Allows(Vector3.zero, NormalAtSlope(20f)));
            Assert.IsTrue(mask.Allows(Vector3.zero, NormalAtSlope(60f)));
        }

        [Test]
        public void HeightRange_IncludesBothEnds()
        {
            var mask = new PlacementMask(0f, 90f, true, 10f, 50f);

            Assert.IsFalse(mask.Allows(new Vector3(0f, 9.9f, 0f), Vector3.up));
            Assert.IsTrue(mask.Allows(new Vector3(0f, 10f, 0f), Vector3.up));
            Assert.IsTrue(mask.Allows(new Vector3(0f, 50f, 0f), Vector3.up));
            Assert.IsFalse(mask.Allows(new Vector3(0f, 50.1f, 0f), Vector3.up));
        }

        [Test]
        public void HeightRange_IsIgnoredWhenSwitchedOff()
        {
            var mask = new PlacementMask(0f, 90f, false, 10f, 50f);

            Assert.IsTrue(mask.Allows(new Vector3(0f, 500f, 0f), Vector3.up));
        }

        [Test]
        public void HeightRange_FixesSwappedLimits()
        {
            var mask = new PlacementMask(0f, 90f, true, 50f, 10f);

            Assert.AreEqual(10f, mask.MinHeight, 0.0001f);
            Assert.AreEqual(50f, mask.MaxHeight, 0.0001f);
            Assert.IsTrue(mask.Allows(new Vector3(0f, 30f, 0f), Vector3.up));
        }

        [Test]
        public void Constructor_ClampsSlopesToTheValidRange()
        {
            var mask = new PlacementMask(-5f, 200f, false, 0f, 0f);

            Assert.AreEqual(0f, mask.MinSlope, 0.0001f);
            Assert.AreEqual(90f, mask.MaxSlope, 0.0001f);
            Assert.IsTrue(mask.IsOpen);
        }

        [Test]
        public void Combined_NeedsSlopeAndHeight()
        {
            var mask = new PlacementMask(0f, 30f, true, 0f, 20f);

            Assert.IsTrue(mask.Allows(new Vector3(0f, 5f, 0f), NormalAtSlope(10f)));
            Assert.IsFalse(mask.Allows(new Vector3(0f, 5f, 0f), NormalAtSlope(50f)));
            Assert.IsFalse(mask.Allows(new Vector3(0f, 25f, 0f), NormalAtSlope(10f)));
        }
    }
}
