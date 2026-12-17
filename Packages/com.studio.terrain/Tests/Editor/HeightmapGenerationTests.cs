using NUnit.Framework;
using UnityEngine;

namespace Studio.Editor.Modules.TerrainToolkit.Tests
{
    public sealed class HeightmapGenerationTests
    {
        private static readonly Vector2 s_size = new Vector2(500f, 500f);

        [Test]
        public void Generate_IsDeterministicForASeed()
        {
            var settings = NoiseSettings.FromPreset(NoisePreset.Hills, 42);

            var first = HeightmapGenerator.Generate(settings, 33, s_size);
            var second = HeightmapGenerator.Generate(settings, 33, s_size);

            CollectionAssert.AreEqual(first, second);
        }

        [Test]
        public void Generate_DiffersBetweenSeeds()
        {
            var first = HeightmapGenerator.Generate(NoiseSettings.FromPreset(NoisePreset.Hills, 1), 33, s_size);
            var second = HeightmapGenerator.Generate(NoiseSettings.FromPreset(NoisePreset.Hills, 2), 33, s_size);

            CollectionAssert.AreNotEqual(first, second);
        }

        [Test]
        public void Generate_ReturnsTheRequestedSizeInsideZeroOne()
        {
            var heights = HeightmapGenerator.Generate(NoiseSettings.FromPreset(NoisePreset.Mountains, 7), 33, s_size);

            Assert.AreEqual(33, heights.GetLength(0));
            Assert.AreEqual(33, heights.GetLength(1));
            HeightmapOps.MinMax(heights, out var min, out var max);
            Assert.GreaterOrEqual(min, 0f);
            Assert.LessOrEqual(max, 1f);
        }

        [Test]
        public void Generate_NeverExceedsTheHeightUsed()
        {
            var settings = NoiseSettings.FromPreset(NoisePreset.Plains, 3);
            settings.HeightScale = 0.2f;

            var heights = HeightmapGenerator.Generate(settings, 33, s_size);

            HeightmapOps.MinMax(heights, out _, out var max);
            Assert.LessOrEqual(max, 0.2f + 1e-5f);
            Assert.Greater(max, 0.1f);
        }

        [Test]
        public void Generate_AnIslandSinksTheEdges()
        {
            var settings = NoiseSettings.FromPreset(NoisePreset.Hills, 5);
            settings.EdgeFalloff = 0.4f;
            settings.HeightScale = 1f;

            var heights = HeightmapGenerator.Generate(settings, 65, s_size);

            Assert.AreEqual(0f, heights[0, 0], 1e-6f);
            Assert.AreEqual(0f, heights[0, 32], 1e-6f);
            Assert.AreEqual(0f, heights[64, 64], 1e-6f);
        }

        [Test]
        public void Generate_CanBeCancelled()
        {
            Assert.IsNull(HeightmapGenerator.Generate(NoiseSettings.FromPreset(NoisePreset.Hills, 1), 65, s_size, _ => true));
        }

        [Test]
        public void Clamped_KeepsEveryValueInRange()
        {
            var clamped = new NoiseSettings { FeatureSize = -5f, Octaves = 99, Persistence = 5f, Lacunarity = 0f, Power = 0f, HeightScale = 3f, EdgeFalloff = -1f }.Clamped();

            Assert.AreEqual(1f, clamped.FeatureSize);
            Assert.AreEqual(NoiseSettings.MaxOctaves, clamped.Octaves);
            Assert.AreEqual(1f, clamped.Persistence);
            Assert.AreEqual(1.1f, clamped.Lacunarity);
            Assert.AreEqual(0.2f, clamped.Power);
            Assert.AreEqual(1f, clamped.HeightScale);
            Assert.AreEqual(0f, clamped.EdgeFalloff);
        }

        [Test]
        public void FromPreset_MountainsAreTallerThanPlains()
        {
            Assert.Greater(NoiseSettings.FromPreset(NoisePreset.Mountains, 1).HeightScale, NoiseSettings.FromPreset(NoisePreset.Plains, 1).HeightScale);
            Assert.AreEqual(77, NoiseSettings.FromPreset(NoisePreset.Hills, 77).Seed);
        }
    }

    public sealed class HeightmapImporterTests
    {
        private static byte[] Raw(ushort[] values, bool littleEndian)
        {
            var bytes = new byte[values.Length * 2];
            for (var i = 0; i < values.Length; i++)
            {
                var low = (byte)(values[i] & 0xFF);
                var high = (byte)(values[i] >> 8);
                bytes[i * 2] = littleEndian ? low : high;
                bytes[i * 2 + 1] = littleEndian ? high : low;
            }

            return bytes;
        }

        [TestCase(true)]
        [TestCase(false)]
        public void TryReadRaw16_ReadsBothByteOrders(bool littleEndian)
        {
            var values = new ushort[] { 0, 65535, 32768, 1000, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 };

            var ok = HeightmapImporter.TryReadRaw16(Raw(values, littleEndian), littleEndian, out var heights, out var error);

            Assert.IsTrue(ok, error);
            Assert.AreEqual(4, heights.GetLength(0));
            Assert.AreEqual(0f, heights[0, 0]);
            Assert.AreEqual(1f, heights[0, 1], 1e-6f);
            Assert.AreEqual(32768 / 65535f, heights[0, 2], 1e-6f);
            Assert.AreEqual(1000 / 65535f, heights[0, 3], 1e-6f);
        }

        [Test]
        public void TryReadRaw16_RejectsFilesThatAreNotSquare()
        {
            Assert.IsFalse(HeightmapImporter.TryReadRaw16(new byte[20], true, out _, out var error));
            StringAssert.Contains("square", error);
        }

        [Test]
        public void TryReadRaw16_RejectsOddAndTinyFiles()
        {
            Assert.IsFalse(HeightmapImporter.TryReadRaw16(new byte[33], true, out _, out _));
            Assert.IsFalse(HeightmapImporter.TryReadRaw16(null, true, out _, out _));
            Assert.IsFalse(HeightmapImporter.TryReadRaw16(new byte[2], true, out _, out _));
        }

        [Test]
        public void FromValues_FillsRowsFromTheBottomAndClamps()
        {
            var heights = HeightmapImporter.FromValues(new[] { 0f, 0.5f, 2f, -1f, 0.25f, 1f }, 3, 2);

            Assert.AreEqual(2, heights.GetLength(0));
            Assert.AreEqual(3, heights.GetLength(1));
            Assert.AreEqual(0.5f, heights[0, 1]);
            Assert.AreEqual(1f, heights[0, 2]);
            Assert.AreEqual(0f, heights[1, 0]);
        }

        [Test]
        public void TryFromTexture_ReadsTheBrightness()
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            texture.SetPixels(new[] { Color.black, Color.white, Color.white, Color.black });
            texture.Apply();

            try
            {
                var ok = HeightmapImporter.TryFromTexture(texture, out var heights, out var error);

                Assert.IsTrue(ok, error);
                Assert.AreEqual(0f, heights[0, 0], 1e-3f);
                Assert.AreEqual(1f, heights[0, 1], 1e-3f);
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }

        [Test]
        public void TryFromTexture_RejectsNull()
        {
            Assert.IsFalse(HeightmapImporter.TryFromTexture(null, out _, out var error));
            Assert.IsNotEmpty(error);
        }
    }
}
