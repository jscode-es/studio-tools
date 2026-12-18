using System.Collections.Generic;
using UnityEngine;

namespace Studio.Editor.Modules.TerrainToolkit
{
    /// <summary>
    /// For every heightmap cell, the distance to the closest sample of a path and which sample it is. Cells further
    /// than <c>reach</c> metres from the path hold <see cref="NoSample"/>.
    /// </summary>
    public sealed class PathDistanceField
    {
        public const int NoSample = -1;

        public readonly float[,] Distance;
        public readonly int[,] Sample;

        private PathDistanceField(int rows, int columns)
        {
            Distance = new float[rows, columns];
            Sample = new int[rows, columns];
        }

        /// <param name="samples">Points of the path in terrain metres (x, z).</param>
        public static PathDistanceField Build(int rows, int columns, Vector3 size, IReadOnlyList<Vector2> samples, float reach)
        {
            var field = new PathDistanceField(rows, columns);
            for (var y = 0; y < rows; y++)
            {
                for (var x = 0; x < columns; x++)
                {
                    field.Distance[y, x] = float.MaxValue;
                    field.Sample[y, x] = NoSample;
                }
            }

            var cellX = size.x / (columns - 1);
            var cellZ = size.z / (rows - 1);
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
                        if (distance <= reach && distance < field.Distance[y, x])
                        {
                            field.Distance[y, x] = distance;
                            field.Sample[y, x] = i;
                        }
                    }
                }
            }

            return field;
        }
    }
}
