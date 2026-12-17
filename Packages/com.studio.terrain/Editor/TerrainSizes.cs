using UnityEngine;

namespace Studio.Editor.Modules.TerrainToolkit
{
    public enum TerrainSizePreset
    {
        Small,
        Medium,
        Large,
        Custom,
    }

    /// <summary>The standard terrain sizes and the resolutions Unity accepts.</summary>
    public static class TerrainSizes
    {
        public const int MinHeightmapResolution = 33;
        public const int MaxHeightmapResolution = 4097;

        public static readonly int[] HeightmapResolutions = { 129, 257, 513, 1025, 2049 };
        public static readonly int[] AlphamapResolutions = { 128, 256, 512, 1024 };

        /// <summary>Width, height and length in metres.</summary>
        public static Vector3 SizeOf(TerrainSizePreset preset)
        {
            switch (preset)
            {
                case TerrainSizePreset.Small:
                    return new Vector3(500f, 200f, 500f);
                case TerrainSizePreset.Large:
                    return new Vector3(2000f, 400f, 2000f);
                default:
                    return new Vector3(1000f, 300f, 1000f);
            }
        }

        public static int HeightmapResolutionOf(TerrainSizePreset preset)
        {
            switch (preset)
            {
                case TerrainSizePreset.Small:
                    return 513;
                case TerrainSizePreset.Large:
                    return 2049;
                default:
                    return 1025;
            }
        }

        /// <summary>Unity wants a power of two plus one (33, 65, ... 4097).</summary>
        public static bool IsValidHeightmapResolution(int resolution)
        {
            if (resolution < MinHeightmapResolution || resolution > MaxHeightmapResolution)
            {
                return false;
            }

            var cells = resolution - 1;
            return (cells & (cells - 1)) == 0;
        }

        /// <summary>The valid heightmap resolution closest to a wanted one.</summary>
        public static int NearestHeightmapResolution(int wanted)
        {
            var best = MinHeightmapResolution;
            for (var cells = MinHeightmapResolution - 1; cells + 1 <= MaxHeightmapResolution; cells *= 2)
            {
                if (Mathf.Abs(cells + 1 - wanted) < Mathf.Abs(best - wanted))
                {
                    best = cells + 1;
                }
            }

            return best;
        }
    }
}
