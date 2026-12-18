using System;
using System.IO;
using UnityEngine;

namespace Studio.Editor.Modules.TerrainToolkit
{
    /// <summary>
    /// Compact binary form of a heightmap: two ints (rows, columns) and one 16-bit value per cell. Unity keeps
    /// terrain heights in 16 bits too, so a heightmap read from a terrain survives the round trip exactly.
    /// </summary>
    public static class TerrainHeightStorage
    {
        private const int HeaderSize = 8;
        private const int MaxSide = 8193;
        private const float Scale = 65535f;

        public static byte[] Encode(float[,] heights)
        {
            var rows = heights.GetLength(0);
            var columns = heights.GetLength(1);
            using (var stream = new MemoryStream(HeaderSize + rows * columns * 2))
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write(rows);
                writer.Write(columns);
                for (var y = 0; y < rows; y++)
                {
                    for (var x = 0; x < columns; x++)
                    {
                        writer.Write(Quantize(heights[y, x]));
                    }
                }

                writer.Flush();
                return stream.ToArray();
            }
        }

        /// <summary>Reads a heightmap written by <see cref="Encode"/>. Throws <see cref="InvalidDataException"/> for anything else.</summary>
        public static float[,] Decode(byte[] bytes)
        {
            if (bytes == null || bytes.Length < HeaderSize)
            {
                throw new InvalidDataException("The height data is empty.");
            }

            using (var stream = new MemoryStream(bytes))
            using (var reader = new BinaryReader(stream))
            {
                var rows = reader.ReadInt32();
                var columns = reader.ReadInt32();
                if (rows < 2 || columns < 2 || rows > MaxSide || columns > MaxSide)
                {
                    throw new InvalidDataException("The height data has an impossible size.");
                }

                if (bytes.Length != HeaderSize + (long)rows * columns * 2)
                {
                    throw new InvalidDataException("The height data is truncated.");
                }

                var heights = new float[rows, columns];
                for (var y = 0; y < rows; y++)
                {
                    for (var x = 0; x < columns; x++)
                    {
                        heights[y, x] = reader.ReadUInt16() / Scale;
                    }
                }

                return heights;
            }
        }

        /// <summary>
        /// A number that identifies a heightmap, to tell whether it changed. Heights are compared at the precision a
        /// terrain stores them, so a map and the same map read back from a terrain give the same number.
        /// </summary>
        public static int Checksum(float[,] heights)
        {
            unchecked
            {
                var hash = 2166136261u;
                var rows = heights.GetLength(0);
                var columns = heights.GetLength(1);
                hash = (hash ^ (uint)rows) * 16777619u;
                hash = (hash ^ (uint)columns) * 16777619u;
                for (var y = 0; y < rows; y++)
                {
                    for (var x = 0; x < columns; x++)
                    {
                        hash = (hash ^ Quantize(heights[y, x])) * 16777619u;
                    }
                }

                return (int)hash;
            }
        }

        private static ushort Quantize(float height)
        {
            return (ushort)Mathf.RoundToInt(Mathf.Clamp01(height) * Scale);
        }
    }
}
