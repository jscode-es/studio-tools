using System.Collections.Generic;
using NUnit.Framework;
using Studio.Runtime.Controller;
using UnityEngine;

namespace Studio.Editor.Modules.PlayerControl.Tests
{
    public sealed class CameraCollisionTests
    {
        private const float Radius = 0.25f;
        private const float Distance = 4f;

        // Far from anything the open scene may contain.
        private static readonly Vector3 Base = new Vector3(5000f, 5000f, 5000f);

        private readonly List<GameObject> _objects = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (var go in _objects)
            {
                Object.DestroyImmediate(go);
            }

            _objects.Clear();
        }

        [Test]
        public void TryFindObstacle_PlayerRunningTowardsTheCamera_IsNotAnObstacle()
        {
            var player = NewPlayer();
            var origin = LaggingPivot();

            Assert.IsTrue(
                Physics.SphereCast(origin, Radius, Vector3.back, out _, Distance, ~0, QueryTriggerInteraction.Ignore),
                "The scene of the test must have the player's capsule in the way.");
            Assert.IsFalse(Find(origin, player, out _));
        }

        [Test]
        public void TryFindObstacle_WallBehindThePlayer_IsFoundPastThePlayer()
        {
            var player = NewPlayer();
            NewWall(3f);

            Assert.IsTrue(Find(LaggingPivot(), player, out var distance));
            Assert.AreEqual(3f - 0.5f - Radius, distance, 0.02f);
        }

        [Test]
        public void TryFindObstacle_ColliderUnderThePlayer_IsNotAnObstacle()
        {
            var player = NewPlayer();
            NewWall(2f).transform.SetParent(player, true);
            Physics.SyncTransforms();

            Assert.IsFalse(Find(LaggingPivot(), player, out _));
        }

        [Test]
        public void TryFindObstacle_SeveralWalls_ReturnsTheNearest()
        {
            NewWall(3.5f);
            NewWall(2f);
            NewWall(3f);

            Assert.IsTrue(Find(LaggingPivot(), null, out var distance));
            Assert.AreEqual(2f - 0.5f - Radius, distance, 0.02f);
        }

        [Test]
        public void TryFindObstacle_MoreCollidersThanTheBuffer_StillReturnsTheNearest()
        {
            for (var i = 0; i < 40; i++)
            {
                NewWall(3.5f - i * 0.01f);
            }

            Assert.IsTrue(Find(LaggingPivot(), null, out var distance));
            Assert.AreEqual(3.11f - 0.5f - Radius, distance, 0.02f);
        }

        [Test]
        public void TryFindObstacle_ColliderAroundTheStart_IsSkipped()
        {
            NewWall(0f);

            Assert.IsFalse(Find(LaggingPivot(), null, out _));
        }

        private static bool Find(Vector3 origin, Transform player, out float distance)
        {
            return CameraCollision.TryFindObstacle(origin, Radius, Vector3.back, Distance, ~0, player, out distance);
        }

        /// <summary>Where the pivot is while the player runs towards the camera: over the shoulder and left behind.</summary>
        private static Vector3 LaggingPivot()
        {
            return Base + new Vector3(0.4f, 1.6f, 0f);
        }

        private Transform NewPlayer()
        {
            var go = new GameObject("Test player");
            _objects.Add(go);
            go.transform.position = Base + new Vector3(0f, 0f, -0.55f);

            var body = go.AddComponent<CharacterController>();
            body.radius = 0.35f;
            body.height = 1.8f;
            body.center = new Vector3(0f, 0.9f, 0f);
            Physics.SyncTransforms();
            return go.transform;
        }

        /// <summary>A one metre thick wall whose centre is <paramref name="behind"/> metres behind the pivot.</summary>
        private GameObject NewWall(float behind)
        {
            var go = new GameObject("Test wall");
            _objects.Add(go);
            go.transform.position = Base + new Vector3(0f, 1.6f, -behind);
            go.AddComponent<BoxCollider>().size = new Vector3(4f, 4f, 1f);
            Physics.SyncTransforms();
            return go;
        }
    }
}
