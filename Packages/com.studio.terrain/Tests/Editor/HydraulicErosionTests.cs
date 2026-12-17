using NUnit.Framework;
using UnityEngine;

namespace Studio.Editor.Modules.TerrainToolkit.Tests
{
    public sealed class HydraulicErosionTests
    {
        private static readonly Vector3 Size = new Vector3(256f, 100f, 256f);

        // A hill with some noise, away from 0 and 1 so that clamping never matters.
        private static float[,] Hill(int resolution)
        {
            var heights = new float[resolution, resolution];
            for (var y = 0; y < resolution; y++)
            {
                for (var x = 0; x < resolution; x++)
                {
                    var u = x / (float)(resolution - 1) - 0.5f;
                    var v = y / (float)(resolution - 1) - 0.5f;
                    var cone = Mathf.Max(0f, 0.4f - Mathf.Sqrt(u * u + v * v));
                    heights[y, x] = 0.3f + cone + Mathf.PerlinNoise(x * 0.15f, y * 0.15f) * 0.05f;
                }
            }

            return heights;
        }

        private static double Sum(float[,] heights)
        {
            double total = 0.0;
            foreach (var value in heights)
            {
                total += value;
            }

            return total;
        }

        private static bool SameHeights(float[,] a, float[,] b)
        {
            for (var y = 0; y < a.GetLength(0); y++)
            {
                for (var x = 0; x < a.GetLength(1); x++)
                {
                    if (a[y, x] != b[y, x])
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        [Test]
        public void Run_ChangesTheTerrain()
        {
            var heights = Hill(65);
            var before = HeightmapOps.Clone(heights);

            var completed = HydraulicErosion.Run(heights, Size, new HydraulicErosionSettings(2000, 7));

            Assert.IsTrue(completed);
            Assert.IsFalse(SameHeights(before, heights));
        }

        [Test]
        public void Run_GivesTheSameResultForTheSameSeed()
        {
            var first = Hill(65);
            var second = Hill(65);

            HydraulicErosion.Run(first, Size, new HydraulicErosionSettings(1500, 42));
            HydraulicErosion.Run(second, Size, new HydraulicErosionSettings(1500, 42));

            Assert.IsTrue(SameHeights(first, second));
        }

        [Test]
        public void Run_GivesADifferentResultForAnotherSeed()
        {
            var first = Hill(65);
            var second = Hill(65);

            HydraulicErosion.Run(first, Size, new HydraulicErosionSettings(1500, 1));
            HydraulicErosion.Run(second, Size, new HydraulicErosionSettings(1500, 2));

            Assert.IsFalse(SameHeights(first, second));
        }

        [Test]
        public void Run_NeverCreatesMaterial()
        {
            var heights = Hill(65);
            var before = Sum(heights);

            HydraulicErosion.Run(heights, Size, new HydraulicErosionSettings(3000, 5));

            // Sediment that leaves the terrain is lost, so the total can only stay or go down.
            Assert.LessOrEqual(Sum(heights), before + 0.01);
        }

        [Test]
        public void Run_KeepsEveryHeightBetweenZeroAndOne()
        {
            var heights = Hill(65);

            HydraulicErosion.Run(heights, Size, new HydraulicErosionSettings(3000, 9, capacity: 20f, erodeSpeed: 1f));

            foreach (var value in heights)
            {
                Assert.GreaterOrEqual(value, 0f);
                Assert.LessOrEqual(value, 1f);
                Assert.IsFalse(float.IsNaN(value));
            }
        }

        [Test]
        public void Run_LowersTheTopOfTheHill()
        {
            var heights = Hill(65);
            HeightmapOps.MinMax(heights, out _, out var maxBefore);

            HydraulicErosion.Run(heights, Size, new HydraulicErosionSettings(20000, 3));

            HeightmapOps.MinMax(heights, out _, out var maxAfter);
            Assert.Less(maxAfter, maxBefore);
        }

        [Test]
        public void Run_LeavesAFlatTerrainFlat()
        {
            var heights = new float[33, 33];
            for (var y = 0; y < 33; y++)
            {
                for (var x = 0; x < 33; x++)
                {
                    heights[y, x] = 0.5f;
                }
            }

            HydraulicErosion.Run(heights, Size, new HydraulicErosionSettings(500, 1));

            foreach (var value in heights)
            {
                Assert.AreEqual(0.5f, value, 0.0001f);
            }
        }

        [Test]
        public void Run_StopsWhenCancelled()
        {
            var heights = Hill(65);

            var completed = HydraulicErosion.Run(heights, Size, new HydraulicErosionSettings(5000, 1), progress => true);

            Assert.IsFalse(completed);
        }

        [Test]
        public void Run_IgnoresATerrainThatIsTooSmall()
        {
            var heights = new float[2, 2] { { 0.1f, 0.9f }, { 0.4f, 0.6f } };

            Assert.IsTrue(HydraulicErosion.Run(heights, Size, new HydraulicErosionSettings(100, 1)));
            Assert.AreEqual(0.1f, heights[0, 0], 0.0001f);
        }

        [Test]
        public void Settings_ClampTheirValues()
        {
            var settings = new HydraulicErosionSettings(-5, 1, inertia: 3f, capacity: -1f, erodeSpeed: 2f, maxSteps: 5000, brushRadius: 99);

            Assert.AreEqual(1, settings.Droplets);
            Assert.AreEqual(1f, settings.Inertia, 0.0001f);
            Assert.GreaterOrEqual(settings.Capacity, 0.1f);
            Assert.AreEqual(1f, settings.ErodeSpeed, 0.0001f);
            Assert.AreEqual(200, settings.MaxSteps);
            Assert.AreEqual(6, settings.BrushRadius);
            Assert.AreEqual(HydraulicErosionSettings.MaxDroplets, new HydraulicErosionSettings(int.MaxValue, 1).Droplets);
        }
    }
}
