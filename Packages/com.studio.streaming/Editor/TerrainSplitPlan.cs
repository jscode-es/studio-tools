using System;
using System.Collections.Generic;
using System.Globalization;

namespace Studio.Editor.Modules.Streaming
{
    /// <summary>
    /// The numbers behind splitting one big terrain into square tiles: what resolution each tile needs and whether the
    /// terrain can be cut exactly. A tile of N samples shares its edge samples with its neighbours, so the source
    /// heightmap must be <c>tiles x (tileResolution - 1) + 1</c> samples wide.
    /// </summary>
    public sealed class TerrainSplitPlan
    {
        private TerrainSplitPlan(bool valid, int tiles, int tileHeightRes, int tileAlphaRes, float tileSize, List<string> problems, List<string> notes)
        {
            IsValid = valid;
            Tiles = tiles;
            TileHeightmapResolution = tileHeightRes;
            TileAlphamapResolution = tileAlphaRes;
            TileSize = tileSize;
            Problems = problems;
            Notes = notes;
        }

        public bool IsValid { get; }

        public int Tiles { get; }

        public int TileHeightmapResolution { get; }

        public int TileAlphamapResolution { get; }

        /// <summary>Side of one tile, in metres.</summary>
        public float TileSize { get; }

        /// <summary>Why the terrain cannot be split like this. Empty when valid.</summary>
        public List<string> Problems { get; }

        /// <summary>Things worth knowing before splitting.</summary>
        public List<string> Notes { get; }

        public int TileCount => Tiles * Tiles;

        public int HeightOffset(int tile) => tile * (TileHeightmapResolution - 1);

        public int AlphaOffset(int tile) => tile * TileAlphamapResolution;

        public static TerrainSplitPlan Create(int heightmapResolution, int alphamapResolution, float sizeX, float sizeZ, int tilesPerSide, float cellSize)
        {
            var problems = new List<string>();
            var notes = new List<string>();

            if (tilesPerSide < 2 || tilesPerSide > 16)
            {
                problems.Add("Tiles per side must be between 2 and 16.");
            }

            if (Math.Abs(sizeX - sizeZ) > 0.01f)
            {
                problems.Add("The terrain is not square (" + Format(sizeX) + " x " + Format(sizeZ) + " m). Only square terrains are split.");
            }

            var tileHeightRes = 0;
            var tileAlphaRes = 0;
            var tileSize = tilesPerSide > 0 ? sizeX / tilesPerSide : 0f;

            if (tilesPerSide >= 2)
            {
                if ((heightmapResolution - 1) % tilesPerSide != 0)
                {
                    problems.Add("The heightmap resolution (" + heightmapResolution + ") minus one must divide by " + tilesPerSide + " so every tile gets whole samples.");
                }
                else
                {
                    tileHeightRes = (heightmapResolution - 1) / tilesPerSide + 1;
                    if (!IsPowerOfTwoPlusOne(tileHeightRes) || tileHeightRes < 33)
                    {
                        problems.Add("Each tile would have a " + tileHeightRes + " heightmap, but Unity needs a power of two plus one (33, 65, 129...), at least 33.");
                    }
                }

                if (alphamapResolution % tilesPerSide != 0)
                {
                    problems.Add("The alphamap resolution (" + alphamapResolution + ") must divide by " + tilesPerSide + ".");
                }
                else
                {
                    tileAlphaRes = alphamapResolution / tilesPerSide;
                    if (!IsPowerOfTwo(tileAlphaRes) || tileAlphaRes < 16)
                    {
                        problems.Add("Each tile would have a " + tileAlphaRes + " alphamap, but Unity needs a power of two, at least 16.");
                    }
                }
            }

            if (cellSize > 0f && tileSize > 0f && Math.Abs(tileSize - cellSize) > 0.01f)
            {
                notes.Add("A tile is " + Format(tileSize) + " m wide and the cells are " + Format(cellSize) + " m. They line up best when both are the same.");
            }

            notes.Add("Trees, grass and detail layers are not copied. Paint them again on the tiles.");
            notes.Add("The original terrain is hidden, not deleted, so you can go back.");

            return new TerrainSplitPlan(problems.Count == 0, tilesPerSide, tileHeightRes, tileAlphaRes, tileSize, problems, notes);
        }

        private static bool IsPowerOfTwo(int value)
        {
            return value > 0 && (value & (value - 1)) == 0;
        }

        private static bool IsPowerOfTwoPlusOne(int value)
        {
            return value > 1 && IsPowerOfTwo(value - 1);
        }

        private static string Format(float value)
        {
            return value.ToString("0.##", CultureInfo.InvariantCulture);
        }
    }
}
