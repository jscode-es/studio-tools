using NUnit.Framework;

namespace Studio.Editor.Modules.CharacterSetup.Tests
{
    public sealed class LocomotionPlannerTests
    {
        private static LocomotionPlan Plan(params ClipRole[] roles)
        {
            return LocomotionPlanner.Plan(roles, 4f, 7f, 2f);
        }

        [Test]
        public void WithoutIdle_NothingCanBeBuilt()
        {
            var plan = Plan(ClipRole.Walk, ClipRole.Run);

            Assert.IsFalse(plan.CanBuild);
            Assert.IsNotEmpty(plan.Warnings);
        }

        [Test]
        public void IdleWalkRun_BuildsTheLocomotionBlend()
        {
            var plan = Plan(ClipRole.Idle, ClipRole.Walk, ClipRole.Run);

            Assert.IsTrue(plan.CanBuild);
            Assert.IsTrue(plan.HasWalk);
            Assert.IsTrue(plan.HasRun);
            Assert.AreEqual(4f / 7f, plan.WalkThreshold, 0.001f);
        }

        [Test]
        public void TheWalkThreshold_FollowsTheControllerSpeeds()
        {
            var plan = LocomotionPlanner.Plan(new[] { ClipRole.Idle, ClipRole.Walk, ClipRole.Run }, 3f, 6f, 1.5f);

            Assert.AreEqual(0.5f, plan.WalkThreshold, 0.001f);
            Assert.AreEqual(0.25f, plan.CrouchWalkThreshold, 0.001f);
        }

        [Test]
        public void TheThresholds_NeverLeaveTheBlendRange()
        {
            var plan = LocomotionPlanner.Plan(new[] { ClipRole.Idle }, 100f, 7f, 0f);

            Assert.AreEqual(0.95f, plan.WalkThreshold, 0.001f);
            Assert.AreEqual(0.05f, plan.CrouchWalkThreshold, 0.001f);
        }

        [Test]
        public void OnlyIdle_BuildsButWarns()
        {
            var plan = Plan(ClipRole.Idle);

            Assert.IsTrue(plan.CanBuild);
            Assert.IsNotEmpty(plan.Warnings);
        }

        [Test]
        public void ACrouchWalkWithoutCrouchIdle_IsLeftOut()
        {
            var plan = Plan(ClipRole.Idle, ClipRole.Walk, ClipRole.CrouchWalk);

            Assert.IsFalse(plan.HasCrouch);
            Assert.IsFalse(plan.HasCrouchWalk);
            Assert.IsNotEmpty(plan.Warnings);
        }

        [Test]
        public void Crouch_NeedsTheIdleAndOptionallyTheWalk()
        {
            var onlyIdle = Plan(ClipRole.Idle, ClipRole.CrouchIdle);
            var both = Plan(ClipRole.Idle, ClipRole.CrouchIdle, ClipRole.CrouchWalk);

            Assert.IsTrue(onlyIdle.HasCrouch);
            Assert.IsFalse(onlyIdle.HasCrouchWalk);
            Assert.IsTrue(both.HasCrouchWalk);
        }

        [Test]
        public void AirClips_AreDetectedOneByOne()
        {
            var plan = Plan(ClipRole.Idle, ClipRole.Jump, ClipRole.Fall, ClipRole.Land);

            Assert.IsTrue(plan.HasJump);
            Assert.IsTrue(plan.HasFall);
            Assert.IsTrue(plan.HasLand);
        }

        [Test]
        public void AJumpWithoutFall_Warns()
        {
            var plan = Plan(ClipRole.Idle, ClipRole.Walk, ClipRole.Jump);

            Assert.IsTrue(plan.Warnings.Exists(warning => warning.Contains("Fall")));
        }

        [Test]
        public void NoAirClips_Warns()
        {
            var plan = Plan(ClipRole.Idle, ClipRole.Walk, ClipRole.Run);

            Assert.IsTrue(plan.Warnings.Exists(warning => warning.Contains("air")));
        }

        [Test]
        public void Actions_AreCollectedInAFixedOrder()
        {
            var plan = Plan(ClipRole.Idle, ClipRole.Death, ClipRole.Attack, ClipRole.Interact);

            CollectionAssert.AreEqual(new[] { ClipRole.Attack, ClipRole.Death, ClipRole.Interact }, plan.Actions);
        }
    }
}
