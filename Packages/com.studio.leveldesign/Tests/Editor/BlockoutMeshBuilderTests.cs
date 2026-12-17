using NUnit.Framework;
using Studio.Runtime.LevelDesign;
using UnityEngine;

namespace Studio.Editor.Modules.LevelDesign.Tests
{
    public sealed class BlockoutMeshBuilderTests
    {
        private const float Tolerance = 0.001f;

        private static BlockoutMeshData Build(BlockoutShape shape, Vector3 size, int steps = 8, int segments = 24,
            float openingWidth = 1f, float openingHeight = 2f, float openingSill = 0f)
        {
            return BlockoutMeshBuilder.Build(new BlockoutMeshParameters(shape, size, steps, segments, openingWidth, openingHeight, openingSill));
        }

        [Test]
        public void Box_HasTheVolumeOfItsSize()
        {
            var data = Build(BlockoutShape.Box, new Vector3(4f, 3f, 0.5f));

            Assert.AreEqual(4f * 3f * 0.5f, data.SignedVolume(), Tolerance);
        }

        [Test]
        public void Ramp_HasHalfTheVolumeOfItsBox()
        {
            var data = Build(BlockoutShape.Ramp, new Vector3(2f, 1f, 4f));

            Assert.AreEqual(2f * 1f * 4f / 2f, data.SignedVolume(), Tolerance);
        }

        [Test]
        public void Stairs_HaveTheVolumeOfTheirSteps()
        {
            const int steps = 10;
            var data = Build(BlockoutShape.Stairs, new Vector3(2f, 2f, 4f), steps);

            var expected = 2f * 2f * 4f * (steps + 1) / (2f * steps);
            Assert.AreEqual(expected, data.SignedVolume(), Tolerance);
        }

        [Test]
        public void Cylinder_HasTheVolumeOfItsPolygon()
        {
            const int segments = 12;
            var data = Build(BlockoutShape.Cylinder, new Vector3(1f, 3f, 1f), segments: segments);

            var polygonArea = 0.5f * segments * 0.5f * 0.5f * Mathf.Sin(2f * Mathf.PI / segments);
            Assert.AreEqual(polygonArea * 3f, data.SignedVolume(), Tolerance);
        }

        [Test]
        public void WallWithDoor_LosesTheVolumeOfTheOpening()
        {
            var data = Build(BlockoutShape.WallWithOpening, new Vector3(4f, 3f, 0.2f), openingWidth: 1.2f, openingHeight: 2.2f);

            Assert.AreEqual(4f * 3f * 0.2f - 1.2f * 2.2f * 0.2f, data.SignedVolume(), Tolerance);
        }

        [Test]
        public void WallWithWindow_LosesTheVolumeOfTheOpening()
        {
            var data = Build(BlockoutShape.WallWithOpening, new Vector3(4f, 3f, 0.2f),
                openingWidth: 1.6f, openingHeight: 1.2f, openingSill: 0.9f);

            Assert.AreEqual(4f * 3f * 0.2f - 1.6f * 1.2f * 0.2f, data.SignedVolume(), Tolerance);
        }

        [Test]
        public void EveryShape_FacesOutwards()
        {
            foreach (BlockoutShape shape in System.Enum.GetValues(typeof(BlockoutShape)))
            {
                var data = Build(shape, new Vector3(3f, 2f, 3f));

                Assert.Greater(data.SignedVolume(), 0f, $"{shape} has faces pointing inwards.");
            }
        }

        [Test]
        public void EveryShape_HasMatchingBuffersAndValidTriangles()
        {
            foreach (BlockoutShape shape in System.Enum.GetValues(typeof(BlockoutShape)))
            {
                var data = Build(shape, new Vector3(3f, 2f, 3f));

                Assert.AreEqual(data.Vertices.Count, data.Normals.Count, shape.ToString());
                Assert.AreEqual(0, data.Triangles.Count % 3, shape.ToString());
                foreach (var index in data.Triangles)
                {
                    Assert.That(index, Is.InRange(0, data.Vertices.Count - 1), shape.ToString());
                }
            }
        }

        [Test]
        public void EveryShape_PivotsAtTheCentreOfItsBase()
        {
            var size = new Vector3(3f, 2f, 5f);
            foreach (BlockoutShape shape in System.Enum.GetValues(typeof(BlockoutShape)))
            {
                var bounds = Build(shape, size).ComputeBounds();

                Assert.AreEqual(0f, bounds.min.y, Tolerance, shape.ToString());
                Assert.AreEqual(size.y, bounds.max.y, Tolerance, shape.ToString());
                Assert.AreEqual(0f, bounds.center.x, Tolerance, shape.ToString());
                Assert.AreEqual(0f, bounds.center.z, Tolerance, shape.ToString());
            }
        }

        [Test]
        public void Parameters_NeverLetTheOpeningConsumeTheWall()
        {
            var parameters = new BlockoutMeshParameters(BlockoutShape.WallWithOpening, new Vector3(2f, 3f, 0.2f), openingWidth: 10f, openingHeight: 10f);

            Assert.LessOrEqual(parameters.OpeningWidth, 2f - 2f * BlockoutMeshParameters.MinWallPart + Tolerance);
            Assert.LessOrEqual(parameters.OpeningHeight, 3f - BlockoutMeshParameters.MinWallPart + Tolerance);
        }

        [Test]
        public void Parameters_ClampSizeAndCounts()
        {
            var parameters = new BlockoutMeshParameters(BlockoutShape.Stairs, new Vector3(-1f, 0f, 2f), steps: 500, cylinderSegments: 1);

            Assert.AreEqual(BlockoutMeshParameters.MinSize, parameters.Size.x, Tolerance);
            Assert.AreEqual(BlockoutMeshParameters.MinSize, parameters.Size.y, Tolerance);
            Assert.AreEqual(BlockoutMeshParameters.MaxSteps, parameters.Steps);
            Assert.AreEqual(BlockoutMeshParameters.MinSegments, parameters.CylinderSegments);
        }
    }
}
