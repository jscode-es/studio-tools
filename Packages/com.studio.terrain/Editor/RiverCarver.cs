using System.Collections.Generic;
using UnityEngine;

namespace Studio.Editor.Modules.TerrainToolkit
{
    /// <summary>
    /// Cuts a river channel along a path. Unlike a road the bed never climbs: it follows the (smoothed) ground
    /// downhill from the first point to the last one and stays level where the ground rises, so water could always
    /// flow in the direction the path was drawn. The banks ease back into the ground.
    /// </summary>
    public static class RiverCarver
    {
        /// <summary>How far up the banks the channel reaches, as a fraction of the depth.</summary>
        public const float BankRise = 0.6f;

        /// <summary>
        /// Heights of the river bed along the path, from the ground heights under it. Normalised heights (0 to 1);
        /// <paramref name="depth"/> is in the same unit. The result never increases from one point to the next.
        /// </summary>
        public static float[] BedProfile(float[] ground, float depth, int smoothing)
        {
            var bed = PathCarver.Average(ground, System.Math.Max(0, smoothing));
            for (var i = 0; i < bed.Length; i++)
            {
                bed[i] = Mathf.Max(0f, bed[i] - depth);
                if (i > 0 && bed[i] > bed[i - 1])
                {
                    bed[i] = bed[i - 1];
                }
            }

            return bed;
        }

        /// <summary>
        /// Carves the river into the heightmap. The control points are terrain metres (x, z). Returns how many cells
        /// changed. Cells that are already lower than the channel stay as they are.
        /// </summary>
        public static int Carve(float[,] heights, Vector3 size, IReadOnlyList<Vector2> controlPoints, float width, float falloff, float depthMeters, int smoothing)
        {
            var rows = heights.GetLength(0);
            var columns = heights.GetLength(1);
            var cellX = size.x / (columns - 1);
            var cellZ = size.z / (rows - 1);

            var samples = CatmullRomPath.Sample(controlPoints, Mathf.Min(cellX, cellZ));
            if (samples.Count < 2 || size.y <= 0f)
            {
                return 0;
            }

            var ground = new float[samples.Count];
            for (var i = 0; i < samples.Count; i++)
            {
                ground[i] = HeightmapOps.SampleBilinear(heights, samples[i].x / size.x, samples[i].y / size.z);
            }

            var depth = Mathf.Max(0f, depthMeters) / size.y;
            var bed = BedProfile(ground, depth, smoothing);

            var halfWidth = Mathf.Max(0.01f, width * 0.5f);
            falloff = Mathf.Max(0f, falloff);
            var field = PathDistanceField.Build(rows, columns, size, samples, halfWidth + falloff);

            var changed = 0;
            for (var y = 0; y < rows; y++)
            {
                for (var x = 0; x < columns; x++)
                {
                    var index = field.Sample[y, x];
                    if (index == PathDistanceField.NoSample)
                    {
                        continue;
                    }

                    var distance = field.Distance[y, x];
                    var t = distance <= halfWidth ? distance / halfWidth : 1f;
                    var target = bed[index] + depth * BankRise * t * t;
                    var weight = distance <= halfWidth || falloff <= 0f
                        ? 1f
                        : HeightmapOps.SmoothStep(1f - (distance - halfWidth) / falloff);

                    var before = heights[y, x];
                    var after = Mathf.Lerp(before, Mathf.Min(before, target), weight);
                    heights[y, x] = after;
                    if (Mathf.Abs(after - before) > 1e-6f)
                    {
                        changed++;
                    }
                }
            }

            return changed;
        }
    }
}
