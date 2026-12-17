using NUnit.Framework;
using UnityEngine;

namespace Studio.Editor.Modules.TerrainToolkit.Tests
{
    public sealed class TerrainSizesTests
    {
        [TestCase(33, true)]
        [TestCase(513, true)]
        [TestCase(1025, true)]
        [TestCase(4097, true)]
        [TestCase(512, false)]
        [TestCase(1000, false)]
        [TestCase(17, false)]
        [TestCase(8193, false)]
        public void IsValidHeightmapResolution_WantsAPowerOfTwoPlusOne(int resolution, bool expected)
        {
            Assert.AreEqual(expected, TerrainSizes.IsValidHeightmapResolution(resolution));
        }

        [TestCase(500, 513)]
        [TestCase(1000, 1025)]
        [TestCase(1, 33)]
        [TestCase(99999, 4097)]
        public void NearestHeightmapResolution_ReturnsAValidOne(int wanted, int expected)
        {
            Assert.AreEqual(expected, TerrainSizes.NearestHeightmapResolution(wanted));
        }

        [Test]
        public void Presets_AreValidAndGrow()
        {
            foreach (var preset in new[] { TerrainSizePreset.Small, TerrainSizePreset.Medium, TerrainSizePreset.Large })
            {
                Assert.IsTrue(TerrainSizes.IsValidHeightmapResolution(TerrainSizes.HeightmapResolutionOf(preset)));
            }

            Assert.Less(TerrainSizes.SizeOf(TerrainSizePreset.Small).x, TerrainSizes.SizeOf(TerrainSizePreset.Large).x);
        }

        [Test]
        public void ListedResolutionsAreAllValid()
        {
            foreach (var resolution in TerrainSizes.HeightmapResolutions)
            {
                Assert.IsTrue(TerrainSizes.IsValidHeightmapResolution(resolution), resolution.ToString());
            }
        }

        [Test]
        public void SanitizeName_ProducesAFileName()
        {
            Assert.AreEqual("Terrain", TerrainFactory.SanitizeName(null));
            Assert.AreEqual("Terrain", TerrainFactory.SanitizeName("   "));
            Assert.AreEqual("Level_1", TerrainFactory.SanitizeName(" Level/1 "));
        }
    }

    public sealed class TerrainEditingTests
    {
        private TerrainData _data;
        private GameObject _terrainObject;

        [SetUp]
        public void SetUp()
        {
            _data = new TerrainData { heightmapResolution = 33 };
            _data.size = new Vector3(100f, 50f, 100f);
        }

        [TearDown]
        public void TearDown()
        {
            if (_terrainObject != null)
            {
                Object.DestroyImmediate(_terrainObject);
            }

            Object.DestroyImmediate(_data);
        }

        [Test]
        public void WriteThenRead_ReturnsTheSameHeights()
        {
            var heights = new float[33, 33];
            heights[3, 7] = 0.5f;
            heights[10, 2] = 1f;

            TerrainEditing.WriteHeights(_data, heights, "Test");
            var read = TerrainEditing.ReadHeights(_data);

            Assert.AreEqual(33, read.GetLength(0));
            Assert.AreEqual(0.5f, read[3, 7], 1e-3f);
            Assert.AreEqual(1f, read[10, 2], 1e-3f);
            Assert.AreEqual(0f, read[0, 0], 1e-3f);
        }

        [Test]
        public void FlattenOnARealTerrainDataWorks()
        {
            var heights = TerrainEditing.ReadHeights(_data);
            heights[16, 16] = 1f;
            var mask = HeightmapOps.BuildCircleMask(33, 33, TerrainEditing.SizeMeters(_data), new Vector2(50f, 50f), 20f, 0f);

            HeightmapOps.Flatten(heights, mask, 0.25f);
            TerrainEditing.WriteHeights(_data, heights, "Test");

            Assert.AreEqual(0.25f, TerrainEditing.ReadHeights(_data)[16, 16], 1e-3f);
        }

        [Test]
        public void SizeMeters_IsTheWidthAndLength()
        {
            Assert.AreEqual(new Vector2(100f, 100f), TerrainEditing.SizeMeters(_data));
        }

        [Test]
        public void ToTerrainMeters_SubtractsTheTerrainPosition()
        {
            _terrainObject = Terrain.CreateTerrainGameObject(_data);
            _terrainObject.transform.position = new Vector3(10f, 0f, 20f);

            var meters = TerrainEditing.ToTerrainMeters(_terrainObject.GetComponent<Terrain>(), new Vector3(15f, 3f, 25f));

            Assert.AreEqual(5f, meters.x, 1e-4f);
            Assert.AreEqual(5f, meters.y, 1e-4f);
        }
    }
}
