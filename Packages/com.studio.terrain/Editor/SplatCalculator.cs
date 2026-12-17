using System;
using System.Collections.Generic;
using UnityEngine;

namespace Studio.Editor.Modules.TerrainToolkit
{
    /// <summary>One paint rule without any Unity object, so it can be calculated and tested. Heights are metres, slopes degrees.</summary>
    public readonly struct PaintRuleData
    {
        public PaintRuleData(float minHeight, float maxHeight, float heightFalloff, float minSlope, float maxSlope, float slopeFalloff, float noiseAmount, float noiseScale)
        {
            MinHeight = minHeight;
            MaxHeight = maxHeight;
            HeightFalloff = heightFalloff;
            MinSlope = minSlope;
            MaxSlope = maxSlope;
            SlopeFalloff = slopeFalloff;
            NoiseAmount = noiseAmount;
            NoiseScale = noiseScale;
        }

        public float MinHeight { get; }

        public float MaxHeight { get; }

        public float HeightFalloff { get; }

        public float MinSlope { get; }

        public float MaxSlope { get; }

        public float SlopeFalloff { get; }

        public float NoiseAmount { get; }

        public float NoiseScale { get; }
    }

    /// <summary>
    /// Works out how much of every terrain layer each point gets, from its height and slope. The first rule is the
    /// base and covers everything; each later rule is painted over the ones before it, so the order is the priority.
    /// The weights of a point always add up to 1.
    /// </summary>
    public static class SplatCalculator
    {
        /// <summary>1 inside [min, max], easing to 0 over <paramref name="falloff"/> outside it. A falloff of 0 is a hard edge.</summary>
        public static float Band(float value, float min, float max, float falloff)
        {
            if (value >= min && value <= max)
            {
                return 1f;
            }

            if (falloff <= 0f)
            {
                return 0f;
            }

            var outside = value < min ? min - value : value - max;
            return HeightmapOps.SmoothStep(1f - outside / falloff);
        }

        /// <summary>Slope in degrees at a position given as fractions of the terrain (u along X, v along Z).</summary>
        public static float SlopeDegrees(float[,] heights, Vector3 size, float u, float v)
        {
            var rows = heights.GetLength(0);
            var columns = heights.GetLength(1);
            var du = 1f / (columns - 1);
            var dv = 1f / (rows - 1);

            var u0 = Mathf.Max(0f, u - du);
            var u1 = Mathf.Min(1f, u + du);
            var v0 = Mathf.Max(0f, v - dv);
            var v1 = Mathf.Min(1f, v + dv);

            var slopeX = (HeightmapOps.SampleBilinear(heights, u1, v) - HeightmapOps.SampleBilinear(heights, u0, v)) * size.y / ((u1 - u0) * size.x);
            var slopeZ = (HeightmapOps.SampleBilinear(heights, u, v1) - HeightmapOps.SampleBilinear(heights, u, v0)) * size.y / ((v1 - v0) * size.z);
            return Mathf.Atan(Mathf.Sqrt(slopeX * slopeX + slopeZ * slopeZ)) * Mathf.Rad2Deg;
        }

        /// <summary>
        /// The alphamap, as <c>[row, column, layer]</c> like Unity's <c>SetAlphamaps</c>. Returns null when
        /// <paramref name="progress"/> asked to cancel.
        /// </summary>
        public static float[,,] Compute(float[,] heights, Vector3 size, int alphamapResolution, IReadOnlyList<PaintRuleData> rules, int seed, Func<float, bool> progress = null)
        {
            var count = rules.Count;
            var map = new float[alphamapResolution, alphamapResolution, count];
            var random = new System.Random(seed);
            var noiseOffset = new Vector2(random.Next(0, 10000), random.Next(0, 10000));

            for (var y = 0; y < alphamapResolution; y++)
            {
                if (progress != null && y % 16 == 0 && progress(y / (float)alphamapResolution))
                {
                    return null;
                }

                var v = y / (float)(alphamapResolution - 1);
                for (var x = 0; x < alphamapResolution; x++)
                {
                    var u = x / (float)(alphamapResolution - 1);
                    var height = HeightmapOps.SampleBilinear(heights, u, v) * size.y;
                    var slope = SlopeDegrees(heights, size, u, v);

                    map[y, x, 0] = 1f;
                    for (var i = 1; i < count; i++)
                    {
                        var rule = rules[i];
                        var weight = Band(height, rule.MinHeight, rule.MaxHeight, rule.HeightFalloff)
                                     * Band(slope, rule.MinSlope, rule.MaxSlope, rule.SlopeFalloff);

                        if (weight > 0f && rule.NoiseAmount > 0f)
                        {
                            var scale = Mathf.Max(0.1f, rule.NoiseScale);
                            var noise = Mathf.PerlinNoise(u * size.x / scale + noiseOffset.x + i * 31f, v * size.z / scale + noiseOffset.y);
                            weight *= Mathf.Lerp(1f, noise, Mathf.Clamp01(rule.NoiseAmount));
                        }

                        for (var j = 0; j < i; j++)
                        {
                            map[y, x, j] *= 1f - weight;
                        }

                        map[y, x, i] = weight;
                    }
                }
            }

            return map;
        }
    }
}
