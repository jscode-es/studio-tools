using NUnit.Framework;
using Studio.Runtime.Controller;
using UnityEngine;

namespace Studio.Editor.Modules.PlayerControl.Tests
{
    public sealed class PlayerFactoryTests
    {
        private ControllerProfile _profile;
        private PlayerController _player;
        private PlayerCamera _playerCamera;
        private bool _reusedMainCamera;
        private GameObject _stray;

        [TearDown]
        public void TearDown()
        {
            if (_player != null)
            {
                Object.DestroyImmediate(_player.gameObject);
            }

            if (_playerCamera != null)
            {
                // An existing main camera is only borrowed; a camera made by the factory goes away with the test.
                if (_reusedMainCamera)
                {
                    Object.DestroyImmediate(_playerCamera);
                }
                else
                {
                    Object.DestroyImmediate(_playerCamera.gameObject);
                }
            }

            if (_stray != null)
            {
                Object.DestroyImmediate(_stray);
            }

            if (_profile != null)
            {
                Object.DestroyImmediate(_profile);
            }
        }

        private PlayerController Create(PlayerKind kind)
        {
            _profile = ControllerProfile.CreateDefault(kind);
            _reusedMainCamera = Camera.main != null;
            _player = PlayerFactory.Create(_profile, null, Vector3.zero, out var error);
            Assert.IsNull(error);
            Assert.IsNotNull(_player);
            _playerCamera = _player.PlayerCamera;
            return _player;
        }

        [Test]
        public void Create_BuildsTheBodyInputControllerAndCamera()
        {
            var player = Create(PlayerKind.ThirdPerson);

            Assert.IsNotNull(player.GetComponent<CharacterController>());
            Assert.IsNotNull(player.GetComponent<StudioPlayerInput>());
            Assert.IsNotNull(player.PlayerCamera);
            Assert.IsNotNull(player.PlayerCamera.GetComponent<Camera>());
        }

        [Test]
        public void Create_TheCapsuleMatchesTheProfile()
        {
            var player = Create(PlayerKind.ThirdPerson);
            var body = player.GetComponent<CharacterController>();

            Assert.AreEqual(_profile.Capsule.Height, body.height, 0.001f);
            Assert.AreEqual(_profile.Capsule.Radius, body.radius, 0.001f);
            Assert.AreEqual(_profile.Capsule.Height * 0.5f, body.center.y, 0.001f);
        }

        [Test]
        public void Create_ThirdPerson_GetsAPlaceholderBody()
        {
            var player = Create(PlayerKind.ThirdPerson);

            Assert.IsNotNull(player.Visual);
            Assert.IsNull(player.Visual.GetComponent<Collider>(), "The physics belong to the CharacterController.");
        }

        [Test]
        public void Create_FirstPerson_HasNoVisualBody()
        {
            var player = Create(PlayerKind.FirstPerson);

            Assert.IsNull(player.Visual);
        }

        [Test]
        public void Create_WithoutAProfile_ReportsAnError()
        {
            var created = PlayerFactory.Create(null, null, Vector3.zero, out var error);

            Assert.IsNull(created);
            Assert.IsNotEmpty(error);
        }

        [Test]
        public void Create_RejectsAModelThatIsASceneObject()
        {
            _profile = ControllerProfile.CreateDefault(PlayerKind.ThirdPerson);
            _stray = new GameObject("Scene model");

            var created = PlayerFactory.Create(_profile, _stray, Vector3.zero, out var error);

            Assert.IsNull(created);
            Assert.IsNotEmpty(error);
        }
    }
}
