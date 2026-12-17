using System;
using UnityEngine;

namespace Studio.Editor.Modules.TerrainToolkit
{
    /// <summary>Turns external heightmaps (RAW 16-bit files, grayscale textures) into the toolkit's heightmap format.</summary>
    public static class HeightmapImporter
    {
        /// <summary>
        /// Reads a square RAW file of unsigned 16-bit values. The size comes from the file length (for example 2,098,178
        /// bytes is 1025 x 1025). Windows tools write little-endian, Mac tools usually big-endian.
        /// </summary>
        public static bool TryReadRaw16(byte[] data, bool littleEndian, out float[,] heights, out string error)
        {
            heights = null;
            if (data == null || data.Length < 8)
            {
                error = "The file is empty or too small to be a heightmap.";
                return false;
            }

            if (data.Length % 2 != 0)
            {
                error = "The file does not hold 16-bit values (its length is odd).";
                return false;
            }

            var count = data.Length / 2;
            var resolution = (int)Math.Round(Math.Sqrt(count));
            if (resolution * resolution != count)
            {
                error = $"The file holds {count} values, which is not a square heightmap.";
                return false;
            }

            heights = new float[resolution, resolution];
            var index = 0;
            for (var y = 0; y < resolution; y++)
            {
                for (var x = 0; x < resolution; x++)
                {
                    var low = littleEndian ? data[index] : data[index + 1];
                    var high = littleEndian ? data[index + 1] : data[index];
                    heights[y, x] = ((high << 8) | low) / 65535f;
                    index += 2;
                }
            }

            error = null;
            return true;
        }

        /// <summary>Builds a heightmap from a row-major list of values from 0 to 1, bottom row first (like a Unity texture).</summary>
        public static float[,] FromValues(float[] values, int width, int height)
        {
            var heights = new float[height, width];
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    heights[y, x] = Mathf.Clamp01(values[y * width + x]);
                }
            }

            return heights;
        }

        /// <summary>Reads the brightness of a readable texture. An 8-bit image gives visible steps: prefer a 16-bit RAW file.</summary>
        public static bool TryFromTexture(Texture2D texture, out float[,] heights, out string error)
        {
            heights = null;
            if (texture == null)
            {
                error = "There is no texture.";
                return false;
            }

            if (!texture.isReadable)
            {
                error = $"The texture '{texture.name}' is not readable. Enable Read/Write in its import settings.";
                return false;
            }

            var pixels = texture.GetPixels();
            var values = new float[pixels.Length];
            for (var i = 0; i < pixels.Length; i++)
            {
                values[i] = pixels[i].grayscale;
            }

            heights = FromValues(values, texture.width, texture.height);
            error = null;
            return true;
        }
    }
}
