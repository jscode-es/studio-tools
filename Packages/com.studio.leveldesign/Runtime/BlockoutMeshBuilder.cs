using System;
using UnityEngine;

namespace Studio.Runtime.LevelDesign
{
    /// <summary>
    /// What defines the geometry of a piece. Sizes are in metres and the pivot of every shape is the centre of its base:
    /// x is the width, y the height and z the depth.
    /// </summary>
    public readonly struct BlockoutMeshParameters
    {
        public const float MinSize = 0.01f;
        public const float MinWallPart = 0.05f;
        public const int MaxSteps = 64;
        public const int MinSegments = 3;
        public const int MaxSegments = 64;

        public BlockoutMeshParameters(
            BlockoutShape shape,
            Vector3 size,
            int steps = 8,
            int cylinderSegments = 24,
            float openingWidth = 1f,
            float openingHeight = 2.1f,
            float openingSill = 0f)
        {
            Shape = shape;
            Size = new Vector3(Mathf.Max(size.x, MinSize), Mathf.Max(size.y, MinSize), Mathf.Max(size.z, MinSize));
            Steps = Mathf.Clamp(steps, 1, MaxSteps);
            CylinderSegments = Mathf.Clamp(cylinderSegments, MinSegments, MaxSegments);

            // The opening must leave a pillar on each side, a lintel above and, for a window, a sill below.
            var maxWidth = Mathf.Max(Size.x - 2f * MinWallPart, MinSize);
            OpeningWidth = Mathf.Clamp(openingWidth, MinSize, maxWidth);
            OpeningSill = Mathf.Clamp(openingSill, 0f, Mathf.Max(Size.y - 2f * MinWallPart, 0f));
            var maxHeight = Mathf.Max(Size.y - OpeningSill - MinWallPart, MinSize);
            OpeningHeight = Mathf.Clamp(openingHeight, MinSize, maxHeight);
        }

        public BlockoutShape Shape { get; }

        public Vector3 Size { get; }

        public int Steps { get; }

        public int CylinderSegments { get; }

        public float OpeningWidth { get; }

        public float OpeningHeight { get; }

        /// <summary>Height of the bottom of the opening. 0 is a door, anything above is a window.</summary>
        public float OpeningSill { get; }
    }

    /// <summary>Generates the mesh of each blockout shape. Pure geometry: no Unity objects are involved.</summary>
    public static class BlockoutMeshBuilder
    {
        public static BlockoutMeshData Build(BlockoutMeshParameters parameters)
        {
            var data = new BlockoutMeshData();
            switch (parameters.Shape)
            {
                case BlockoutShape.Box:
                    AddBox(data, parameters.Size);
                    break;
                case BlockoutShape.Ramp:
                    AddRamp(data, parameters.Size);
                    break;
                case BlockoutShape.Stairs:
                    AddStairs(data, parameters.Size, parameters.Steps);
                    break;
                case BlockoutShape.Cylinder:
                    AddCylinder(data, parameters.Size, parameters.CylinderSegments);
                    break;
                case BlockoutShape.WallWithOpening:
                    AddWallWithOpening(data, parameters);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(parameters), parameters.Shape, "Unknown shape.");
            }

            return data;
        }

        private static void AddBox(BlockoutMeshData data, Vector3 size)
        {
            data.AddBox(new Vector3(-size.x / 2f, 0f, -size.z / 2f), new Vector3(size.x / 2f, size.y, size.z / 2f));
        }

        /// <summary>A wedge that rises along +Z from height 0 at the front to the full height at the back.</summary>
        private static void AddRamp(BlockoutMeshData data, Vector3 size)
        {
            var w = size.x / 2f;
            var d = size.z / 2f;
            var h = size.y;

            var a = new Vector3(-w, 0f, -d);
            var b = new Vector3(w, 0f, -d);
            var c = new Vector3(w, 0f, d);
            var e = new Vector3(-w, 0f, d);
            var topBackLeft = new Vector3(-w, h, d);
            var topBackRight = new Vector3(w, h, d);

            data.AddQuad(a, b, c, e, Vector3.down);
            data.AddQuad(e, c, topBackRight, topBackLeft, Vector3.forward);
            data.AddQuad(a, b, topBackRight, topBackLeft, new Vector3(0f, size.z, -size.y));
            data.AddTriangle(a, e, topBackLeft, Vector3.left);
            data.AddTriangle(b, c, topBackRight, Vector3.right);
        }

        /// <summary>Steps that rise along +Z, each as tall as the full height divided by the number of steps.</summary>
        private static void AddStairs(BlockoutMeshData data, Vector3 size, int steps)
        {
            var w = size.x / 2f;
            var stepDepth = size.z / steps;
            var stepHeight = size.y / steps;
            var back = size.z / 2f;

            for (var i = 0; i < steps; i++)
            {
                var z0 = -size.z / 2f + i * stepDepth;
                var z1 = z0 + stepDepth;
                var yBottom = i * stepHeight;
                var yTop = (i + 1) * stepHeight;

                // Tread.
                data.AddQuad(new Vector3(-w, yTop, z0), new Vector3(w, yTop, z0), new Vector3(w, yTop, z1), new Vector3(-w, yTop, z1), Vector3.up);

                // Riser.
                data.AddQuad(new Vector3(-w, yBottom, z0), new Vector3(w, yBottom, z0), new Vector3(w, yTop, z0), new Vector3(-w, yTop, z0), Vector3.back);

                // Side caps, one rectangle per step so the profile stays exact.
                data.AddQuad(new Vector3(-w, 0f, z0), new Vector3(-w, 0f, z1), new Vector3(-w, yTop, z1), new Vector3(-w, yTop, z0), Vector3.left);
                data.AddQuad(new Vector3(w, 0f, z0), new Vector3(w, 0f, z1), new Vector3(w, yTop, z1), new Vector3(w, yTop, z0), Vector3.right);
            }

            data.AddQuad(new Vector3(-w, 0f, back), new Vector3(w, 0f, back), new Vector3(w, size.y, back), new Vector3(-w, size.y, back), Vector3.forward);
            data.AddQuad(new Vector3(-w, 0f, -back), new Vector3(w, 0f, -back), new Vector3(w, 0f, back), new Vector3(-w, 0f, back), Vector3.down);
        }

        /// <summary>An upright cylinder, or an elliptic one when width and depth differ, with a smooth side.</summary>
        private static void AddCylinder(BlockoutMeshData data, Vector3 size, int segments)
        {
            var rx = size.x / 2f;
            var rz = size.z / 2f;
            var h = size.y;
            var bottomCenter = Vector3.zero;
            var topCenter = new Vector3(0f, h, 0f);

            for (var i = 0; i < segments; i++)
            {
                var angle0 = 2f * Mathf.PI * i / segments;
                var angle1 = 2f * Mathf.PI * (i + 1) / segments;
                var cos0 = Mathf.Cos(angle0);
                var sin0 = Mathf.Sin(angle0);
                var cos1 = Mathf.Cos(angle1);
                var sin1 = Mathf.Sin(angle1);

                var bottom0 = new Vector3(rx * cos0, 0f, rz * sin0);
                var bottom1 = new Vector3(rx * cos1, 0f, rz * sin1);
                var top0 = new Vector3(rx * cos0, h, rz * sin0);
                var top1 = new Vector3(rx * cos1, h, rz * sin1);

                // The normal of an ellipse at (rx cos, rz sin) is proportional to (cos / rx, sin / rz).
                var normal0 = new Vector3(cos0 / rx, 0f, sin0 / rz);
                var normal1 = new Vector3(cos1 / rx, 0f, sin1 / rz);

                data.AddSmoothQuad(bottom0, top0, top1, bottom1, normal0, normal0, normal1, normal1);
                data.AddTriangle(topCenter, top0, top1, Vector3.up);
                data.AddTriangle(bottomCenter, bottom0, bottom1, Vector3.down);
            }
        }

        /// <summary>A wall with a door or window cut out, built from boxes around the opening.</summary>
        private static void AddWallWithOpening(BlockoutMeshData data, BlockoutMeshParameters p)
        {
            var halfWidth = p.Size.x / 2f;
            var halfDepth = p.Size.z / 2f;
            var halfOpening = p.OpeningWidth / 2f;
            var openingTop = p.OpeningSill + p.OpeningHeight;

            data.AddBox(new Vector3(-halfWidth, 0f, -halfDepth), new Vector3(-halfOpening, p.Size.y, halfDepth));
            data.AddBox(new Vector3(halfOpening, 0f, -halfDepth), new Vector3(halfWidth, p.Size.y, halfDepth));
            data.AddBox(new Vector3(-halfOpening, openingTop, -halfDepth), new Vector3(halfOpening, p.Size.y, halfDepth));

            if (p.OpeningSill > 0.0001f)
            {
                data.AddBox(new Vector3(-halfOpening, 0f, -halfDepth), new Vector3(halfOpening, p.OpeningSill, halfDepth));
            }
        }
    }
}
