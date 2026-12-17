using NUnit.Framework;
using Studio.Runtime.Controller;
using UnityEngine;

namespace Studio.Editor.Modules.PlayerControl.Tests
{
    public sealed class MotorSimulatorTests
    {
        private const float Dt = 1f / 60f;

        private static MotorInput Idle => new MotorInput { CanStand = true };

        private static MotorInput Walking
        {
            get
            {
                var input = Idle;
                input.DesiredDirection = Vector3.forward;
                return input;
            }
        }

        private static void Run(MotorSimulator motor, MotorInput input, GroundInfo ground, int steps)
        {
            for (var i = 0; i < steps; i++)
            {
                motor.Step(input, ground, Dt);
            }
        }

        [Test]
        public void Walking_ReachesTheWalkSpeed()
        {
            var settings = new MovementSettings();
            var motor = new MotorSimulator(settings);

            Run(motor, Walking, GroundInfo.Flat, 60);

            Assert.AreEqual(settings.WalkSpeed, motor.Horizontal.magnitude, 0.01f);
        }

        [Test]
        public void Sprinting_ReachesTheRunSpeed()
        {
            var settings = new MovementSettings();
            var motor = new MotorSimulator(settings);
            var input = Walking;
            input.Sprint = true;

            Run(motor, input, GroundInfo.Flat, 60);

            Assert.AreEqual(settings.RunSpeed, motor.Horizontal.magnitude, 0.01f);
        }

        [Test]
        public void Sprinting_IsIgnoredWhenRunningIsOff()
        {
            var settings = new MovementSettings { CanRun = false };
            var motor = new MotorSimulator(settings);
            var input = Walking;
            input.Sprint = true;

            Run(motor, input, GroundInfo.Flat, 60);

            Assert.AreEqual(settings.WalkSpeed, motor.Horizontal.magnitude, 0.01f);
        }

        [Test]
        public void Crouching_UsesTheCrouchSpeed()
        {
            var settings = new MovementSettings();
            var motor = new MotorSimulator(settings);
            var input = Walking;
            input.Crouch = true;

            Run(motor, input, GroundInfo.Flat, 60);

            Assert.IsTrue(motor.Crouching);
            Assert.AreEqual(settings.CrouchSpeed, motor.Horizontal.magnitude, 0.01f);
        }

        [Test]
        public void Crouching_StaysDownWhileThereIsNoRoomToStand()
        {
            var motor = new MotorSimulator(new MovementSettings());
            var crouch = Idle;
            crouch.Crouch = true;
            Run(motor, crouch, GroundInfo.Flat, 3);

            var blocked = Idle;
            blocked.CanStand = false;
            Run(motor, blocked, GroundInfo.Flat, 3);
            Assert.IsTrue(motor.Crouching, "There is a ceiling above.");

            Run(motor, Idle, GroundInfo.Flat, 3);
            Assert.IsFalse(motor.Crouching, "The ceiling is gone.");
        }

        [Test]
        public void Crouching_IsIgnoredWhenCrouchingIsOff()
        {
            var motor = new MotorSimulator(new MovementSettings { CanCrouch = false });
            var crouch = Idle;
            crouch.Crouch = true;

            Run(motor, crouch, GroundInfo.Flat, 5);

            Assert.IsFalse(motor.Crouching);
        }

        [Test]
        public void WithoutInput_ThePlayerComesToAStop()
        {
            var motor = new MotorSimulator(new MovementSettings());
            Run(motor, Walking, GroundInfo.Flat, 60);

            Run(motor, Idle, GroundInfo.Flat, 60);

            Assert.AreEqual(0f, motor.Horizontal.magnitude, 0.001f);
        }

        [Test]
        public void OnTheGround_ThePlayerIsPressedLightlyIntoIt()
        {
            var settings = new MovementSettings();
            var motor = new MotorSimulator(settings);

            Run(motor, Idle, GroundInfo.Flat, 5);

            Assert.IsTrue(motor.Grounded);
            Assert.AreEqual(-settings.GroundStickSpeed, motor.Vertical, 0.001f);
        }

        [Test]
        public void InTheAir_ThePlayerFallsUntilTheMaximumSpeed()
        {
            var settings = new MovementSettings();
            var motor = new MotorSimulator(settings);

            Run(motor, Idle, GroundInfo.InAir, 600);

            Assert.IsFalse(motor.Grounded);
            Assert.AreEqual(-settings.MaxFallSpeed, motor.Vertical, 0.001f);
        }

        [Test]
        public void Jumping_ReachesTheConfiguredHeight()
        {
            var settings = new MovementSettings();
            var apex = SimulateJump(settings, holdJump: true, holdSteps: 1000);

            Assert.AreEqual(settings.JumpHeight, apex, settings.JumpHeight * 0.1f);
        }

        [Test]
        public void ReleasingTheButtonEarly_MakesAShorterJump()
        {
            var settings = new MovementSettings();
            var full = SimulateJump(settings, holdJump: true, holdSteps: 1000);
            var shortJump = SimulateJump(settings, holdJump: true, holdSteps: 3);

            Assert.Less(shortJump, full - 0.3f);
        }

        [Test]
        public void Jumping_ReportsTheJumpOnce()
        {
            var motor = new MotorSimulator(new MovementSettings());
            Run(motor, Idle, GroundInfo.Flat, 3);
            var press = Idle;
            press.JumpPressed = true;
            press.JumpHeld = true;

            var first = motor.Step(press, GroundInfo.Flat, Dt);
            var second = motor.Step(press, GroundInfo.Flat, Dt);

            Assert.IsTrue(first.Jumped);
            Assert.IsFalse(second.Jumped);
            Assert.IsTrue(motor.Jumping);
        }

        [Test]
        public void ARisingPlayer_IsNotGroundedEvenIfTheProbeSeesTheFloor()
        {
            var motor = new MotorSimulator(new MovementSettings());
            Run(motor, Idle, GroundInfo.Flat, 3);
            var press = Idle;
            press.JumpPressed = true;
            motor.Step(press, GroundInfo.Flat, Dt);

            motor.Step(Idle, GroundInfo.Flat, Dt);

            Assert.IsFalse(motor.Grounded);
        }

        [Test]
        public void CoyoteTime_AllowsAJumpJustAfterLeavingTheLedge()
        {
            var motor = new MotorSimulator(new MovementSettings());
            Run(motor, Idle, GroundInfo.Flat, 3);
            Run(motor, Idle, GroundInfo.InAir, 3);

            var press = Idle;
            press.JumpPressed = true;
            var result = motor.Step(press, GroundInfo.InAir, Dt);

            Assert.IsTrue(result.Jumped);
        }

        [Test]
        public void CoyoteTime_ExpiresAfterAWhile()
        {
            var motor = new MotorSimulator(new MovementSettings());
            Run(motor, Idle, GroundInfo.Flat, 3);
            Run(motor, Idle, GroundInfo.InAir, 20);

            var press = Idle;
            press.JumpPressed = true;
            var result = motor.Step(press, GroundInfo.InAir, Dt);

            Assert.IsFalse(result.Jumped);
        }

        [Test]
        public void JumpBuffer_RemembersAPressMadeJustBeforeLanding()
        {
            var motor = new MotorSimulator(new MovementSettings());
            Run(motor, Idle, GroundInfo.InAir, 30);
            var press = Idle;
            press.JumpPressed = true;
            Assert.IsFalse(motor.Step(press, GroundInfo.InAir, Dt).Jumped);
            Run(motor, Idle, GroundInfo.InAir, 2);

            var landing = motor.Step(Idle, GroundInfo.Flat, Dt);

            Assert.IsTrue(landing.Landed);
            Assert.IsTrue(landing.Jumped);
        }

        [Test]
        public void AirJumps_AreLimitedByTheSettings()
        {
            var motor = new MotorSimulator(new MovementSettings { MaxAirJumps = 1 });
            Run(motor, Idle, GroundInfo.Flat, 3);
            var press = Idle;
            press.JumpPressed = true;
            press.JumpHeld = true;
            var held = Idle;
            held.JumpHeld = true;

            Assert.IsTrue(motor.Step(press, GroundInfo.Flat, Dt).Jumped, "Ground jump");
            Run(motor, held, GroundInfo.InAir, 3);
            Assert.IsTrue(motor.Step(press, GroundInfo.InAir, Dt).Jumped, "Air jump");
            Run(motor, held, GroundInfo.InAir, 3);
            Assert.IsFalse(motor.Step(press, GroundInfo.InAir, Dt).Jumped, "No third jump");
        }

        [Test]
        public void Landing_IsReportedAfterARealFall()
        {
            var motor = new MotorSimulator(new MovementSettings());
            Run(motor, Idle, GroundInfo.InAir, 40);

            var result = motor.Step(Idle, GroundInfo.Flat, Dt);

            Assert.IsTrue(result.Landed);
        }

        [Test]
        public void Walking_OnFlatGround_DoesNotReportLandings()
        {
            var motor = new MotorSimulator(new MovementSettings());
            var landings = 0;
            for (var i = 0; i < 120; i++)
            {
                if (motor.Step(Walking, GroundInfo.Flat, Dt).Landed)
                {
                    landings++;
                }
            }

            Assert.AreEqual(0, landings);
        }

        [Test]
        public void ASlopeTooSteep_MakesThePlayerSlideDownhill()
        {
            var motor = new MotorSimulator(new MovementSettings { MaxSlopeAngle = 45f });
            var steep = new GroundInfo(true, Quaternion.Euler(60f, 0f, 0f) * Vector3.up);

            Run(motor, Idle, steep, 30);

            Assert.IsTrue(motor.Sliding);
            Assert.Greater(motor.Horizontal.z, 1f, "The surface goes down towards +Z.");
        }

        [Test]
        public void ASlopeTooSteep_DoesNotAllowJumping()
        {
            var motor = new MotorSimulator(new MovementSettings { MaxSlopeAngle = 45f });
            var steep = new GroundInfo(true, Quaternion.Euler(60f, 0f, 0f) * Vector3.up);
            Run(motor, Idle, steep, 5);
            var press = Idle;
            press.JumpPressed = true;

            var result = motor.Step(press, steep, Dt);

            Assert.IsFalse(result.Jumped);
        }

        [Test]
        public void AWalkableSlope_DoesNotSlide()
        {
            var motor = new MotorSimulator(new MovementSettings { MaxSlopeAngle = 45f });
            var gentle = new GroundInfo(true, Quaternion.Euler(20f, 0f, 0f) * Vector3.up);

            Run(motor, Idle, gentle, 30);

            Assert.IsFalse(motor.Sliding);
            Assert.AreEqual(0f, motor.Horizontal.magnitude, 0.001f);
        }

        [Test]
        public void Reset_StopsEverything()
        {
            var motor = new MotorSimulator(new MovementSettings());
            Run(motor, Walking, GroundInfo.Flat, 30);

            motor.Reset();

            Assert.AreEqual(0f, motor.Horizontal.magnitude);
            Assert.AreEqual(0f, motor.Vertical);
            Assert.IsFalse(motor.Grounded);
        }

        /// <summary>Jumps once and returns how high the player gets. The ground is "seen" only while the feet touch it.</summary>
        private static float SimulateJump(MovementSettings settings, bool holdJump, int holdSteps)
        {
            var motor = new MotorSimulator(settings);
            Run(motor, Idle, GroundInfo.Flat, 5);

            var height = 0f;
            var apex = 0f;
            var press = Idle;
            press.JumpPressed = true;
            press.JumpHeld = holdJump;

            var result = motor.Step(press, GroundInfo.Flat, Dt);
            height += result.Velocity.y * Dt;

            for (var i = 0; i < 600; i++)
            {
                var input = Idle;
                input.JumpHeld = holdJump && i < holdSteps;
                var ground = height <= 0.0001f ? GroundInfo.Flat : GroundInfo.InAir;
                result = motor.Step(input, ground, Dt);
                height += result.Velocity.y * Dt;
                apex = Mathf.Max(apex, height);

                if (i > 10 && height <= 0f)
                {
                    break;
                }
            }

            return apex;
        }
    }
}
