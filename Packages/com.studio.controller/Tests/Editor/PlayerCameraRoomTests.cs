using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Studio.Runtime.Controller;
using UnityEngine;

namespace Studio.Editor.Modules.PlayerControl.Tests
{
    /// <summary>A closed room in a single mesh seen from inside, like a cave: walls, floor and roof are one collider.</summary>
    public sealed class PlayerCameraRoomTests
    {
        private const float HalfWidth = 1.5f;
        private const float Height = 2.2f;

        // Far from anything the open scene may contain.
        private static readonly Vector3 Base = new Vector3(5000f, 5000f, 5000f);

        private readonly List<Object> _objects = new List<Object>();
        private PlayerController _player;
        private PlayerCamera _camera;
        private Renderer _visual;

        [SetUp]
        public void SetUp()
        {
            NewRoom();
            var profile = ScriptableObject.CreateInstance<ControllerProfile>();
            _objects.Add(profile);

            var player = new GameObject("Test player");
            _objects.Add(player);
            var body = player.AddComponent<CharacterController>();
            body.radius = 0.35f;
            body.height = 1.8f;
            body.center = new Vector3(0f, 0.9f, 0f);
            _player = player.AddComponent<PlayerController>();

            var visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Object.DestroyImmediate(visual.GetComponent<Collider>());
            visual.transform.SetParent(player.transform, false);
            _visual = visual.GetComponent<Renderer>();

            var camera = new GameObject("Test camera");
            _objects.Add(camera);
            camera.AddComponent<Camera>().aspect = 16f / 9f;
            _camera = camera.AddComponent<PlayerCamera>();
            _player.Configure(profile, _camera, visual.transform);
            _camera.Configure(_player, profile);
            Assert.AreEqual(PlayerKind.ThirdPerson, profile.Kind, "The test needs a third-person profile.");
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var item in _objects)
            {
                Object.DestroyImmediate(item);
            }

            _objects.Clear();
        }

        [Test]
        public void Camera_NextToAnyWall_StaysInsideTheRoomWithItsNearPlane()
        {
            const float edge = HalfWidth - 0.36f;
            foreach (var x in new[] { -edge, 0f, edge })
            {
                foreach (var z in new[] { -edge, 0f, edge })
                {
                    _player.transform.position = Base + new Vector3(x, 0.01f, z);
                    Physics.SyncTransforms();
                    for (var yaw = 0f; yaw < 360f; yaw += 15f)
                    {
                        for (var pitch = -40f; pitch <= 70f; pitch += 10f)
                        {
                            Look(yaw, pitch);
                            AssertInside($"x {x} z {z} yaw {yaw} pitch {pitch}");
                        }
                    }
                }
            }
        }

        [Test]
        public void Camera_AgainstTheBody_HidesItAndShowsItAgain()
        {
            var shadows = _visual.shadowCastingMode;
            _player.transform.position = Base + new Vector3(0f, 0.01f, -HalfWidth + 0.36f);
            Physics.SyncTransforms();
            Look(0f, 0f);
            Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly, _visual.shadowCastingMode);

            Look(180f, 0f);
            Assert.AreEqual(shadows, _visual.shadowCastingMode);
        }

        private void AssertInside(string where)
        {
            var lens = _camera.GetComponent<Camera>();
            var corners = new Vector3[4];
            lens.CalculateFrustumCorners(new Rect(0f, 0f, 1f, 1f), lens.nearClipPlane, Camera.MonoOrStereoscopicEye.Mono, corners);
            foreach (var corner in corners)
            {
                var point = lens.transform.TransformPoint(corner) - Base;
                Assert.Less(Mathf.Abs(point.x), HalfWidth, where);
                Assert.Less(Mathf.Abs(point.z), HalfWidth, where);
                Assert.Greater(point.y, 0f, where);
                Assert.Less(point.y, Height, where);
            }
        }

        private void Look(float yaw, float pitch)
        {
            const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
            var type = typeof(PlayerCamera);
            _camera.Snap();
            type.GetMethod("EnsureStarted", flags).Invoke(_camera, null);
            type.GetField("_yaw", flags).SetValue(_camera, yaw);
            type.GetField("_pitch", flags).SetValue(_camera, pitch);
            type.GetMethod("LateUpdate", flags).Invoke(_camera, null);
        }

        private void NewRoom()
        {
            var vertices = new Vector3[8];
            for (var i = 0; i < 8; i++)
            {
                vertices[i] = new Vector3((i & 1) == 0 ? -HalfWidth : HalfWidth, (i & 2) == 0 ? 0f : Height, (i & 4) == 0 ? -HalfWidth : HalfWidth);
            }

            var mesh = new Mesh { vertices = vertices };
            var triangles = new List<int>();
            foreach (var side in new[] { new[] { 0, 1, 2, 3 }, new[] { 5, 4, 7, 6 }, new[] { 4, 0, 6, 2 }, new[] { 1, 5, 3, 7 }, new[] { 4, 5, 0, 1 }, new[] { 2, 3, 6, 7 } })
            {
                AddFacingIn(triangles, vertices, side[0], side[1], side[2]);
                AddFacingIn(triangles, vertices, side[1], side[3], side[2]);
            }

            mesh.triangles = triangles.ToArray();
            _objects.Add(mesh);

            var room = new GameObject("Test room");
            _objects.Add(room);
            room.transform.position = Base;
            room.AddComponent<MeshCollider>().sharedMesh = mesh;
            Physics.SyncTransforms();
        }

        private static void AddFacingIn(List<int> triangles, Vector3[] v, int a, int b, int c)
        {
            var towardsTheMiddle = new Vector3(0f, Height * 0.5f, 0f) - v[a];
            var facesIn = Vector3.Dot(Vector3.Cross(v[b] - v[a], v[c] - v[a]), towardsTheMiddle) > 0f;
            triangles.AddRange(facesIn ? new[] { a, b, c } : new[] { a, c, b });
        }
    }
}
