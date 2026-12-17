using System;
using System.Collections.Generic;
using UnityEngine;

namespace Studio.Editor.Modules.TerrainToolkit
{
    /// <summary>
    /// Flattens a strip of terrain along a path, like a road or a trail. The strip follows the ground (its height is
    /// the terrain's own height along the path, smoothed so slopes are gentle) and blends into the sides.
    /// </summary>
    public static class PathCarver
    {
        /// <summary>
        /// Carves the path into the heightmap. The control points are terrain metres (x, z). <paramref name="smoothing"/>
        /// is how many neighbours on each side are averaged when levelling the road. Returns how many cells changed.
        /// </summary>
        public static int Carve(float[,] heights, Vector3 size, IReadOnlyList<Vector2> controlPoints, float width, float falloff, int smoothing)
        {
            var rows = heights.GetLength(0);
            var columns = heights.GetLength(1);
            var cellX = size.x / (columns - 1);
            var cellZ = size.z / (rows - 1);

            var samples = CatmullRomPath.Sample(controlPoints, Mathf.Min(cellX, cellZ));
            if (samples.Count < 2)
            {
                return 0;
            }

            var sampleHeights = new float[samples.Count];
            for (var i = 0; i < samples.Count; i++)
            {
                sampleHeights[i] = HeightmapOps.SampleBilinear(heights, samples[i].x / size.x, samples[i].y / size.z);
            }

            sampleHeights = Average(sampleHeights, Math.Max(0, smoothing));

            var halfWidth = Mathf.Max(0.01f, width * 0.5f);
            var reach = halfWidth + Mathf.Max(0f, falloff);
            var bestDistance = new float[rows, columns];
            var bestHeight = new float[rows, columns];
            for (var y = 0; y < rows; y++)
            {
                for (var x = 0; x < columns; x++)
                {
                    bestDistance[y, x] = float.MaxValue;
                }
            }

            for (var i = 0; i < samples.Count; i++)
            {
                var point = samples[i];
                var x0 = Mathf.Max(0, Mathf.FloorToInt((point.x - reach) / cellX));
                var x1 = Mathf.Min(columns - 1, Mathf.CeilToInt((point.x + reach) / cellX));
                var y0 = Mathf.Max(0, Mathf.FloorToInt((point.y - reach) / cellZ));
                var y1 = Mathf.Min(rows - 1, Mathf.CeilToInt((point.y + reach) / cellZ));

                for (var y = y0; y <= y1; y++)
                {
                    var dz = y * cellZ - point.y;
                    for (var x = x0; x <= x1; x++)
                    {
                        var dx = x * cellX - point.x;
                        var distance = Mathf.Sqrt(dx * dx + dz * dz);
                        if (distance <= reach && distance < bestDistance[y, x])
                        {
                            bestDistance[y, x] = distance;
                            bestHeight[y, x] = sampleHeights[i];
                        }
                    }
                }
            }

            var changed = 0;
            for (var y = 0; y < rows; y++)
            {
                for (var x = 0; x < columns; x++)
                {
                    var distance = bestDistance[y, x];
                    if (distance == float.MaxValue)
                    {
                        continue;
                    }

                    var weight = distance <= halfWidth || falloff <= 0f
                        ? 1f
                        : HeightmapOps.SmoothStep(1f - (distance - halfWidth) / falloff);
                    var before = heights[y, x];
                    heights[y, x] = Mathf.Lerp(before, bestHeight[y, x], weight);
                    if (Mathf.Abs(heights[y, x] - before) > 1e-6f)
                    {
                        changed++;
                    }
                }
            }

            return changed;
        }

        /// <summary>Moving average, keeping the two ends where they are so the road meets the ground it starts and ends on.</summary>
        public static float[] Average(float[] values, int radius)
        {
            if (radius <= 0 || values.Length < 3)
            {
                return (float[])values.Clone();
            }

            var result = new float[values.Length];
            for (var i = 0; i < values.Length; i++)
            {
                var from = Math.Max(0, i - radius);
                var to = Math.Min(values.Length - 1, i + radius);
                var sum = 0f;
                for (var j = from; j <= to; j++)
                {
                    sum += values[j];
                }

                result[i] = sum / (to - from + 1);
            }

            result[0] = values[0];
            result[values.Length - 1] = values[values.Length - 1];
            return result;
        }
    }
}
