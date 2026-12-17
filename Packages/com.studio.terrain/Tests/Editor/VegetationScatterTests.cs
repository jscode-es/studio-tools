using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Studio.Editor.Modules.TerrainToolkit.Tests
{
    public sealed class VegetationScatterTests
    {
        private static readonly Vector3 Size = new Vector3(200f, 100f, 200f);

        private static float[,] Flat(float height)
        {
            var heights = new float[33, 33];
            for (var y = 0; y < 33; y++)
            {
                for (var x = 0; x < 33; x++)
                {
                    heights[y, x] = height;
                }
            }

            return heights;
        }

        // Low ground on the left (u < 0.5) and a steep wall on the right.
        private static float[,] LowThenCliff()
        {
            var heights = new float[33, 33];
            for (var y = 0; y < 33; y++)
            {
                for (var x = 0; x < 33; x++)
                {
                    var u = x / 32f;
                    heights[y, x] = u < 0.5f ? 0.1f : 0.1f + (u - 0.5f) * 1.6f;
                }
            }

            return heights;
        }

        private static VegetationRuleData Rule(
            float density = 50f,
            float minHeight = 0f,
            float maxHeight = 10000f,
            float heightFalloff = 0f,
            float minSlope = 0f,
            float maxSlope = 90f,
            float slopeFalloff = 0f,
            float minDistance = 0f,
            float clusterAmount = 0f)
        {
            return new VegetationRuleData(density, minHeight, maxHeight, heightFalloff, minSlope, maxSlope, slopeFalloff, 0.8f, 1.2f, minDistance, clusterAmount, 40f);
        }

        private static List<VegetationPoint> Run(float[,] heights, int seed, params VegetationRuleData[] rules)
        {
            return VegetationScatter.Generate(heights, Size, rules, seed, 100000);
        }

        [Test]
        public void CandidateCount_FollowsAreaAndDensity()
        {
            Assert.AreEqual(400, VegetationScatter.CandidateCount(new Vector3(200f, 10f, 200f), 10f));
            Assert.AreEqual(0, VegetationScatter.CandidateCount(new Vector3(200f, 10f, 200f), 0f));
            Assert.AreEqual(0, VegetationScatter.CandidateCount(new Vector3(0f, 10f, 200f), 10f));
        }

        [Test]
        public void Generate_PlacesAboutTheRequestedDensityOnOpenGround()
        {
            var points = Run(Flat(0.2f), 1, Rule(density: 20f));

            // 200 x 200 m is 40 thousand m2: 800 candidates, all accepted on open ground.
            Assert.AreEqual(800, points.Count);
        }

        [Test]
        public void Generate_GivesTheSameResultForTheSameSeed()
        {
            var first = Run(Flat(0.2f), 5, Rule(clusterAmount: 0.6f));
            var second = Run(Flat(0.2f), 5, Rule(clusterAmount: 0.6f));

            Assert.AreEqual(first.Count, second.Count);
            for (var i = 0; i < first.Count; i++)
            {
                Assert.AreEqual(first[i].U, second[i].U, 0f);
                Assert.AreEqual(first[i].V, second[i].V, 0f);
                Assert.AreEqual(first[i].Scale, second[i].Scale, 0f);
            }
        }

        [Test]
        public void Generate_KeepsEveryInstanceInsideTheTerrain()
        {
            var points = Run(Flat(0.2f), 3, Rule());

            Assert.Greater(points.Count, 0);
            foreach (var point in points)
            {
                Assert.GreaterOrEqual(point.U, 0f);
                Assert.Less(point.U, 1f);
                Assert.GreaterOrEqual(point.V, 0f);
                Assert.Less(point.V, 1f);
            }
        }

        [Test]
        public void Generate_RespectsTheHeightBand()
        {
            // The ground is 20 m high.
            Assert.AreEqual(0, Run(Flat(0.2f), 1, Rule(minHeight: 50f, maxHeight: 100f)).Count);
            Assert.Greater(Run(Flat(0.2f), 1, Rule(minHeight: 10f, maxHeight: 30f)).Count, 0);
        }

        [Test]
        public void Generate_KeepsInstancesOffGroundThatIsTooSteep()
        {
            var points = Run(LowThenCliff(), 2, Rule(maxSlope: 20f));

            Assert.Greater(points.Count, 0);
            foreach (var point in points)
            {
                // The wall starts at the middle; allow the border cells that blend into it.
                Assert.Less(point.U, 0.55f);
            }
        }

        [Test]
        public void Generate_AllowsOnlyTheSteepGroundWhenAskedFor()
        {
            var points = Run(LowThenCliff(), 2, Rule(minSlope: 30f));

            Assert.Greater(points.Count, 0);
            foreach (var point in points)
            {
                Assert.Greater(point.U, 0.45f);
            }
        }

        [Test]
        public void Generate_KeepsTheMinimumDistance()
        {
            var points = Run(Flat(0.2f), 4, Rule(density: 60f, minDistance: 6f));

            Assert.Greater(points.Count, 1);
            var closest = float.MaxValue;
            for (var i = 0; i < points.Count; i++)
            {
                for (var j = i + 1; j < points.Count; j++)
                {
                    var a = new Vector2(points[i].U * Size.x, points[i].V * Size.z);
                    var b = new Vector2(points[j].U * Size.x, points[j].V * Size.z);
                    closest = Mathf.Min(closest, Vector2.Distance(a, b));
                }
            }

            Assert.GreaterOrEqual(closest, 6f - 0.001f);
        }

        [Test]
        public void Generate_ClustersLeaveEmptyGround()
        {
            var even = Run(Flat(0.2f), 6, Rule(density: 30f, clusterAmount: 0f));
            var clumped = Run(Flat(0.2f), 6, Rule(density: 30f, clusterAmount: 1f));

            Assert.Less(clumped.Count, even.Count);
        }

        [Test]
        public void Generate_StopsAtTheInstanceLimit()
        {
            var points = VegetationScatter.Generate(Flat(0.2f), Size, new[] { Rule(density: 100f) }, 1, 150);

            Assert.AreEqual(150, points.Count);
        }

        [Test]
        public void Generate_GivesTheEarlierRulesTheirInstancesFirst()
        {
            var points = VegetationScatter.Generate(Flat(0.2f), Size, new[] { Rule(density: 20f), Rule(density: 20f) }, 1, 800);

            Assert.AreEqual(800, points.Count);
            foreach (var point in points)
            {
                Assert.AreEqual(0, point.Rule);
            }
        }

        [Test]
        public void Generate_RecordsWhichRuleMadeEachInstance()
        {
            var points = Run(Flat(0.2f), 8, Rule(density: 10f), Rule(density: 10f));

            var counts = new int[2];
            foreach (var point in points)
            {
                counts[point.Rule]++;
            }

            Assert.AreEqual(400, counts[0]);
            Assert.AreEqual(400, counts[1]);
        }

        [Test]
        public void Generate_ScalesStayInsideTheRange()
        {
            var points = Run(Flat(0.2f), 9, Rule());

            foreach (var point in points)
            {
                Assert.GreaterOrEqual(point.Scale, 0.8f - 0.0001f);
                Assert.LessOrEqual(point.Scale, 1.2f + 0.0001f);
            }
        }

        [Test]
        public void Generate_ReturnsNullWhenCancelled()
        {
            var points = VegetationScatter.Generate(Flat(0.2f), Size, new[] { Rule(density: 100f) }, 1, 100000, progress => true);

            Assert.IsNull(points);
        }

        [Test]
        public void Generate_ReturnsNothingWithoutRulesOrRoom()
        {
            Assert.AreEqual(0, Run(Flat(0.2f), 1).Count);
            Assert.AreEqual(0, VegetationScatter.Generate(Flat(0.2f), Size, new[] { Rule() }, 1, 0).Count);
        }

        [Test]
        public void Rule_FixesSwappedLimits()
        {
            var rule = new VegetationRuleData(5f, 100f, 10f, -3f, 80f, 20f, -1f, 2f, 1f, -4f, 3f, 0f);

            Assert.AreEqual(100f, rule.MaxHeight, 0.0001f);
            Assert.AreEqual(0f, rule.HeightFalloff, 0.0001f);
            Assert.AreEqual(80f, rule.MaxSlope, 0.0001f);
            Assert.AreEqual(2f, rule.ScaleMax, 0.0001f);
            Assert.AreEqual(0f, rule.MinDistance, 0.0001f);
            Assert.AreEqual(1f, rule.ClusterAmount, 0.0001f);
            Assert.GreaterOrEqual(rule.ClusterScale, 0.1f);
        }
    }
}
