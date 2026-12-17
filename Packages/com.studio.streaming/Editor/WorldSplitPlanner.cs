using System;
using System.Collections.Generic;
using Studio.Runtime.Streaming;

namespace Studio.Editor.Modules.Streaming
{
    /// <summary>One top-level object of a scene that is about to be split, as plain data.</summary>
    public sealed class SplitItem
    {
        public SplitItem(string name, int layer, float minX, float minZ, float maxX, float maxZ)
        {
            Name = name ?? string.Empty;
            Layer = layer;
            MinX = Math.Min(minX, maxX);
            MinZ = Math.Min(minZ, maxZ);
            MaxX = Math.Max(minX, maxX);
            MaxZ = Math.Max(minZ, maxZ);
        }

        public string Name { get; }

        public int Layer { get; }

        public float MinX { get; }

        public float MinZ { get; }

        public float MaxX { get; }

        public float MaxZ { get; }

        public float CenterX => (MinX + MaxX) * 0.5f;

        public float CenterZ => (MinZ + MaxZ) * 0.5f;
    }

    /// <summary>The objects that end up in one layer of one cell.</summary>
    public sealed class SplitCell
    {
        public SplitCell(CellCoord cell, int layer)
        {
            Cell = cell;
            Layer = layer;
            ItemIndexes = new List<int>();
        }

        public CellCoord Cell { get; }

        public int Layer { get; }

        public List<int> ItemIndexes { get; }
    }

    /// <summary>An object that sticks out of the cell its centre is in.</summary>
    public sealed class SplitCrossing
    {
        public SplitCrossing(int itemIndex, float overshoot)
        {
            ItemIndex = itemIndex;
            Overshoot = overshoot;
        }

        public int ItemIndex { get; }

        public float Overshoot { get; }
    }

    public sealed class SplitPlan
    {
        public SplitPlan(List<SplitCell> cells, List<SplitCrossing> crossing)
        {
            Cells = cells;
            Crossing = crossing;
        }

        public List<SplitCell> Cells { get; }

        public List<SplitCrossing> Crossing { get; }

        public int ItemCount
        {
            get
            {
                var count = 0;
                for (var i = 0; i < Cells.Count; i++)
                {
                    count += Cells[i].ItemIndexes.Count;
                }

                return count;
            }
        }
    }

    /// <summary>
    /// Decides which cell and layer each object of a scene goes to: the one that holds the centre of its bounds. Objects
    /// that stick out of that cell are reported, because they vanish with it.
    /// </summary>
    public static class WorldSplitPlanner
    {
        public static SplitPlan Build(IReadOnlyList<SplitItem> items, float cellSize, float originX, float originZ, float tolerance)
        {
            if (cellSize <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(cellSize), "The cell size must be above zero.");
            }

            var cells = new List<SplitCell>();
            var lookup = new Dictionary<string, SplitCell>();
            var crossing = new List<SplitCrossing>();

            for (var i = 0; i < items.Count; i++)
            {
                var item = items[i];
                var cell = StreamingGrid.CellAt(item.CenterX, item.CenterZ, cellSize, originX, originZ);
                var key = cell.X + "/" + cell.Z + "/" + item.Layer;
                if (!lookup.TryGetValue(key, out var entry))
                {
                    entry = new SplitCell(cell, item.Layer);
                    lookup.Add(key, entry);
                    cells.Add(entry);
                }

                entry.ItemIndexes.Add(i);

                StreamingGrid.Bounds(cell, cellSize, originX, originZ, out var minX, out var minZ, out var maxX, out var maxZ);
                var overshoot = Math.Max(
                    Math.Max(minX - item.MinX, item.MaxX - maxX),
                    Math.Max(minZ - item.MinZ, item.MaxZ - maxZ));
                if (overshoot > tolerance)
                {
                    crossing.Add(new SplitCrossing(i, overshoot));
                }
            }

            cells.Sort((a, b) =>
            {
                var byX = a.Cell.X.CompareTo(b.Cell.X);
                if (byX != 0)
                {
                    return byX;
                }

                var byZ = a.Cell.Z.CompareTo(b.Cell.Z);
                return byZ != 0 ? byZ : a.Layer.CompareTo(b.Layer);
            });
            crossing.Sort((a, b) => b.Overshoot.CompareTo(a.Overshoot));
            return new SplitPlan(cells, crossing);
        }

        /// <summary>The file name of a cell scene: <c>World_x_z_Layer.unity</c>, with the sign of negative cells kept.</summary>
        public static string SceneFileName(string worldName, CellCoord cell, string layerName)
        {
            return Sanitize(worldName) + "_" + cell.X + "_" + cell.Z + "_" + Sanitize(layerName) + ".unity";
        }

        private static string Sanitize(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return "World";
            }

            var chars = value.Trim().ToCharArray();
            for (var i = 0; i < chars.Length; i++)
            {
                if (!char.IsLetterOrDigit(chars[i]) && chars[i] != '-')
                {
                    chars[i] = '-';
                }
            }

            return new string(chars);
        }
    }
}
