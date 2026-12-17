using NUnit.Framework;
using UnityEngine;

namespace Studio.Editor.Modules.TerrainToolkit.Tests
{
    public sealed class HeightmapOpsTests
    {
        private static float[,] Ramp(int resolution)
        {
            var heights = new float[resolution, resolution];
            for (var y = 0; y < resolution; y++)
            {
                for (var x = 0; x < resolution; x++)
                {
                    heights[y, x] = x / (float)(resolution - 1);
                }
            }

            return heights;
        }

        private static float MaxNeighbourDifference(float[,] heights)
        {
            var max = 0f;
            for (var y = 0; y < heights.GetLength(0); y++)
            {
                for (var x = 0; x < heights.GetLength(1) - 1; x++)
                {
                    max = Mathf.Max(max, Mathf.Abs(heights[y, x] - heights[y, x + 1]));
                }
            }

            return max;
        }

        [Test]
        public void Normalize_StretchesTheValuesToZeroOne()
        {
            var heights = new float[,] { { 0.2f, 0.4f }, { 0.6f, 0.4f } };

            HeightmapOps.Normalize(heights);

            HeightmapOps.MinMax(heights, out var min, out var max);
            Assert.AreEqual(0f, min, 1e-6f);
            Assert.AreEqual(1f, max, 1e-6f);
            Assert.AreEqual(0.5f, heights[0, 1], 1e-6f);
        }

        [Test]
        public void Normalize_TurnsAFlatMapIntoZeros()
        {
            var heights = new float[,] { { 0.3f, 0.3f }, { 0.3f, 0.3f } };

            HeightmapOps.Normalize(heights);

            Assert.AreEqual(0f, heights[1, 1]);
        }

        [Test]
        public void SampleBilinear_InterpolatesBetweenCells()
        {
            var heights = Ramp(5);

            Assert.AreEqual(0f, HeightmapOps.SampleBilinear(heights, 0f, 0.5f), 1e-6f);
            Assert.AreEqual(1f, HeightmapOps.SampleBilinear(heights, 1f, 0.5f), 1e-6f);
            Assert.AreEqual(0.5f, HeightmapOps.SampleBilinear(heights, 0.5f, 0.3f), 1e-6f);
            Assert.AreEqual(0.125f, HeightmapOps.SampleBilinear(heights, 0.125f, 0f), 1e-6f);
            Assert.AreEqual(1f, HeightmapOps.SampleBilinear(heights, 5f, 0f), 1e-6f);
        }

        [Test]
        public void Resample_KeepsTheCornersAndTheShape()
        {
            var resampled = HeightmapOps.Resample(Ramp(5), 9, 17);

            Assert.AreEqual(9, resampled.GetLength(0));
            Assert.AreEqual(17, resampled.GetLength(1));
            Assert.AreEqual(0f, resampled[0, 0], 1e-6f);
            Assert.AreEqual(1f, resampled[8, 16], 1e-6f);
            Assert.AreEqual(0.5f, resampled[4, 8], 1e-6f);
        }

        [Test]
        public void BuildCircleMask_IsOneInsideZeroFarAndEasesBetween()
        {
            var mask = HeightmapOps.BuildCircleMask(101, 101, new Vector2(100f, 100f), new Vector2(50f, 50f), 10f, 20f);

            Assert.AreEqual(1f, mask[50, 50]);
            Assert.AreEqual(1f, mask[50, 58]);
            Assert.AreEqual(0f, mask[50, 90]);
            Assert.AreEqual(0f, mask[0, 0]);
            Assert.That(mask[50, 70], Is.GreaterThan(0f).And.LessThan(1f));
        }

        [Test]
        public void BuildCircleMask_WithoutFalloffHasAHardEdge()
        {
            var mask = HeightmapOps.BuildCircleMask(101, 101, new Vector2(100f, 100f), new Vector2(50f, 50f), 10f, 0f);

            Assert.AreEqual(1f, mask[50, 59]);
            Assert.AreEqual(0f, mask[50, 62]);
        }

        [Test]
        public void Flatten_ChangesOnlyWhereTheMaskIs()
        {
            var heights = Ramp(101);
            var mask = HeightmapOps.BuildCircleMask(101, 101, new Vector2(100f, 100f), new Vector2(50f, 50f), 10f, 0f);

            HeightmapOps.Flatten(heights, mask, 0.5f);

            Assert.AreEqual(0.5f, heights[50, 45], 1e-6f);
            Assert.AreEqual(0.5f, heights[50, 55], 1e-6f);
            Assert.AreEqual(0.9f, heights[50, 90], 1e-6f);
            Assert.AreEqual(0.1f, heights[50, 10], 1e-6f);
        }

        [Test]
        public void Smooth_ReducesTheRoughness()
        {
            var heights = new float[16, 16];
            for (var y = 0; y < 16; y++)
            {
                for (var x = 0; x < 16; x++)
                {
                    heights[y, x] = (x + y) % 2 == 0 ? 0f : 1f;
                }
            }

            HeightmapOps.Smooth(heights, 3);

            Assert.Less(MaxNeighbourDifference(heights), 0.4f);
        }

        [Test]
        public void Smooth_WithAnEmptyMaskChangesNothing()
        {
            var heights = new float[,] { { 0f, 1f, 0f }, { 1f, 0f, 1f }, { 0f, 1f, 0f } };
            var before = HeightmapOps.Clone(heights);

            HeightmapOps.Smooth(heights, 2, new float[3, 3]);

            CollectionAssert.AreEqual(before, heights);
        }

        [Test]
        public void Erode_SoftensSteepSlopesAndKeepsTheMaterial()
        {
            var heights = new float[33, 33];
            for (var y = 0; y < 33; y++)
            {
                for (var x = 0; x < 33; x++)
                {
                    heights[y, x] = x < 16 ? 0.1f : 0.9f;
                }
            }

            var before = Sum(heights);
            var completed = HeightmapOps.Erode(heights, new Vector3(100f, 100f, 100f), 40, 30f);

            Assert.IsTrue(completed);
            Assert.Less(MaxNeighbourDifference(heights), 0.8f);
            Assert.AreEqual(before, Sum(heights), 0.05f);
        }

        [Test]
        public void Erode_CanBeCancelled()
        {
            var heights = Ramp(9);

            Assert.IsFalse(HeightmapOps.Erode(heights, new Vector3(100f, 100f, 100f), 10, 30f, _ => true));
        }

        private static float Sum(float[,] heights)
        {
            var sum = 0f;
            foreach (var value in heights)
            {
                sum += value;
            }

            return sum;
        }
    }
}
