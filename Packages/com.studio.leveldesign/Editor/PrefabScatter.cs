using System;
using System.Collections.Generic;
using UnityEngine;

namespace Studio.Editor.Modules.LevelDesign
{
    /// <summary>Chooses where the prefabs of one brush stamp go. Pure maths: positions are on a flat disc.</summary>
    public static class PrefabScatter
    {
        /// <summary>Attempts per wanted point before giving up, so a crowded area never loops for long.</summary>
        public const int AttemptsPerPoint = 12;

        /// <summary>How many prefabs a stamp should place: density (per square metre) times the area of the brush.</summary>
        public static int CountFor(float radius, float density)
        {
            var area = Mathf.PI * radius * radius;
            return Mathf.Max(1, Mathf.RoundToInt(Mathf.Max(density, 0f) * area));
        }

        /// <summary>
        /// Up to <paramref name="count"/> points inside a disc, spread uniformly, none closer than
        /// <paramref name="minDistance"/> to another or to an <paramref name="existing"/> point.
        /// The same seed always gives the same points.
        /// </summary>
        /// <param name="radius">Radius of the disc.</param>
        /// <param name="count">Points wanted.</param>
        /// <param name="minDistance">Smallest allowed distance between two points. Zero disables the check.</param>
        /// <param name="existing">Points already there, in the same disc coordinates; may be null.</param>
        /// <param name="random">Source of randomness.</param>
        public static List<Vector2> Disc(float radius, int count, float minDistance, IReadOnlyList<Vector2> existing, System.Random random)
        {
            var result = new List<Vector2>();
            if (radius <= 0f || count <= 0)
            {
                return result;
            }

            var minSqr = minDistance * minDistance;
            var attempts = count * AttemptsPerPoint;
            while (result.Count < count && attempts-- > 0)
            {
                // The square root makes the points uniform over the area instead of crowding the centre.
                var distance = radius * Mathf.Sqrt((float)random.NextDouble());
                var angle = (float)random.NextDouble() * 2f * Mathf.PI;
                var point = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;

                if (minSqr > 0f && (IsTooClose(point, result, minSqr) || (existing != null && IsTooClose(point, existing, minSqr))))
                {
                    continue;
                }

                result.Add(point);
            }

            return result;
        }

        private static bool IsTooClose(Vector2 point, IReadOnlyList<Vector2> others, float minSqr)
        {
            for (var i = 0; i < others.Count; i++)
            {
                if ((others[i] - point).sqrMagnitude < minSqr)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Two perpendicular directions on the plane whose normal is given, to lay the disc on a surface.</summary>
        public static void Tangents(Vector3 normal, out Vector3 first, out Vector3 second)
        {
            normal.Normalize();
            first = Vector3.Cross(normal, Vector3.right);
            if (first.sqrMagnitude < 0.01f)
            {
                first = Vector3.Cross(normal, Vector3.forward);
            }

            first.Normalize();
            second = Vector3.Cross(normal, first).normalized;
        }
    }

    /// <summary>The random choices made for each prefab: which one, how it is turned and how big it is.</summary>
    public static class PrefabPlacementMath
    {
        /// <summary>
        /// Rotation of a placed prefab. The up axis leans towards the surface normal by <paramref name="alignToNormal"/>
        /// (0 keeps it vertical, 1 makes it perpendicular to the surface), then a random tilt of up to
        /// <paramref name="maxTiltDegrees"/> and an optional random turn around the up axis are added.
        /// The random numbers are always drawn in the same order, so a seed gives the same result whatever the options.
        /// </summary>
        public static Quaternion Rotation(Vector3 normal, float alignToNormal, bool randomYaw, float maxTiltDegrees, System.Random random)
        {
            var yaw = Next(random) * 360f;
            var tilt = Next(random) * Mathf.Max(maxTiltDegrees, 0f);
            var tiltDirection = Next(random) * 360f;

            var up = Vector3.Slerp(Vector3.up, normal.normalized, Mathf.Clamp01(alignToNormal));
            var align = Quaternion.FromToRotation(Vector3.up, up);
            var tiltAxis = Quaternion.AngleAxis(tiltDirection, Vector3.up) * Vector3.right;
            return align * Quaternion.AngleAxis(tilt, tiltAxis) * Quaternion.AngleAxis(randomYaw ? yaw : 0f, Vector3.up);
        }

        /// <summary>A uniform scale factor between the two limits, so the prefab is never deformed.</summary>
        public static float Scale(float minimum, float maximum, System.Random random)
        {
            var low = Mathf.Min(minimum, maximum);
            var high = Mathf.Max(minimum, maximum);
            return Mathf.Lerp(low, high, Next(random));
        }

        /// <summary>Index chosen with probability proportional to its weight. Zero and negative weights are never chosen; -1 when none is left.</summary>
        public static int PickWeighted(IReadOnlyList<float> weights, System.Random random)
        {
            var total = 0f;
            for (var i = 0; i < weights.Count; i++)
            {
                total += Mathf.Max(weights[i], 0f);
            }

            if (total <= 0f)
            {
                return -1;
            }

            var target = Next(random) * total;
            var last = -1;
            for (var i = 0; i < weights.Count; i++)
            {
                var weight = Mathf.Max(weights[i], 0f);
                if (weight <= 0f)
                {
                    continue;
                }

                last = i;
                target -= weight;
                if (target < 0f)
                {
                    return i;
                }
            }

            return last;
        }

        private static float Next(System.Random random) => (float)random.NextDouble();
    }
}
