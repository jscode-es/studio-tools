using NUnit.Framework;
using Studio.Runtime.Controller;
using UnityEngine;

namespace Studio.Editor.Modules.PlayerControl.Tests
{
    public sealed class CinemachineTests
    {
        private GameObject _cameraObject;
        private ControllerProfile _profile;
        private PlayerController _player;

        [TearDown]
        public void TearDown()
        {
            if (_cameraObject != null)
            {
                Object.DestroyImmediate(_cameraObject);
            }

            if (_player != null)
            {
                Object.DestroyImmediate(_player.gameObject);
            }

            if (_profile != null)
            {
                Object.DestroyImmediate(_profile);
            }
        }

        private PlayerCamera NewPlayerCamera()
        {
            _cameraObject = new GameObject("Test camera");
            _cameraObject.AddComponent<Camera>();
            return _cameraObject.AddComponent<PlayerCamera>();
        }

        [Test]
        public void PlayerCamera_PlacesTheCameraByDefault()
        {
            var playerCamera = NewPlayerCamera();

            Assert.IsTrue(playerCamera.DrivesCamera);
        }

        [Test]
        public void PlayerCamera_CanHandTheCameraOverAndTakeItBack()
        {
            var playerCamera = NewPlayerCamera();

            playerCamera.SetDrivesCamera(false);
            Assert.IsFalse(playerCamera.DrivesCamera);

            playerCamera.SetDrivesCamera(true);
            Assert.IsTrue(playerCamera.DrivesCamera);
        }

        [Test]
        public void PlayerCamera_TheLookRotationStartsLevel()
        {
            var playerCamera = NewPlayerCamera();

            Assert.AreEqual(0f, Quaternion.Angle(Quaternion.identity, playerCamera.LookRotation), 0.001f);
        }

        [Test]
        public void Bridge_WithoutCinemachine_SaysSoAndChangesNothing()
        {
            if (CinemachineBridge.IsAvailable)
            {
                Assert.Ignore("Cinemachine is installed in this project.");
            }

            var playerCamera = NewPlayerCamera();
            _profile = ControllerProfile.CreateDefault(PlayerKind.ThirdPerson);

            var built = CinemachineBridge.TryBuild(null, playerCamera, _profile, out var error);

            Assert.IsFalse(built);
            Assert.IsNotEmpty(error);
            Assert.IsTrue(playerCamera.DrivesCamera);
        }

        [Test]
        public void Factory_AskingForCinemachineWithoutIt_KeepsTheStudioCameraAndWarns()
        {
            if (CinemachineBridge.IsAvailable)
            {
                Assert.Ignore("Cinemachine is installed in this project.");
            }

            _profile = ControllerProfile.CreateDefault(PlayerKind.ThirdPerson);
            var reusedMainCamera = Camera.main != null;
            _player = PlayerFactory.Create(_profile, null, Vector3.zero, true, out var error);
            var playerCamera = _player != null ? _player.PlayerCamera : null;
            if (playerCamera != null)
            {
                _cameraObject = reusedMainCamera ? null : playerCamera.gameObject;
            }

            Assert.IsNull(error);
            Assert.IsNotNull(_player);
            Assert.IsNotEmpty(PlayerFactory.LastWarning);
            Assert.IsTrue(playerCamera.DrivesCamera);

            if (reusedMainCamera)
            {
                Object.DestroyImmediate(playerCamera);
            }
        }
    }
}
