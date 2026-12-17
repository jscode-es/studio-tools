using NUnit.Framework;
using Studio.Runtime.Controller;
using UnityEngine;

namespace Studio.Editor.Modules.PlayerControl.Tests
{
    public sealed class PlayerMathTests
    {
        private static void AssertVector(Vector3 expected, Vector3 actual)
        {
            Assert.AreEqual(expected.x, actual.x, 0.001f, "x");
            Assert.AreEqual(expected.y, actual.y, 0.001f, "y");
            Assert.AreEqual(expected.z, actual.z, 0.001f, "z");
        }

        [Test]
        public void Forward_FollowsTheReferenceYaw()
        {
            AssertVector(Vector3.forward, PlayerMath.DesiredDirection(PlayerKind.ThirdPerson, new Vector2(0f, 1f), 0f));
            AssertVector(Vector3.right, PlayerMath.DesiredDirection(PlayerKind.ThirdPerson, new Vector2(0f, 1f), 90f));
            AssertVector(Vector3.right, PlayerMath.DesiredDirection(PlayerKind.FirstPerson, new Vector2(1f, 0f), 0f));
        }

        [Test]
        public void Diagonal_IsNeverFasterThanStraight()
        {
            var direction = PlayerMath.DesiredDirection(PlayerKind.TopDown, new Vector2(1f, 1f), 0f);

            Assert.AreEqual(1f, direction.magnitude, 0.001f);
        }

        [Test]
        public void SideScroller_OnlyMovesAlongOneAxis()
        {
            var direction = PlayerMath.DesiredDirection(PlayerKind.SideScroller, new Vector2(0.5f, 1f), 0f);

            AssertVector(new Vector3(0.5f, 0f, 0f), direction);
        }

        [Test]
        public void Isometric_MovesAlongTheDiagonalOfTheCamera()
        {
            var direction = PlayerMath.DesiredDirection(PlayerKind.Isometric, new Vector2(0f, 1f), 45f);

            Assert.AreEqual(0.7071f, direction.x, 0.001f);
            Assert.AreEqual(0.7071f, direction.z, 0.001f);
        }

        [Test]
        public void OnlyFirstPersonKeepsFacingTheCamera()
        {
            Assert.IsFalse(PlayerMath.FacesMovement(PlayerKind.FirstPerson));
            Assert.IsTrue(PlayerMath.FacesMovement(PlayerKind.ThirdPerson));
            Assert.IsTrue(PlayerMath.FacesMovement(PlayerKind.SideScroller));
        }

        [Test]
        public void Turning_StaysPutWithoutADirection()
        {
            Assert.AreEqual(30f, PlayerMath.RotateTowards(30f, Vector3.zero, 720f, 0.1f), 0.001f);
        }

        [Test]
        public void Turning_IsLimitedByTheTurnSpeed()
        {
            var yaw = PlayerMath.RotateTowards(0f, Vector3.right, 360f, 0.1f);

            Assert.AreEqual(36f, yaw, 0.001f);
        }

        [Test]
        public void Turning_ArrivesAtTheTarget()
        {
            var yaw = PlayerMath.RotateTowards(80f, Vector3.right, 720f, 1f);

            Assert.AreEqual(90f, yaw, 0.001f);
        }

        [Test]
        public void YawOf_UsesZAsZeroAndXAsNinety()
        {
            Assert.AreEqual(0f, PlayerMath.YawOf(Vector3.forward), 0.001f);
            Assert.AreEqual(90f, PlayerMath.YawOf(Vector3.right), 0.001f);
            Assert.AreEqual(-90f, PlayerMath.YawOf(Vector3.left), 0.001f);
        }
    }
}
