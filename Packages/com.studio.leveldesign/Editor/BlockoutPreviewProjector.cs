using System.Collections.Generic;
using Studio.Runtime.LevelDesign;
using UnityEngine;

namespace Studio.Editor.Modules.LevelDesign
{
    /// <summary>One visible face of a preview: three corners in the unit square (y down), a brightness and a depth.</summary>
    public readonly struct BlockoutPreviewTriangle
    {
        public BlockoutPreviewTriangle(Vector2 a, Vector2 b, Vector2 c, float shade, float depth)
        {
            A = a;
            B = b;
            C = c;
            Shade = shade;
            Depth = depth;
        }

        public Vector2 A { get; }

        public Vector2 B { get; }

        public Vector2 C { get; }

        /// <summary>0 to 1; multiplies the colour of the piece.</summary>
        public float Shade { get; }

        /// <summary>Distance from the viewer. Larger is farther.</summary>
        public float Depth { get; }
    }

    /// <summary>
    /// Turns a blockout mesh into a flat, shaded, isometric-looking set of triangles for the thumbnails of the window.
    /// Pure maths, so it needs no render pipeline and the thumbnails follow the colours of the project settings.
    /// </summary>
    public static class BlockoutPreviewProjector
    {
        public const float DefaultYaw = 35f;
        public const float DefaultPitch = 28f;

        private static readonly Vector3 s_lightDirection = new Vector3(-0.5f, 0.8f, -0.6f).normalized;

        /// <summary>
        /// Visible triangles sorted from the farthest to the nearest, so drawing them in order is enough to hide what is behind.
        /// All points fall inside the unit square, centred, keeping the proportions of the piece.
        /// </summary>
        public static IReadOnlyList<BlockoutPreviewTriangle> Project(BlockoutMeshData data, float yaw = DefaultYaw, float pitch = DefaultPitch)
        {
            var result = new List<BlockoutPreviewTriangle>();
            if (data.Vertices.Count == 0)
            {
                return result;
            }

            // The model turns around its vertical axis and then tips towards the viewer, who looks along +Z.
            var yawRotation = Quaternion.Euler(0f, yaw, 0f);
            var pitchRotation = Quaternion.Euler(-pitch, 0f, 0f);
            var view = new Vector3[data.Vertices.Count];
            var min = new Vector2(float.MaxValue, float.MaxValue);
            var max = new Vector2(float.MinValue, float.MinValue);
            for (var i = 0; i < view.Length; i++)
            {
                view[i] = pitchRotation * (yawRotation * data.Vertices[i]);
                min = Vector2.Min(min, view[i]);
                max = Vector2.Max(max, view[i]);
            }

            var size = Mathf.Max(max.x - min.x, max.y - min.y, 1e-4f);
            var centre = (min + max) / 2f;

            for (var i = 0; i + 2 < data.Triangles.Count; i += 3)
            {
                var a = view[data.Triangles[i]];
                var b = view[data.Triangles[i + 1]];
                var c = view[data.Triangles[i + 2]];

                var normal = Vector3.Cross(b - a, c - a);
                if (normal.sqrMagnitude < 1e-10f)
                {
                    continue;
                }

                normal.Normalize();

                // Unity's front faces turn towards the viewer when their normal points to -Z.
                if (normal.z >= 0f)
                {
                    continue;
                }

                var shade = 0.5f + 0.5f * Mathf.Max(0f, Vector3.Dot(normal, s_lightDirection));
                var depth = (a.z + b.z + c.z) / 3f;
                result.Add(new BlockoutPreviewTriangle(ToUnit(a, centre, size), ToUnit(b, centre, size), ToUnit(c, centre, size), shade, depth));
            }

            result.Sort((x, y) => y.Depth.CompareTo(x.Depth));
            return result;
        }

        private static Vector2 ToUnit(Vector3 point, Vector2 centre, float size)
        {
            return new Vector2((point.x - centre.x) / size + 0.5f, 0.5f - (point.y - centre.y) / size);
        }
    }
}
