using System;
using System.Collections.Generic;
using UnityEngine;

namespace Studio.Editor.Modules.TerrainToolkit
{
    /// <summary>The numbers of one vegetation rule, without any Unity asset, so the scatter can be tested.</summary>
    public readonly struct VegetationRuleData
    {
        public VegetationRuleData(
            float density,
            float minHeight,
            float maxHeight,
            float heightFalloff,
            float minSlope,
            float maxSlope,
            float slopeFalloff,
            float scaleMin,
            float scaleMax,
            float minDistance,
            float clusterAmount,
            float clusterScale)
        {
            Density = Mathf.Max(0f, density);
            MinHeight = minHeight;
            MaxHeight = Mathf.Max(minHeight, maxHeight);
            HeightFalloff = Mathf.Max(0f, heightFalloff);
            MinSlope = Mathf.Clamp(minSlope, 0f, 90f);
            MaxSlope = Mathf.Clamp(maxSlope, MinSlope, 90f);
            SlopeFalloff = Mathf.Max(0f, slopeFalloff);
            ScaleMin = Mathf.Max(0.01f, scaleMin);
            ScaleMax = Mathf.Max(ScaleMin, scaleMax);
            MinDistance = Mathf.Max(0f, minDistance);
            ClusterAmount = Mathf.Clamp01(clusterAmount);
            ClusterScale = Mathf.Max(0.1f, clusterScale);
        }

        /// <summary>Instances per 1000 square metres on ground that fully matches the rule.</summary>
        public float Density { get; }

        public float MinHeight { get; }

        public float MaxHeight { get; }

        public float HeightFalloff { get; }

        public float MinSlope { get; }

        public float MaxSlope { get; }

        public float SlopeFalloff { get; }

        public float ScaleMin { get; }

        public float ScaleMax { get; }

        /// <summary>Closest two instances of the same rule may be, in metres. 0 allows any distance.</summary>
        public float MinDistance { get; }

        /// <summary>How much noise groups the instances into clumps and clearings (0 spreads them evenly).</summary>
        public float ClusterAmount { get; }

        /// <summary>Size of the clumps in metres.</summary>
        public float ClusterScale { get; }
    }

    /// <summary>One vegetation instance to create. Positions are fractions of the terrain, like Unity's <c>TreeInstance</c>.</summary>
    public readonly struct VegetationPoint
    {
        public VegetationPoint(int rule, float u, float v, float scale, float yawRadians)
        {
            Rule = rule;
            U = u;
            V = v;
            Scale = scale;
            YawRadians = yawRadians;
        }

        public int Rule { get; }

        /// <summary>Position along X, 0 to 1.</summary>
        public float U { get; }

        /// <summary>Position along Z, 0 to 1.</summary>
        public float V { get; }

        public float Scale { get; }

        public float YawRadians { get; }
    }

    /// <summary>
    /// Works out where vegetation goes from the relief: height and slope bands (with soft edges), a density per
    /// area, an optional clumping noise and a minimum distance between instances of the same rule. The result is the
    /// same for the same seed. Pure maths, so it can be tested without a terrain.
    /// </summary>
    public static class VegetationScatter
    {
        public const int HardMaxInstances = 200_000;

        /// <summary>Expected number of candidate positions for a rule over a terrain, before the rule filters them.</summary>
        public static int CandidateCount(Vector3 size, float densityPer1000SquareMetres)
        {
            var area = Mathf.Max(0f, size.x) * Mathf.Max(0f, size.z);
            var count = area / 1000f * Mathf.Max(0f, densityPer1000SquareMetres);
            return (int)Mathf.Min(count, HardMaxInstances * 4f);
        }

        /// <summary>
        /// Returns the instances. Stops at <paramref name="maxInstances"/>, and returns null if <paramref name="progress"/>
        /// asked to cancel. Rules earlier in the list get their instances first, so they win when the limit is reached.
        /// </summary>
        public static List<VegetationPoint> Generate(
            float[,] heights,
            Vector3 size,
            IReadOnlyList<VegetationRuleData> rules,
            int seed,
            int maxInstances,
            Func<float, bool> progress = null)
        {
            if (heights == null)
            {
                throw new ArgumentNullException(nameof(heights));
            }

            if (rules == null)
            {
                throw new ArgumentNullException(nameof(rules));
            }

            var result = new List<VegetationPoint>();
            var limit = Mathf.Clamp(maxInstances, 0, HardMaxInstances);
            if (heights.GetLength(0) < 2 || heights.GetLength(1) < 2 || size.x <= 0f || size.y <= 0f || size.z <= 0f || limit == 0)
            {
                return result;
            }

            var random = new System.Random(seed);
            var noiseOffset = new Vector2(random.Next(0, 10000), random.Next(0, 10000));

            for (var i = 0; i < rules.Count; i++)
            {
                var rule = rules[i];
                var candidates = CandidateCount(size, rule.Density);
                var taken = rule.MinDistance > 0f ? new Dictionary<long, List<Vector2>>() : null;

                for (var c = 0; c < candidates; c++)
                {
                    if (result.Count >= limit)
                    {
                        return result;
                    }

                    if (progress != null && c % 2048 == 0 && progress((i + c / (float)Mathf.Max(1, candidates)) / rules.Count))
                    {
                        return null;
                    }

                    var u = (float)random.NextDouble();
                    var v = (float)random.NextDouble();
                    var chance = Chance(heights, size, rule, u, v, noiseOffset, i);
                    var roll = (float)random.NextDouble();
                    var scale = Mathf.Lerp(rule.ScaleMin, rule.ScaleMax, (float)random.NextDouble());
                    var yaw = (float)(random.NextDouble() * Math.PI * 2.0);

                    if (roll >= chance)
                    {
                        continue;
                    }

                    var metres = new Vector2(u * size.x, v * size.z);
                    if (taken != null && !TryTake(taken, metres, rule.MinDistance))
                    {
                        continue;
                    }

                    result.Add(new VegetationPoint(i, u, v, scale, yaw));
                }
            }

            return result;
        }

        /// <summary>Chance, 0 to 1, that a candidate at (u, v) becomes an instance.</summary>
        public static float Chance(float[,] heights, Vector3 size, VegetationRuleData rule, float u, float v, Vector2 noiseOffset, int ruleIndex)
        {
            var height = HeightmapOps.SampleBilinear(heights, u, v) * size.y;
            var slope = SplatCalculator.SlopeDegrees(heights, size, u, v);
            var chance = SplatCalculator.Band(height, rule.MinHeight, rule.MaxHeight, rule.HeightFalloff)
                         * SplatCalculator.Band(slope, rule.MinSlope, rule.MaxSlope, rule.SlopeFalloff);

            if (chance > 0f && rule.ClusterAmount > 0f)
            {
                var noise = Mathf.PerlinNoise(u * size.x / rule.ClusterScale + noiseOffset.x + ruleIndex * 17f, v * size.z / rule.ClusterScale + noiseOffset.y);
                chance *= Mathf.Lerp(1f, noise, rule.ClusterAmount);
            }

            return chance;
        }

        // A grid whose cell is the minimum distance: only the 3 x 3 cells around a point can hold a neighbour that is too close.
        private static bool TryTake(Dictionary<long, List<Vector2>> taken, Vector2 point, float minDistance)
        {
            var cx = (int)(point.x / minDistance);
            var cy = (int)(point.y / minDistance);
            var limit = minDistance * minDistance;

            for (var dy = -1; dy <= 1; dy++)
            {
                for (var dx = -1; dx <= 1; dx++)
                {
                    if (taken.TryGetValue(Key(cx + dx, cy + dy), out var list))
                    {
                        foreach (var other in list)
                        {
                            if ((other - point).sqrMagnitude < limit)
                            {
                                return false;
                            }
                        }
                    }
                }
            }

            var key = Key(cx, cy);
            if (!taken.TryGetValue(key, out var cell))
            {
                cell = new List<Vector2>();
                taken[key] = cell;
            }

            cell.Add(point);
            return true;
        }

        private static long Key(int x, int y)
        {
            return ((long)x << 32) ^ (uint)y;
        }
    }
}
