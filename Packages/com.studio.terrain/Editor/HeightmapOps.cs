using System;
using UnityEngine;

namespace Studio.Editor.Modules.TerrainToolkit
{
    /// <summary>
    /// Pure operations on a heightmap. A heightmap is a <c>float[rows, columns]</c> of values from 0 to 1, laid out
    /// like Unity's <c>TerrainData.GetHeights</c>: the first index runs along the terrain's Z axis, the second along X.
    /// Nothing here touches the scene, so everything can be tested.
    /// </summary>
    public static class HeightmapOps
    {
        public static float SmoothStep(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        public static float[,] Clone(float[,] heights)
        {
            return (float[,])heights.Clone();
        }

        public static void MinMax(float[,] heights, out float min, out float max)
        {
            min = float.MaxValue;
            max = float.MinValue;
            foreach (var value in heights)
            {
                if (value < min)
                {
                    min = value;
                }

                if (value > max)
                {
                    max = value;
                }
            }
        }

        /// <summary>Stretches the values to fill 0 to 1. A perfectly flat map becomes all zeros.</summary>
        public static void Normalize(float[,] heights)
        {
            MinMax(heights, out var min, out var max);
            var range = max - min;
            var rows = heights.GetLength(0);
            var columns = heights.GetLength(1);
            for (var y = 0; y < rows; y++)
            {
                for (var x = 0; x < columns; x++)
                {
                    heights[y, x] = range < 1e-6f ? 0f : (heights[y, x] - min) / range;
                }
            }
        }

        /// <summary>Height at a position given as fractions of the map (u along X, v along Z), interpolating between cells.</summary>
        public static float SampleBilinear(float[,] heights, float u, float v)
        {
            var rows = heights.GetLength(0);
            var columns = heights.GetLength(1);
            var fx = Mathf.Clamp01(u) * (columns - 1);
            var fy = Mathf.Clamp01(v) * (rows - 1);
            var x0 = Mathf.Min((int)fx, columns - 1);
            var y0 = Mathf.Min((int)fy, rows - 1);
            var x1 = Mathf.Min(x0 + 1, columns - 1);
            var y1 = Mathf.Min(y0 + 1, rows - 1);
            var tx = fx - x0;
            var ty = fy - y0;
            var top = Mathf.Lerp(heights[y0, x0], heights[y0, x1], tx);
            var bottom = Mathf.Lerp(heights[y1, x0], heights[y1, x1], tx);
            return Mathf.Lerp(top, bottom, ty);
        }

        public static float[,] Resample(float[,] source, int rows, int columns)
        {
            var result = new float[rows, columns];
            for (var y = 0; y < rows; y++)
            {
                var v = rows > 1 ? y / (float)(rows - 1) : 0f;
                for (var x = 0; x < columns; x++)
                {
                    var u = columns > 1 ? x / (float)(columns - 1) : 0f;
                    result[y, x] = SampleBilinear(source, u, v);
                }
            }

            return result;
        }

        /// <summary>
        /// Weights from 0 to 1 for a round zone: 1 inside <paramref name="radius"/>, easing to 0 over
        /// <paramref name="falloff"/> metres. The centre and the sizes are in terrain metres (x, z).
        /// </summary>
        public static float[,] BuildCircleMask(int rows, int columns, Vector2 sizeMeters, Vector2 centerMeters, float radius, float falloff)
        {
            var mask = new float[rows, columns];
            for (var y = 0; y < rows; y++)
            {
                var z = y / (float)(rows - 1) * sizeMeters.y;
                for (var x = 0; x < columns; x++)
                {
                    var worldX = x / (float)(columns - 1) * sizeMeters.x;
                    var distance = Mathf.Sqrt((worldX - centerMeters.x) * (worldX - centerMeters.x) + (z - centerMeters.y) * (z - centerMeters.y));
                    if (distance <= radius)
                    {
                        mask[y, x] = 1f;
                    }
                    else if (falloff > 0f)
                    {
                        mask[y, x] = SmoothStep(1f - (distance - radius) / falloff);
                    }
                }
            }

            return mask;
        }

        /// <summary>Moves every cell towards <paramref name="target"/> by its weight in the mask.</summary>
        public static void Flatten(float[,] heights, float[,] mask, float target)
        {
            var rows = heights.GetLength(0);
            var columns = heights.GetLength(1);
            target = Mathf.Clamp01(target);
            for (var y = 0; y < rows; y++)
            {
                for (var x = 0; x < columns; x++)
                {
                    heights[y, x] = Mathf.Lerp(heights[y, x], target, mask[y, x]);
                }
            }
        }

        /// <summary>Blurs the map with a 3x3 average, repeated. With a mask, only where the mask says so.</summary>
        public static void Smooth(float[,] heights, int iterations, float[,] mask = null)
        {
            var rows = heights.GetLength(0);
            var columns = heights.GetLength(1);
            var buffer = new float[rows, columns];

            for (var iteration = 0; iteration < iterations; iteration++)
            {
                for (var y = 0; y < rows; y++)
                {
                    for (var x = 0; x < columns; x++)
                    {
                        var sum = 0f;
                        var count = 0;
                        for (var dy = -1; dy <= 1; dy++)
                        {
                            var ny = y + dy;
                            if (ny < 0 || ny >= rows)
                            {
                                continue;
                            }

                            for (var dx = -1; dx <= 1; dx++)
                            {
                                var nx = x + dx;
                                if (nx < 0 || nx >= columns)
                                {
                                    continue;
                                }

                                sum += heights[ny, nx];
                                count++;
                            }
                        }

                        var average = sum / count;
                        buffer[y, x] = mask == null ? average : Mathf.Lerp(heights[y, x], average, mask[y, x]);
                    }
                }

                Array.Copy(buffer, heights, buffer.Length);
            }
        }

        /// <summary>
        /// Thermal erosion: material slides down wherever the slope between neighbours is steeper than the talus
        /// angle. It keeps the total height. Returns false when <paramref name="progress"/> asked to cancel (the map
        /// is then left half-eroded: discard it).
        /// </summary>
        public static bool Erode(float[,] heights, Vector3 size, int iterations, float talusDegrees, Func<float, bool> progress = null)
        {
            var rows = heights.GetLength(0);
            var columns = heights.GetLength(1);
            var cellX = size.x / (columns - 1);
            var cellZ = size.z / (rows - 1);
            var talus = Mathf.Tan(Mathf.Clamp(talusDegrees, 1f, 89f) * Mathf.Deg2Rad);
            var allowedX = talus * cellX / Mathf.Max(0.0001f, size.y);
            var allowedZ = talus * cellZ / Mathf.Max(0.0001f, size.y);
            var delta = new float[rows, columns];

            for (var iteration = 0; iteration < iterations; iteration++)
            {
                if (progress != null && progress(iteration / (float)iterations))
                {
                    return false;
                }

                Array.Clear(delta, 0, delta.Length);
                for (var y = 0; y < rows; y++)
                {
                    for (var x = 0; x < columns; x++)
                    {
                        var h = heights[y, x];
                        Slide(heights, delta, h, y, x, y, x + 1, allowedX);
                        Slide(heights, delta, h, y, x, y, x - 1, allowedX);
                        Slide(heights, delta, h, y, x, y + 1, x, allowedZ);
                        Slide(heights, delta, h, y, x, y - 1, x, allowedZ);
                    }
                }

                for (var y = 0; y < rows; y++)
                {
                    for (var x = 0; x < columns; x++)
                    {
                        heights[y, x] = Mathf.Clamp01(heights[y, x] + delta[y, x]);
                    }
                }
            }

            return true;
        }

        private static void Slide(float[,] heights, float[,] delta, float h, int y, int x, int ny, int nx, float allowed)
        {
            if (ny < 0 || nx < 0 || ny >= heights.GetLength(0) || nx >= heights.GetLength(1))
            {
                return;
            }

            var difference = h - heights[ny, nx];
            if (difference <= allowed)
            {
                return;
            }

            var amount = (difference - allowed) * 0.25f;
            delta[y, x] -= amount;
            delta[ny, nx] += amount;
        }
    }
}
