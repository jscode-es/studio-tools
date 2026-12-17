using System.Collections.Generic;
using Studio.Runtime.LevelDesign;
using UnityEngine;

namespace Studio.Editor.Modules.LevelDesign
{
    /// <summary>A ready-made piece: shape, real-world size and role.</summary>
    public sealed class BlockoutPreset
    {
        public BlockoutPreset(string category, string name, BlockoutShape shape, Vector3 size, BlockoutRole role)
        {
            Category = category;
            Name = name;
            Shape = shape;
            Size = size;
            Role = role;
        }

        /// <summary>Group the piece belongs to, such as Structure or Props. Searchable.</summary>
        public string Category { get; }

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
        public const string Structure = "Structure";
        public const string Openings = "Openings";
        public const string Circulation = "Circulation";
        public const string Cover = "Cover";
        public const string Props = "Props";
        public const string Volumes = "Volumes";

        public static IReadOnlyList<BlockoutPreset> All { get; } = Create();

        private static List<BlockoutPreset> Create()
        {
            var list = new List<BlockoutPreset>();

            // Structure.
            Add(list, Structure, "Floor", BlockoutShape.Box, 8f, 0.2f, 8f, BlockoutRole.Floor);
            Add(list, Structure, "Floor large", BlockoutShape.Box, 16f, 0.2f, 16f, BlockoutRole.Floor);
            Add(list, Structure, "Floor tile", BlockoutShape.Box, 2f, 0.2f, 2f, BlockoutRole.Floor);
            Add(list, Structure, "Ceiling", BlockoutShape.Box, 8f, 0.2f, 8f, BlockoutRole.Floor);
            Add(list, Structure, "Wall", BlockoutShape.Box, 4f, 3f, 0.2f, BlockoutRole.Wall);
            Add(list, Structure, "Wall tall", BlockoutShape.Box, 4f, 5f, 0.3f, BlockoutRole.Wall);
            Add(list, Structure, "Wall low", BlockoutShape.Box, 4f, 1f, 0.2f, BlockoutRole.Wall);
            Add(list, Structure, "Wall thick", BlockoutShape.Box, 4f, 3f, 0.5f, BlockoutRole.Wall);
            Add(list, Structure, "Column", BlockoutShape.Cylinder, 0.6f, 3f, 0.6f, BlockoutRole.Wall);
            Add(list, Structure, "Column large", BlockoutShape.Cylinder, 1f, 4f, 1f, BlockoutRole.Wall);
            Add(list, Structure, "Column square", BlockoutShape.Box, 0.6f, 3f, 0.6f, BlockoutRole.Wall);
            Add(list, Structure, "Beam", BlockoutShape.Box, 6f, 0.4f, 0.4f, BlockoutRole.Wall);

            // Openings.
            Add(list, Openings, "Wall with door", BlockoutShape.WallWithOpening, 4f, 3f, 0.2f, BlockoutRole.Wall, openingWidth: 1.2f, openingHeight: 2.2f);
            Add(list, Openings, "Wall with wide door", BlockoutShape.WallWithOpening, 4f, 3f, 0.2f, BlockoutRole.Wall, openingWidth: 1.8f, openingHeight: 2.4f);
            Add(list, Openings, "Wall with double door", BlockoutShape.WallWithOpening, 6f, 3.2f, 0.2f, BlockoutRole.Wall, openingWidth: 2.4f, openingHeight: 2.4f);
            Add(list, Openings, "Wall with garage door", BlockoutShape.WallWithOpening, 5f, 3.4f, 0.2f, BlockoutRole.Wall, openingWidth: 3.2f, openingHeight: 2.8f);
            Add(list, Openings, "Wall with window", BlockoutShape.WallWithOpening, 4f, 3f, 0.2f, BlockoutRole.Wall, openingWidth: 1.6f, openingHeight: 1.2f, openingSill: 0.9f);
            Add(list, Openings, "Wall with large window", BlockoutShape.WallWithOpening, 4f, 3f, 0.2f, BlockoutRole.Wall, openingWidth: 2.4f, openingHeight: 1.4f, openingSill: 0.8f);
            Add(list, Openings, "Wall with small window", BlockoutShape.WallWithOpening, 4f, 3f, 0.2f, BlockoutRole.Wall, openingWidth: 0.8f, openingHeight: 0.8f, openingSill: 1.4f);

            // Circulation.
            Add(list, Circulation, "Ramp", BlockoutShape.Ramp, 2f, 1f, 4f, BlockoutRole.Floor);
            Add(list, Circulation, "Ramp gentle", BlockoutShape.Ramp, 2f, 1f, 8f, BlockoutRole.Floor);
            Add(list, Circulation, "Ramp wide", BlockoutShape.Ramp, 4f, 1.5f, 6f, BlockoutRole.Floor);
            Add(list, Circulation, "Ramp long", BlockoutShape.Ramp, 3f, 2f, 10f, BlockoutRole.Floor);
            Add(list, Circulation, "Stairs", BlockoutShape.Stairs, 2f, 2f, 4f, BlockoutRole.Floor, steps: 10);
            Add(list, Circulation, "Stairs short", BlockoutShape.Stairs, 2f, 1f, 2.5f, BlockoutRole.Floor, steps: 5);
            Add(list, Circulation, "Stairs wide", BlockoutShape.Stairs, 4f, 2f, 5f, BlockoutRole.Floor, steps: 12);
            Add(list, Circulation, "Stairs tall", BlockoutShape.Stairs, 2f, 3f, 6f, BlockoutRole.Floor, steps: 15);
            Add(list, Circulation, "Bridge", BlockoutShape.Box, 2f, 0.2f, 8f, BlockoutRole.Floor);
            Add(list, Circulation, "Landing", BlockoutShape.Box, 2f, 0.2f, 2f, BlockoutRole.Floor);

            // Cover.
            Add(list, Cover, "Platform", BlockoutShape.Box, 4f, 1f, 4f, BlockoutRole.Cover);
            Add(list, Cover, "Platform high", BlockoutShape.Box, 4f, 2f, 4f, BlockoutRole.Cover);
            Add(list, Cover, "Cover", BlockoutShape.Box, 2f, 1f, 0.5f, BlockoutRole.Cover);
            Add(list, Cover, "Cover low", BlockoutShape.Box, 2f, 0.6f, 0.4f, BlockoutRole.Cover);
            Add(list, Cover, "Cover high", BlockoutShape.Box, 2f, 1.4f, 0.4f, BlockoutRole.Cover);
            Add(list, Cover, "Barrier", BlockoutShape.Box, 3f, 1f, 0.5f, BlockoutRole.Cover);
            Add(list, Cover, "Step block", BlockoutShape.Box, 1f, 0.3f, 1f, BlockoutRole.Cover);

            // Props.
            Add(list, Props, "Crate", BlockoutShape.Box, 1f, 1f, 1f, BlockoutRole.Interactive);
            Add(list, Props, "Crate small", BlockoutShape.Box, 0.5f, 0.5f, 0.5f, BlockoutRole.Interactive);
            Add(list, Props, "Crate large", BlockoutShape.Box, 1.5f, 1.5f, 1.5f, BlockoutRole.Interactive);
            Add(list, Props, "Table", BlockoutShape.Box, 1.6f, 0.8f, 0.8f, BlockoutRole.Interactive);
            Add(list, Props, "Bench", BlockoutShape.Box, 1.6f, 0.45f, 0.5f, BlockoutRole.Interactive);
            Add(list, Props, "Wardrobe", BlockoutShape.Box, 1f, 2f, 0.5f, BlockoutRole.Interactive);
            Add(list, Props, "Door slab", BlockoutShape.Box, 1f, 2.1f, 0.1f, BlockoutRole.Interactive);
            Add(list, Props, "Barrel", BlockoutShape.Cylinder, 0.6f, 0.9f, 0.6f, BlockoutRole.Interactive);
            Add(list, Props, "Tank", BlockoutShape.Cylinder, 2f, 2.5f, 2f, BlockoutRole.Cover);

            // Volumes: see-through, no blocking.
            Add(list, Volumes, "Zone", BlockoutShape.Box, 6f, 3f, 6f, BlockoutRole.Zone);
            Add(list, Volumes, "Zone small", BlockoutShape.Box, 3f, 3f, 3f, BlockoutRole.Zone);
            Add(list, Volumes, "Zone large", BlockoutShape.Box, 12f, 4f, 12f, BlockoutRole.Zone);
            Add(list, Volumes, "Trigger", BlockoutShape.Box, 3f, 3f, 3f, BlockoutRole.Trigger);
            Add(list, Volumes, "Trigger small", BlockoutShape.Box, 1f, 2f, 1f, BlockoutRole.Trigger);
            Add(list, Volumes, "Trigger wall", BlockoutShape.Box, 4f, 3f, 0.5f, BlockoutRole.Trigger);

            return list;
        }

        private static void Add(
            List<BlockoutPreset> list,
            string category,
            string name,
            BlockoutShape shape,
            float width,
            float height,
            float depth,
            BlockoutRole role,
            int steps = 8,
            float openingWidth = 1.2f,
            float openingHeight = 2.2f,
            float openingSill = 0f)
        {
            list.Add(new BlockoutPreset(category, name, shape, new Vector3(width, height, depth), role)
            {
                Steps = steps,
                OpeningWidth = openingWidth,
                OpeningHeight = openingHeight,
                OpeningSill = openingSill,
            });
        }
    }
}
