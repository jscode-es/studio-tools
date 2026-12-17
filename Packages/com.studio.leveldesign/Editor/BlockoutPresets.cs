using System.Collections.Generic;
using Studio.Runtime.LevelDesign;
using UnityEngine;

namespace Studio.Editor.Modules.LevelDesign
{
    /// <summary>A ready-made piece: shape, real-world size and role.</summary>
    public sealed class BlockoutPreset
    {
        public BlockoutPreset(string name, BlockoutShape shape, Vector3 size, BlockoutRole role)
        {
            Name = name;
            Shape = shape;
            Size = size;
            Role = role;
        }

        public string Name { get; }

        public BlockoutShape Shape { get; }

        /// <summary>Width, height and depth in metres.</summary>
        public Vector3 Size { get; }

        public BlockoutRole Role { get; }

        public int Steps { get; set; } = 8;

        public float OpeningWidth { get; set; } = 1.2f;

        public float OpeningHeight { get; set; } = 2.2f;

        public float OpeningSill { get; set; }

        /// <summary>The geometry parameters of this preset, ready for <see cref="BlockoutMeshBuilder"/>.</summary>
        public BlockoutMeshParameters ToParameters(int cylinderSegments = 24)
        {
            return new BlockoutMeshParameters(Shape, Size, Steps, cylinderSegments, OpeningWidth, OpeningHeight, OpeningSill);
        }
    }

    /// <summary>The pieces offered by the Blockout Kit, sized for a human-scale character.</summary>
    public static class BlockoutPresets
    {
        public static IReadOnlyList<BlockoutPreset> All { get; } = new List<BlockoutPreset>
        {
            new BlockoutPreset("Floor", BlockoutShape.Box, new Vector3(8f, 0.2f, 8f), BlockoutRole.Floor),
            new BlockoutPreset("Wall", BlockoutShape.Box, new Vector3(4f, 3f, 0.2f), BlockoutRole.Wall),
            new BlockoutPreset("Wall with door", BlockoutShape.WallWithOpening, new Vector3(4f, 3f, 0.2f), BlockoutRole.Wall)
            {
                OpeningWidth = 1.2f, OpeningHeight = 2.2f, OpeningSill = 0f,
            },
            new BlockoutPreset("Wall with window", BlockoutShape.WallWithOpening, new Vector3(4f, 3f, 0.2f), BlockoutRole.Wall)
            {
                OpeningWidth = 1.6f, OpeningHeight = 1.2f, OpeningSill = 0.9f,
            },
            new BlockoutPreset("Column", BlockoutShape.Cylinder, new Vector3(0.6f, 3f, 0.6f), BlockoutRole.Wall),
            new BlockoutPreset("Ramp", BlockoutShape.Ramp, new Vector3(2f, 1f, 4f), BlockoutRole.Floor),
            new BlockoutPreset("Stairs", BlockoutShape.Stairs, new Vector3(2f, 2f, 4f), BlockoutRole.Floor) { Steps = 10 },
            new BlockoutPreset("Platform", BlockoutShape.Box, new Vector3(4f, 1f, 4f), BlockoutRole.Cover),
            new BlockoutPreset("Cover", BlockoutShape.Box, new Vector3(2f, 1f, 0.5f), BlockoutRole.Cover),
            new BlockoutPreset("Crate", BlockoutShape.Box, new Vector3(1f, 1f, 1f), BlockoutRole.Interactive),
            new BlockoutPreset("Zone", BlockoutShape.Box, new Vector3(6f, 3f, 6f), BlockoutRole.Zone),
            new BlockoutPreset("Trigger", BlockoutShape.Box, new Vector3(3f, 3f, 3f), BlockoutRole.Trigger),
        };
    }
}
