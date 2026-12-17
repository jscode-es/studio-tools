using System;
using UnityEngine;

namespace Studio.Editor.Modules.TerrainToolkit
{
    /// <summary>Builds a relief from layered Perlin noise (fractal Brownian motion). Pure and deterministic for a seed.</summary>
    public static class HeightmapGenerator
    {
        /// <summary>
        /// Generates a square heightmap. Returns null when <paramref name="progress"/> asked to cancel it. The
        /// callback receives the progress (0 to 1) and returns true to cancel.
        /// </summary>
        public static float[,] Generate(NoiseSettings settings, int resolution, Vector2 sizeMeters, Func<float, bool> progress = null)
        {
            var noise = settings.Clamped();
            var random = new System.Random(noise.Seed);
            var offsets = new Vector2[noise.Octaves];
            for (var i = 0; i < offsets.Length; i++)
            {
                offsets[i] = new Vector2(random.Next(0, 10000), random.Next(0, 10000));
            }

            var heights = new float[resolution, resolution];
            var baseFrequency = 1f / noise.FeatureSize;

            for (var y = 0; y < resolution; y++)
            {
                if (progress != null && y % 16 == 0 && progress(y / (float)resolution))
                {
                    return null;
                }

                var z = y / (float)(resolution - 1) * sizeMeters.y;
                for (var x = 0; x < resolution; x++)
                {
                    var worldX = x / (float)(resolution - 1) * sizeMeters.x;
                    var amplitude = 1f;
                    var frequency = baseFrequency;
                    var sum = 0f;
                    var total = 0f;

                    for (var octave = 0; octave < noise.Octaves; octave++)
                    {
                        var value = Mathf.PerlinNoise(worldX * frequency + offsets[octave].x, z * frequency + offsets[octave].y);
                        if (noise.Ridged)
                        {
                            value = 1f - Mathf.Abs(2f * value - 1f);
                            value *= value;
                        }

                        sum += value * amplitude;
                        total += amplitude;
                        amplitude *= noise.Persistence;
                        frequency *= noise.Lacunarity;
                    }

                    heights[y, x] = sum / total;
                }
            }

            HeightmapOps.Normalize(heights);

            for (var y = 0; y < resolution; y++)
            {
                var v = y / (float)(resolution - 1);
                for (var x = 0; x < resolution; x++)
                {
                    var u = x / (float)(resolution - 1);
                    var value = Mathf.Pow(heights[y, x], noise.Power);

                    if (noise.EdgeFalloff > 0f)
                    {
                        var distance = Mathf.Max(Mathf.Abs(2f * u - 1f), Mathf.Abs(2f * v - 1f));
                        var edge = HeightmapOps.SmoothStep((distance - (1f - noise.EdgeFalloff)) / noise.EdgeFalloff);
                        value *= 1f - edge;
                    }

                    heights[y, x] = Mathf.Clamp01(value * noise.HeightScale);
                }
            }

            return heights;
        }
    }
}
