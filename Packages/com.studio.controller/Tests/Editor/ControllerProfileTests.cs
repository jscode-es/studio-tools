using NUnit.Framework;
using Studio.Runtime.Controller;
using UnityEngine;

namespace Studio.Editor.Modules.PlayerControl.Tests
{
    public sealed class ControllerProfileTests
    {
        private ControllerProfile _profile;

        [TearDown]
        public void TearDown()
        {
            if (_profile != null)
            {
                Object.DestroyImmediate(_profile);
            }
        }

        [TestCase(PlayerKind.FirstPerson)]
        [TestCase(PlayerKind.ThirdPerson)]
        [TestCase(PlayerKind.TopDown)]
        [TestCase(PlayerKind.Isometric)]
        [TestCase(PlayerKind.SideScroller)]
        public void EveryKind_StartsWithoutProblems(PlayerKind kind)
        {
            _profile = ControllerProfile.CreateDefault(kind);

            Assert.AreEqual(kind, _profile.Kind);
            CollectionAssert.IsEmpty(_profile.FindProblems());
        }

        [Test]
        public void FirstPerson_HasEyesAtHeadHeightAndNoDistance()
        {
            _profile = ControllerProfile.CreateDefault(PlayerKind.FirstPerson);

            Assert.IsFalse(_profile.Camera.Orthographic);
            Assert.AreEqual(0f, _profile.Camera.Distance);
            Assert.Greater(_profile.Camera.PivotHeight, 1.5f);
        }

        [Test]
        public void Isometric_UsesAnOrthographicCameraAtFortyFiveDegrees()
        {
            _profile = ControllerProfile.CreateDefault(PlayerKind.Isometric);

            Assert.IsTrue(_profile.Camera.Orthographic);
            Assert.AreEqual(45f, _profile.Camera.Yaw);
        }

        [Test]
        public void TopDownAndIsometric_CannotCrouchByDefault()
        {
            Assert.IsFalse(ControllerProfile.CreateDefault(PlayerKind.TopDown).Movement.CanCrouch);
            _profile = ControllerProfile.CreateDefault(PlayerKind.Isometric);
            Assert.IsFalse(_profile.Movement.CanCrouch);
        }

        [Test]
        public void Reset_RestoresTheRecommendedValuesOfTheKind()
        {
            _profile = ControllerProfile.CreateDefault(PlayerKind.ThirdPerson);
            _profile.Movement.WalkSpeed = 99f;

            _profile.ResetToDefaults(PlayerKind.FirstPerson);

            Assert.AreEqual(PlayerKind.FirstPerson, _profile.Kind);
            Assert.AreEqual(new MovementSettings().WalkSpeed, _profile.Movement.WalkSpeed);
        }

        [Test]
        public void Problems_RunSlowerThanWalkingIsReported()
        {
            _profile = ControllerProfile.CreateDefault(PlayerKind.ThirdPerson);
            _profile.Movement.RunSpeed = 1f;

            Assert.IsNotEmpty(_profile.FindProblems());
        }

        [Test]
        public void Problems_ACameraTooCloseInThirdPersonIsReported()
        {
            _profile = ControllerProfile.CreateDefault(PlayerKind.ThirdPerson);
            _profile.Camera.Distance = 0.1f;

            Assert.IsNotEmpty(_profile.FindProblems());
        }

        [Test]
        public void Movement_ClampedKeepsValuesInRange()
        {
            var settings = new MovementSettings { AirControl = 5f, MaxAirJumps = 10, Gravity = -3f, MaxSlopeAngle = 200f };

            var clamped = settings.Clamped();

            Assert.AreEqual(1f, clamped.AirControl);
            Assert.AreEqual(3, clamped.MaxAirJumps);
            Assert.Greater(clamped.Gravity, 0f);
            Assert.AreEqual(89f, clamped.MaxSlopeAngle);
        }

        [Test]
        public void Capsule_ClampedKeepsTheCrouchInsideTheBody()
        {
            var capsule = new CapsuleSettings { Height = 1.8f, CrouchHeight = 5f, Radius = 0.5f, StepHeight = 5f };

            var clamped = capsule.Clamped();

            Assert.LessOrEqual(clamped.CrouchHeight, clamped.Height);
            Assert.GreaterOrEqual(clamped.CrouchHeight, clamped.Radius * 2f);
            Assert.LessOrEqual(clamped.StepHeight, clamped.Height - clamped.Radius * 2f);
        }
    }
}
