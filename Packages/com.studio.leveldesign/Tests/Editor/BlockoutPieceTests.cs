using NUnit.Framework;
using Studio.Runtime.LevelDesign;
using UnityEngine;

namespace Studio.Editor.Modules.LevelDesign.Tests
{
    public sealed class BlockoutPieceTests
    {
        private GameObject _gameObject;

        [SetUp]
        public void SetUp()
        {
            _gameObject = new GameObject("Blockout test piece", typeof(BlockoutPiece));
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_gameObject);
        }

        [Test]
        public void NewPiece_BuildsItsMesh()
        {
            var piece = _gameObject.GetComponent<BlockoutPiece>();

            Assert.IsNotNull(piece.Mesh);
            Assert.AreSame(piece.Mesh, _gameObject.GetComponent<MeshFilter>().sharedMesh);
        }

        [Test]
        public void Configure_ResizesTheMeshToTheRealSize()
        {
            var piece = _gameObject.GetComponent<BlockoutPiece>();

            piece.Configure(BlockoutShape.Box, new Vector3(6f, 2f, 3f));

            var bounds = piece.Mesh.bounds;
            Assert.AreEqual(6f, bounds.size.x, 0.001f);
            Assert.AreEqual(2f, bounds.size.y, 0.001f);
            Assert.AreEqual(3f, bounds.size.z, 0.001f);
        }

        [Test]
        public void SolidPiece_GetsAMeshCollider()
        {
            var piece = _gameObject.GetComponent<BlockoutPiece>();

            piece.Role = BlockoutRole.Wall;

            var collider = _gameObject.GetComponent<MeshCollider>();
            Assert.IsNotNull(collider);
            Assert.AreSame(piece.Mesh, collider.sharedMesh);
        }

        [Test]
        public void Zone_GetsATriggerBoxInsteadOfAMeshCollider()
        {
            var piece = _gameObject.GetComponent<BlockoutPiece>();
            piece.Configure(BlockoutShape.Box, new Vector3(6f, 3f, 6f));

            piece.Role = BlockoutRole.Zone;

            var box = _gameObject.GetComponent<BoxCollider>();
            Assert.IsNotNull(box);
            Assert.IsTrue(box.isTrigger);
            Assert.AreEqual(new Vector3(6f, 3f, 6f), box.size);
            Assert.AreEqual(new Vector3(0f, 1.5f, 0f), box.center);
            Assert.IsNull(_gameObject.GetComponent<MeshCollider>());
        }

        [Test]
        public void TurningTheColliderOff_RemovesIt()
        {
            var piece = _gameObject.GetComponent<BlockoutPiece>();

            piece.GenerateCollider = false;

            Assert.IsNull(_gameObject.GetComponent<Collider>());
        }

        [Test]
        public void CustomColour_ReachesTheRendererWithoutCreatingAMaterial()
        {
            var piece = _gameObject.GetComponent<BlockoutPiece>();
            var renderer = _gameObject.GetComponent<MeshRenderer>();

            piece.SetCustomColor(Color.red);

            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            Assert.AreEqual(Color.red, block.GetColor("_BaseColor"));
            Assert.IsTrue(piece.UseCustomColor);
        }

        [Test]
        public void WorldSize_TakesTheTransformScaleIntoAccount()
        {
            var piece = _gameObject.GetComponent<BlockoutPiece>();
            piece.Configure(BlockoutShape.Box, new Vector3(2f, 2f, 2f));

            _gameObject.transform.localScale = new Vector3(2f, 1f, 0.5f);

            Assert.AreEqual(new Vector3(4f, 2f, 1f), piece.WorldSize);
        }

        [Test]
        public void DisablingThePiece_ReleasesItsMesh()
        {
            var piece = _gameObject.GetComponent<BlockoutPiece>();

            piece.enabled = false;

            Assert.IsNull(piece.Mesh);
            Assert.IsNull(_gameObject.GetComponent<MeshFilter>().sharedMesh);
        }

        [Test]
        public void Stairs_RebuildWhenTheStepCountChanges()
        {
            var piece = _gameObject.GetComponent<BlockoutPiece>();
            piece.Configure(BlockoutShape.Stairs, new Vector3(2f, 2f, 4f));
            piece.SetSteps(4);
            var fewSteps = piece.Mesh.vertexCount;

            piece.SetSteps(12);

            Assert.Greater(piece.Mesh.vertexCount, fewSteps);
        }
    }
}
