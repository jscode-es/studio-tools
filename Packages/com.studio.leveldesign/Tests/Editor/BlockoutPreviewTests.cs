using System.Linq;
using NUnit.Framework;
using Studio.Runtime.LevelDesign;
using UnityEngine;

namespace Studio.Editor.Modules.LevelDesign.Tests
{
    public sealed class BlockoutPreviewTests
    {
        private static BlockoutMeshData Box() => BlockoutMeshBuilder.Build(
            new BlockoutMeshParameters(BlockoutShape.Box, new Vector3(2f, 1f, 3f)));

        [Test]
        public void Box_ShowsThreeFaces()
        {
            var triangles = BlockoutPreviewProjector.Project(Box());

            // Three visible faces, two triangles each.
            Assert.AreEqual(6, triangles.Count);
        }

        [Test]
        public void EmptyMesh_HasNoTriangles()
        {
            Assert.IsEmpty(BlockoutPreviewProjector.Project(new BlockoutMeshData()));
        }

        [Test]
        public void EveryPreset_FitsTheUnitSquare()
        {
            foreach (var preset in BlockoutPresets.All)
            {
                var triangles = BlockoutPreviewProjector.Project(BlockoutMeshBuilder.Build(preset.ToParameters()));

                Assert.IsNotEmpty(triangles, preset.Name);
                foreach (var triangle in triangles)
                {
                    foreach (var point in new[] { triangle.A, triangle.B, triangle.C })
                    {
                        Assert.That(point.x, Is.InRange(-0.001f, 1.001f), preset.Name);
                        Assert.That(point.y, Is.InRange(-0.001f, 1.001f), preset.Name);
                    }
                }
            }
        }

        [Test]
        public void Triangles_AreSortedFromFarthestToNearest()
        {
            var triangles = BlockoutPreviewProjector.Project(BlockoutMeshBuilder.Build(
                new BlockoutMeshParameters(BlockoutShape.Stairs, new Vector3(2f, 2f, 4f), 10))).ToList();

            for (var i = 1; i < triangles.Count; i++)
            {
                Assert.GreaterOrEqual(triangles[i - 1].Depth, triangles[i].Depth);
            }
        }

        [Test]
        public void Shade_StaysInTheVisibleRange()
        {
            foreach (var triangle in BlockoutPreviewProjector.Project(Box()))
            {
                Assert.That(triangle.Shade, Is.InRange(0.5f, 1f));
            }
        }
    }

    public sealed class BlockoutDropPlacementTests
    {
        private static readonly Ray s_downRay = new Ray(new Vector3(2.4f, 5f, -1.6f), Vector3.down);

        [Test]
        public void OnTheGround_SnapsAndStandsAtZero()
        {
            var position = BlockoutDropPlacement.Resolve(s_downRay, 1f, false, Vector3.zero, Vector3.up);

            Assert.AreEqual(new Vector3(2f, 0f, -2f), position);
        }

        [Test]
        public void OnATopFace_StandsExactlyOnTheSurface()
        {
            var position = BlockoutDropPlacement.Resolve(s_downRay, 1f, true, new Vector3(2.4f, 0.2f, -1.6f), Vector3.up);

            Assert.AreEqual(2f, position.x, 0.0001f);
            Assert.AreEqual(0.2f, position.y, 0.0001f);
            Assert.AreEqual(-2f, position.z, 0.0001f);
        }

        [Test]
        public void OnASideFace_SnapsEveryAxis()
        {
            var position = BlockoutDropPlacement.Resolve(s_downRay, 1f, true, new Vector3(2.4f, 1.6f, -1.6f), Vector3.back);

            Assert.AreEqual(new Vector3(2f, 2f, -2f), position);
        }

        [Test]
        public void LookingAtTheSky_FallsBackToTheGroundLevel()
        {
            var skyRay = new Ray(new Vector3(0f, 5f, 0f), Vector3.up);

            var position = BlockoutDropPlacement.Resolve(skyRay, 1f, false, Vector3.zero, Vector3.up);

            Assert.AreEqual(0f, position.y, 0.0001f);
            Assert.AreEqual(0f, position.x, 0.0001f);
        }
    }
}
