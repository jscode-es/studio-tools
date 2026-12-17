using System;
using System.Collections.Generic;
using UnityEngine;

namespace Studio.Editor.Modules.TerrainToolkit
{
    /// <summary>A smooth curve through control points (Catmull-Rom), sampled about every <c>step</c> metres.</summary>
    public static class CatmullRomPath
    {
        public static List<Vector2> Sample(IReadOnlyList<Vector2> points, float step)
        {
            var result = new List<Vector2>();
            if (points == null || points.Count == 0)
            {
                return result;
            }

            if (points.Count == 1)
            {
                result.Add(points[0]);
                return result;
            }

            step = Mathf.Max(0.01f, step);
            var last = points.Count - 1;
            for (var i = 0; i < last; i++)
            {
                var p0 = points[Math.Max(i - 1, 0)];
                var p1 = points[i];
                var p2 = points[i + 1];
                var p3 = points[Math.Min(i + 2, last)];

                var segments = Math.Max(1, Mathf.CeilToInt(Vector2.Distance(p1, p2) / step));
                for (var k = 0; k < segments; k++)
                {
                    result.Add(Evaluate(p0, p1, p2, p3, k / (float)segments));
                }
            }

            result.Add(points[last]);
            return result;
        }

        public static Vector2 Evaluate(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
        {
            var t2 = t * t;
            var t3 = t2 * t;
            return 0.5f * (2f * p1
                           + (-p0 + p2) * t
                           + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2
                           + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }
    }
}
