using System.Collections.Generic;
using UnityEngine;

namespace Studio.Editor.Modules.LevelDesign
{
    /// <summary>A point on a path with the direction of the path at that point.</summary>
    public readonly struct PathSample
    {
        public PathSample(Vector3 position, Vector3 tangent, float distance)
        {
            Position = position;
            Tangent = tangent;
            Distance = distance;
        }

        public Vector3 Position { get; }

        /// <summary>A unit vector pointing along the path.</summary>
        public Vector3 Tangent { get; }

        /// <summary>The distance from the start of the path, in metres.</summary>
        public float Distance { get; }
    }

    /// <summary>
    /// Walks a polyline and returns points at a fixed distance from each other. It works on plain points, so the same code
    /// serves a path made of child objects and a spline sampled into a polyline. Pure, so it can be tested without a scene.
    /// </summary>
    public static class PathSampler
    {
        public const float MinSpacing = 0.1f;
        public const int MaxSamples = 5000;

        private const float Epsilon = 0.0001f;

        /// <summary>The total length of the path, counting the closing segment of a closed one.</summary>
        public static float Length(IReadOnlyList<Vector3> points, bool closed)
        {
            if (points == null || points.Count < 2)
            {
                return 0f;
            }

            var total = 0f;
            for (var i = 1; i < points.Count; i++)
            {
                total += Vector3.Distance(points[i - 1], points[i]);
            }

            if (closed && points.Count > 2)
            {
                total += Vector3.Distance(points[points.Count - 1], points[0]);
            }

            return total;
        }

        /// <summary>Points every <paramref name="spacing"/> metres, starting <paramref name="startOffset"/> metres along the path.</summary>
        public static List<PathSample> Sample(IReadOnlyList<Vector3> points, bool closed, float spacing, float startOffset = 0f)
        {
            var result = new List<PathSample>();
            if (points == null || points.Count < 2)
            {
                return result;
            }

            var step = Mathf.Max(spacing, MinSpacing);
            var total = Length(points, closed);
            if (total <= Epsilon)
            {
                return result;
            }

            var segmentCount = closed && points.Count > 2 ? points.Count : points.Count - 1;
            var segmentIndex = 0;
            var segmentStart = 0f;
            var distance = Mathf.Max(startOffset, 0f);

            while (result.Count < MaxSamples && (closed ? distance < total - Epsilon : distance <= total + Epsilon))
            {
                // Advance to the segment that holds this distance, skipping segments without length.
                while (segmentIndex < segmentCount)
                {
                    var length = SegmentLength(points, segmentIndex);
                    if (length > Epsilon && distance <= segmentStart + length + Epsilon)
                    {
                        break;
                    }

                    segmentStart += length;
                    segmentIndex++;
                }

                if (segmentIndex >= segmentCount)
                {
                    break;
                }

                var from = points[segmentIndex];
                var to = points[(segmentIndex + 1) % points.Count];
                var segmentLength = Vector3.Distance(from, to);
                var along = Mathf.Clamp01((distance - segmentStart) / segmentLength);
                var tangent = (to - from).normalized;
                result.Add(new PathSample(Vector3.Lerp(from, to, along), tangent, distance));
                distance += step;
            }

            return result;
        }

        private static float SegmentLength(IReadOnlyList<Vector3> points, int index)
        {
            return Vector3.Distance(points[index], points[(index + 1) % points.Count]);
        }
    }

    /// <summary>Moves a path sample to the side and gives each placed prefab its direction.</summary>
    public static class PathPlacementMath
    {
        /// <summary>The direction to the right of the path, seen from above. A path pointing straight up gives the world right.</summary>
        public static Vector3 Right(Vector3 tangent, Vector3 up)
        {
            var right = Vector3.Cross(up, tangent);
            return right.sqrMagnitude < 0.0001f ? Vector3.right : right.normalized;
        }

        /// <summary>The position of a sample moved <paramref name="sideOffset"/> to the right, plus a random shift of up to <paramref name="jitter"/> either way.</summary>
        public static Vector3 Offset(PathSample sample, Vector3 up, float sideOffset, float jitter, System.Random random)
        {
            var shift = sideOffset;
            if (jitter > 0f && random != null)
            {
                shift += ((float)random.NextDouble() * 2f - 1f) * jitter;
            }

            return sample.Position + Right(sample.Tangent, up) * shift;
        }

        /// <summary>A rotation that points the prefab's forward along the path, standing on a surface with the given normal.</summary>
        public static Quaternion Facing(Vector3 tangent, Vector3 normal, float extraYawDegrees)
        {
            var up = normal.sqrMagnitude < 0.0001f ? Vector3.up : normal.normalized;
            var forward = Vector3.ProjectOnPlane(tangent, up);
            if (forward.sqrMagnitude < 0.0001f)
            {
                forward = Vector3.ProjectOnPlane(Vector3.forward, up);
            }

            return Quaternion.LookRotation(forward.normalized, up) * Quaternion.AngleAxis(extraYawDegrees, Vector3.up);
        }
    }
}
