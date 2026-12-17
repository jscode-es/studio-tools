using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Studio.Editor.Modules.TerrainToolkit.Tests
{
    public sealed class CatmullRomPathTests
    {
        [Test]
        public void Sample_PassesThroughTheEndpoints()
        {
            var points = new List<Vector2> { new Vector2(0f, 0f), new Vector2(10f, 5f), new Vector2(20f, 0f) };

            var samples = CatmullRomPath.Sample(points, 1f);

            Assert.AreEqual(points[0], samples[0]);
            Assert.AreEqual(points[2], samples[samples.Count - 1]);
            Assert.Contains(points[1], samples);
        }

        [Test]
        public void Sample_TwoPointsMakeAStraightLineThatAdvancesEveryStep()
        {
            var samples = CatmullRomPath.Sample(new List<Vector2> { Vector2.zero, new Vector2(10f, 0f) }, 1f);

            Assert.AreEqual(11, samples.Count);
            Assert.AreEqual(0f, samples[0].x);
            Assert.AreEqual(10f, samples[samples.Count - 1].x);
            for (var i = 0; i < samples.Count; i++)
            {
                Assert.AreEqual(0f, samples[i].y, 1e-4f);
                if (i > 0)
                {
                    Assert.Greater(samples[i].x, samples[i - 1].x);
                }
            }
        }

        [Test]
        public void Sample_HandlesTinyInputs()
        {
            Assert.AreEqual(0, CatmullRomPath.Sample(null, 1f).Count);
            Assert.AreEqual(1, CatmullRomPath.Sample(new List<Vector2> { Vector2.one }, 1f).Count);
        }
    }

    public sealed class PathCarverTests
    {
        private static float[,] RampAlongX(int resolution)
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

        [Test]
        public void Carve_LevelsTheStripAndLeavesTheRestAlone()
        {
            var heights = RampAlongX(101);
            var points = new List<Vector2> { new Vector2(50f, 10f), new Vector2(50f, 90f) };

            var changed = PathCarver.Carve(heights, new Vector3(100f, 100f, 100f), points, 10f, 10f, 5);

            Assert.Greater(changed, 0);
            Assert.AreEqual(0.5f, heights[50, 54], 1e-3f);
            Assert.AreEqual(0.5f, heights[50, 46], 1e-3f);
            Assert.AreEqual(0.8f, heights[50, 80], 1e-6f);
            Assert.AreEqual(0.2f, heights[50, 20], 1e-6f);
            Assert.AreEqual(0.7f, heights[0, 70], 1e-6f);
        }

        [Test]
        public void Carve_BlendsGraduallyAtTheEdge()
        {
            var heights = RampAlongX(101);

            PathCarver.Carve(heights, new Vector3(100f, 100f, 100f), new List<Vector2> { new Vector2(50f, 10f), new Vector2(50f, 90f) }, 10f, 10f, 5);

            var inside = Mathf.Abs(heights[50, 54] - 0.5f);
            var edge = Mathf.Abs(heights[50, 60] - 0.5f);
            var untouched = Mathf.Abs(heights[50, 70] - 0.5f);
            Assert.Less(inside, edge);
            Assert.Less(edge, untouched);
        }

        [Test]
        public void Carve_NeedsTwoPoints()
        {
            var heights = RampAlongX(33);

            Assert.AreEqual(0, PathCarver.Carve(heights, new Vector3(100f, 100f, 100f), new List<Vector2> { new Vector2(50f, 50f) }, 5f, 5f, 2));
        }

        [Test]
        public void Average_KeepsTheEndsAndSmoothsTheMiddle()
        {
            var result = PathCarver.Average(new[] { 0f, 10f, 0f, 10f, 0f }, 1);

            Assert.AreEqual(0f, result[0]);
            Assert.AreEqual(0f, result[4]);
            Assert.AreEqual(10f / 3f, result[1], 1e-4f);
            Assert.AreEqual(20f / 3f, result[2], 1e-4f);
            Assert.AreEqual(10f / 3f, result[3], 1e-4f);
        }
    }

    public sealed class SplatCalculatorTests
    {
        private static PaintRuleData Base() => new PaintRuleData(0f, 10000f, 0f, 0f, 90f, 0f, 0f, 30f);

        private static float[,] Constant(int resolution, float value)
        {
            var heights = new float[resolution, resolution];
            for (var y = 0; y < resolution; y++)
            {
                for (var x = 0; x < resolution; x++)
                {
                    heights[y, x] = value;
                }
            }

            return heights;
        }

        [Test]
        public void Band_IsOneInsideAndFadesOutside()
        {
            Assert.AreEqual(1f, SplatCalculator.Band(5f, 0f, 10f, 5f));
            Assert.AreEqual(1f, SplatCalculator.Band(10f, 0f, 10f, 5f));
            Assert.AreEqual(0f, SplatCalculator.Band(11f, 0f, 10f, 0f));
            Assert.AreEqual(0.5f, SplatCalculator.Band(12.5f, 0f, 10f, 5f), 1e-5f);
            Assert.AreEqual(0f, SplatCalculator.Band(20f, 0f, 10f, 5f));
            Assert.AreEqual(0.5f, SplatCalculator.Band(-2.5f, 0f, 10f, 5f), 1e-5f);
        }

        [Test]
        public void SlopeDegrees_OfAPlaneThatRisesOneMetrePerMetreIs45()
        {
            var heights = new float[33, 33];
            for (var y = 0; y < 33; y++)
            {
                for (var x = 0; x < 33; x++)
                {
                    heights[y, x] = x / 32f;
                }
            }

            Assert.AreEqual(45f, SplatCalculator.SlopeDegrees(heights, new Vector3(100f, 100f, 100f), 0.5f, 0.5f), 0.5f);
            Assert.AreEqual(45f, SplatCalculator.SlopeDegrees(heights, new Vector3(100f, 100f, 100f), 0f, 0f), 0.5f);
        }

        [Test]
        public void Compute_FlatLowGroundOnlyGetsTheBaseLayer()
        {
            var rules = new List<PaintRuleData>
            {
                Base(),
                new PaintRuleData(80f, 10000f, 0f, 0f, 90f, 0f, 0f, 30f),
                new PaintRuleData(0f, 10000f, 0f, 30f, 90f, 0f, 0f, 30f),
            };

            var map = SplatCalculator.Compute(Constant(33, 0.1f), new Vector3(100f, 100f, 100f), 16, rules, 1);

            Assert.AreEqual(1f, map[8, 8, 0], 1e-5f);
            Assert.AreEqual(0f, map[8, 8, 1], 1e-5f);
            Assert.AreEqual(0f, map[8, 8, 2], 1e-5f);
        }

        [Test]
        public void Compute_HighGroundGetsTheHeightRule()
        {
            var rules = new List<PaintRuleData> { Base(), new PaintRuleData(80f, 10000f, 0f, 0f, 90f, 0f, 0f, 30f) };

            var map = SplatCalculator.Compute(Constant(33, 0.9f), new Vector3(100f, 100f, 100f), 16, rules, 1);

            Assert.AreEqual(0f, map[3, 3, 0], 1e-5f);
            Assert.AreEqual(1f, map[3, 3, 1], 1e-5f);
        }

        [Test]
        public void Compute_SteepGroundGetsTheSlopeRule()
        {
            var heights = new float[33, 33];
            for (var y = 0; y < 33; y++)
            {
                for (var x = 0; x < 33; x++)
                {
                    heights[y, x] = x / 32f;
                }
            }

            var rules = new List<PaintRuleData> { Base(), new PaintRuleData(0f, 10000f, 0f, 30f, 90f, 0f, 0f, 30f) };

            var map = SplatCalculator.Compute(heights, new Vector3(100f, 100f, 100f), 16, rules, 1);

            Assert.AreEqual(1f, map[8, 8, 1], 1e-5f);
        }

        [Test]
        public void Compute_LaterRulesWinAndTheWeightsAddUpToOne()
        {
            var rules = new List<PaintRuleData>
            {
                Base(),
                new PaintRuleData(0f, 10000f, 0f, 0f, 90f, 0f, 0.5f, 10f),
                new PaintRuleData(10f, 60f, 20f, 0f, 90f, 0f, 0.5f, 10f),
            };
            var heights = new float[33, 33];
            for (var y = 0; y < 33; y++)
            {
                for (var x = 0; x < 33; x++)
                {
                    heights[y, x] = Mathf.PerlinNoise(x * 0.2f, y * 0.2f);
                }
            }

            var map = SplatCalculator.Compute(heights, new Vector3(200f, 100f, 200f), 24, rules, 7);

            for (var y = 0; y < 24; y++)
            {
                for (var x = 0; x < 24; x++)
                {
                    var sum = map[y, x, 0] + map[y, x, 1] + map[y, x, 2];
                    Assert.AreEqual(1f, sum, 1e-4f);
                }
            }
        }

        [Test]
        public void Compute_IsRepeatableForASeedAndCanBeCancelled()
        {
            var rules = new List<PaintRuleData> { Base(), new PaintRuleData(0f, 10000f, 0f, 0f, 90f, 0f, 0.8f, 10f) };
            var heights = Constant(33, 0.3f);
            var size = new Vector3(100f, 100f, 100f);

            var first = SplatCalculator.Compute(heights, size, 16, rules, 5);
            var second = SplatCalculator.Compute(heights, size, 16, rules, 5);

            CollectionAssert.AreEqual(first, second);
            Assert.IsNull(SplatCalculator.Compute(heights, size, 16, rules, 5, _ => true));
        }
    }

    public sealed class TerrainPaintRulesTests
    {
        private TerrainPaintRules _rules;

        [SetUp]
        public void SetUp()
        {
            _rules = ScriptableObject.CreateInstance<TerrainPaintRules>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_rules);
        }

        [Test]
        public void ResetToDefaults_MakesAGrassBaseWithSandSnowAndRock()
        {
            _rules.ResetToDefaults();

            Assert.AreEqual(4, _rules.Rules.Count);
            StringAssert.Contains("base", _rules.Rules[0].Name);
            Assert.AreEqual(4, _rules.ToData().Count);
            Assert.AreEqual(4, _rules.GetLayers().Length);
        }

        [Test]
        public void FindProblems_ReportsNoRulesAndMissingLayers()
        {
            Assert.AreEqual(1, _rules.FindProblems().Count);

            _rules.ResetToDefaults();
            var problems = _rules.FindProblems();

            Assert.AreEqual(4, problems.Count);
            StringAssert.Contains("Terrain Layer", problems[0]);
        }

        [Test]
        public void FindProblems_ReportsRangesThatAreBackwards()
        {
            var layer = new TerrainLayer();
            try
            {
                _rules.Rules.Add(new PaintRule { Name = "Backwards", Layer = layer, MinHeight = 50f, MaxHeight = 10f, MinSlope = 40f, MaxSlope = 20f });

                var problems = _rules.FindProblems();

                Assert.AreEqual(2, problems.Count);
            }
            finally
            {
                Object.DestroyImmediate(layer);
            }
        }

        [Test]
        public void FindProblems_IsEmptyForAValidSetup()
        {
            var layer = new TerrainLayer();
            try
            {
                _rules.Rules.Add(new PaintRule { Name = "Base", Layer = layer });

                Assert.AreEqual(0, _rules.FindProblems().Count);
            }
            finally
            {
                Object.DestroyImmediate(layer);
            }
        }
    }
}
