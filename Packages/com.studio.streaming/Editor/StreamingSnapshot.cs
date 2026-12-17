using System.Collections.Generic;

namespace Studio.Editor.Modules.Streaming
{
    /// <summary>A layer of a streaming world, as plain data.</summary>
    public sealed class LayerInfo
    {
        public LayerInfo(string name, float loadRadius, float unloadRadius)
        {
            Name = name ?? string.Empty;
            LoadRadius = loadRadius;
            UnloadRadius = unloadRadius;
        }

        public string Name { get; }

        public float LoadRadius { get; }

        public float UnloadRadius { get; }
    }

    /// <summary>One cell layer and the scene it loads.</summary>
    public sealed class CellSceneInfo
    {
        public CellSceneInfo(int x, int z, int layer, string scenePath)
        {
            X = x;
            Z = z;
            Layer = layer;
            ScenePath = scenePath ?? string.Empty;
        }

        public int X { get; }

        public int Z { get; }

        public int Layer { get; }

        public string ScenePath { get; }

        public string Label => "(" + X + "," + Z + ") layer " + Layer;
    }

    /// <summary>What the project says about a scene file.</summary>
    public sealed class SceneFileInfo
    {
        public SceneFileInfo(bool exists, bool inBuild, long bytes)
        {
            Exists = exists;
            InBuild = inBuild;
            Bytes = bytes;
        }

        public bool Exists { get; }

        public bool InBuild { get; }

        public long Bytes { get; }
    }

    /// <summary>An object that is bigger than the cell it lives in.</summary>
    public sealed class CrossingItem
    {
        public CrossingItem(string name, float overshoot)
        {
            Name = name ?? string.Empty;
            Overshoot = overshoot;
        }

        public string Name { get; }

        /// <summary>How many metres of the object stick out of the cell.</summary>
        public float Overshoot { get; }
    }

    /// <summary>What an open cell scene contains. Only scenes that are open can be inspected.</summary>
    public sealed class CellContent
    {
        public CellContent(int x, int z, int layer, string scenePath, int rootCount, List<CrossingItem> crossing)
        {
            X = x;
            Z = z;
            Layer = layer;
            ScenePath = scenePath ?? string.Empty;
            RootCount = rootCount;
            Crossing = crossing ?? new List<CrossingItem>();
        }

        public int X { get; }

        public int Z { get; }

        public int Layer { get; }

        public string ScenePath { get; }

        public int RootCount { get; }

        public List<CrossingItem> Crossing { get; }
    }

    /// <summary>
    /// A streaming world and the project facts the validator needs, as plain data, so the rules can be tested without
    /// opening a single scene.
    /// </summary>
    public sealed class StreamingSnapshot
    {
        public StreamingSnapshot(
            float cellSize,
            int maxConcurrentLoads,
            List<LayerInfo> layers,
            List<CellSceneInfo> cells,
            Dictionary<string, SceneFileInfo> files,
            List<CellContent> contents = null)
        {
            CellSize = cellSize;
            MaxConcurrentLoads = maxConcurrentLoads;
            Layers = layers ?? new List<LayerInfo>();
            Cells = cells ?? new List<CellSceneInfo>();
            Files = files ?? new Dictionary<string, SceneFileInfo>();
            Contents = contents ?? new List<CellContent>();
        }

        public float CellSize { get; }

        public int MaxConcurrentLoads { get; }

        public List<LayerInfo> Layers { get; }

        public List<CellSceneInfo> Cells { get; }

        public Dictionary<string, SceneFileInfo> Files { get; }

        public List<CellContent> Contents { get; }
    }

    /// <summary>The validator's tunable limits.</summary>
    public readonly struct StreamingRules
    {
        public StreamingRules(float enormousMegabytes, float crossingTolerance)
        {
            EnormousMegabytes = enormousMegabytes;
            CrossingTolerance = crossingTolerance;
        }

        /// <summary>A cell scene bigger than this (on disk, in MB) is flagged.</summary>
        public float EnormousMegabytes { get; }

        /// <summary>An object may stick out of its cell by this many metres before it is reported.</summary>
        public float CrossingTolerance { get; }

        public static StreamingRules Default => new StreamingRules(50f, 1f);
    }
}
