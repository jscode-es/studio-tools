using NUnit.Framework;
using Studio.Runtime.Controller;
using UnityEngine;

namespace Studio.Editor.Modules.PlayerControl.Tests
{
    public sealed class CameraMathTests
    {
        [Test]
        public void Pitch_StaysInsideTheLimits()
        {
            Assert.AreEqual(80f, CameraMath.ClampPitch(120f, -70f, 80f), 0.001f);
            Assert.AreEqual(-70f, CameraMath.ClampPitch(-120f, -70f, 80f), 0.001f);
            Assert.AreEqual(10f, CameraMath.ClampPitch(10f, -70f, 80f), 0.001f);
        }

        [Test]
        public void Orbit_PlacesTheCameraBehindThePivot()
        {
            var offset = CameraMath.OrbitOffset(0f, 0f, 5f);

            Assert.AreEqual(0f, offset.x, 0.001f);
            Assert.AreEqual(0f, offset.y, 0.001f);
            Assert.AreEqual(-5f, offset.z, 0.001f);
        }

        [Test]
        public void Orbit_WithPositivePitch_PlacesTheCameraAbove()
        {
            var offset = CameraMath.OrbitOffset(90f, 0f, 5f);

            Assert.AreEqual(5f, offset.y, 0.001f);
        }

        [Test]
        public void Damp_WithoutSmoothing_JumpsToTheTarget()
        {
            var result = CameraMath.Damp(Vector3.zero, new Vector3(4f, 0f, 0f), 0f, 0.016f);

            Assert.AreEqual(4f, result.x, 0.001f);
        }

        [Test]
        public void Damp_MovesPartOfTheWayAndNeverOvershoots()
        {
            var target = new Vector3(10f, 0f, 0f);
            var current = Vector3.zero;

            for (var i = 0; i < 5; i++)
            {
                var next = CameraMath.Damp(current, target, 0.2f, 0.016f);
                Assert.Greater(next.x, current.x);
                Assert.LessOrEqual(next.x, target.x);
                current = next;
            }

            Assert.Less(current.x, target.x);
        }

        [Test]
        public void Damp_IsTheSameWithOneBigStepOrManySmallOnes()
        {
            var target = new Vector3(10f, 0f, 0f);
            var big = CameraMath.Damp(Vector3.zero, target, 0.2f, 0.1f);

            var small = Vector3.zero;
            for (var i = 0; i < 10; i++)
            {
                small = CameraMath.Damp(small, target, 0.2f, 0.01f);
            }

            Assert.AreEqual(big.x, small.x, 0.01f);
        }

        [Test]
        public void Look_MovingTheMouseUp_LooksUp()
        {
            var settings = CameraSettings.ForKind(PlayerKind.ThirdPerson);
            var yaw = 0f;
            var pitch = 0f;

            CameraMath.ApplyLook(ref yaw, ref pitch, new Vector2(0f, 100f), Vector2.zero, settings, 0.016f);

            Assert.Less(pitch, 0f, "A negative pitch looks up.");
            Assert.AreEqual(0f, yaw, 0.001f);
        }

        [Test]
        public void Look_InvertY_Flips()
        {
            var settings = CameraSettings.ForKind(PlayerKind.ThirdPerson);
            settings.InvertY = true;
            var yaw = 0f;
            var pitch = 0f;

            CameraMath.ApplyLook(ref yaw, ref pitch, new Vector2(0f, 100f), Vector2.zero, settings, 0.016f);

            Assert.Greater(pitch, 0f);
        }

        [Test]
        public void Look_MovingTheMouseRight_TurnsRightWithTheSensitivity()
        {
            var settings = CameraSettings.ForKind(PlayerKind.ThirdPerson);
            settings.MouseSensitivity = 0.2f;
            var yaw = 0f;
            var pitch = 0f;

            CameraMath.ApplyLook(ref yaw, ref pitch, new Vector2(50f, 0f), Vector2.zero, settings, 0.016f);

            Assert.AreEqual(10f, yaw, 0.001f);
        }

        [Test]
        public void Look_TheStickTurnsAtItsOwnSpeed()
        {
            var settings = CameraSettings.ForKind(PlayerKind.ThirdPerson);
            settings.StickSpeed = 180f;
            var yaw = 0f;
            var pitch = 0f;

            CameraMath.ApplyLook(ref yaw, ref pitch, Vector2.zero, new Vector2(1f, 0f), settings, 0.5f);

            Assert.AreEqual(90f, yaw, 0.001f);
        }

        [Test]
        public void Look_PitchNeverPassesTheLimits()
        {
            var settings = CameraSettings.ForKind(PlayerKind.FirstPerson);
            var yaw = 0f;
            var pitch = 0f;

            CameraMath.ApplyLook(ref yaw, ref pitch, new Vector2(0f, 100000f), Vector2.zero, settings, 0.016f);

            Assert.AreEqual(settings.MinPitch, pitch, 0.001f);
        }

        [Test]
        public void FitDistance_WithoutAWall_KeepsTheDistance()
        {
            Assert.AreEqual(4f, CameraMath.FitDistance(4f, false, 0f, 0.3f), 0.001f);
        }

        [Test]
        public void FitDistance_WithAWall_PullsTheCameraIn()
        {
            Assert.AreEqual(1.5f, CameraMath.FitDistance(4f, true, 1.5f, 0.3f), 0.001f);
        }

        [Test]
        public void FitDistance_NeverGoesBelowTheMinimum()
        {
            Assert.AreEqual(0.3f, CameraMath.FitDistance(4f, true, 0f, 0.3f), 0.001f);
        }

        [Test]
        public void SafeHeight_IsInsideTheBody()
        {
            Assert.AreEqual(1.55f, CameraMath.SafeHeight(1.6f, 1.8f, 0.25f), 0.001f);
            Assert.AreEqual(0.95f, CameraMath.SafeHeight(1.6f, 1.2f, 0.25f), 0.001f, "Crouched.");
            Assert.AreEqual(1f, CameraMath.SafeHeight(1f, 1.8f, 0.25f), 0.001f);
        }

        [Test]
        public void SweepRadius_FitsInsideTheBody()
        {
            Assert.AreEqual(0.25f, CameraMath.SweepRadius(0.25f, 0.35f), 0.001f);
            Assert.AreEqual(0.18f, CameraMath.SweepRadius(0.25f, 0.2f), 0.001f);
        }

        [Test]
        public void Return_ComesInAtOnceAndGoesOutLittleByLittle()
        {
            Assert.AreEqual(1f, CameraMath.Return(4f, 1f, 0.2f, 0.016f), 0.001f);

            var next = CameraMath.Return(1f, 4f, 0.2f, 0.016f);
            Assert.Greater(next, 1f);
            Assert.Less(next, 2f);
        }

        [Test]
        public void MaxNearClip_KeepsTheCornersInsideTheSphere()
        {
            var near = CameraMath.MaxNearClip(0.25f, 65f, 16f / 9f);
            var tall = near * Mathf.Tan(32.5f * Mathf.Deg2Rad);

            Assert.AreEqual(0.25f, new Vector3(tall * 16f / 9f, tall, near).magnitude, 0.001f);
        }
    }
}
