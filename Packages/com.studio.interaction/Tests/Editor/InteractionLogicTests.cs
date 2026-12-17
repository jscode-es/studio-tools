using NUnit.Framework;
using Studio.Runtime.Interaction;

namespace Studio.Editor.Modules.InteractionSystem.Tests
{
    public sealed class HoldTrackerTests
    {
        [Test]
        public void WithoutDuration_CompletesOnTheFrameThePressStarts()
        {
            var hold = new HoldTracker(0f);

            Assert.IsFalse(hold.Update(false, 0.016f));
            Assert.IsTrue(hold.Update(true, 0.016f));
            Assert.IsFalse(hold.Update(true, 0.016f), "A held button must not complete again.");
        }

        [Test]
        public void WithoutDuration_CompletesAgainAfterRelease()
        {
            var hold = new HoldTracker(0f);

            Assert.IsTrue(hold.Update(true, 0.016f));
            hold.Update(false, 0.016f);

            Assert.IsTrue(hold.Update(true, 0.016f));
        }

        [Test]
        public void WithDuration_CompletesOnceTheTimeHasPassed()
        {
            var hold = new HoldTracker(1f);

            Assert.IsFalse(hold.Update(true, 0.4f));
            Assert.AreEqual(0.4f, hold.Progress, 0.001f);
            Assert.IsFalse(hold.Update(true, 0.4f));
            Assert.IsTrue(hold.Update(true, 0.4f));
            Assert.AreEqual(1f, hold.Progress, 0.001f);
        }

        [Test]
        public void WithDuration_ReleasingEarlyResetsTheProgress()
        {
            var hold = new HoldTracker(1f);

            hold.Update(true, 0.6f);
            hold.Update(false, 0.016f);

            Assert.AreEqual(0f, hold.Progress, 0.001f);
            Assert.IsFalse(hold.Update(true, 0.6f));
        }

        [Test]
        public void WithDuration_DoesNotCompleteTwiceWhileHeld()
        {
            var hold = new HoldTracker(0.5f);

            Assert.IsTrue(hold.Update(true, 0.6f));
            Assert.IsFalse(hold.Update(true, 0.6f));
        }

        [Test]
        public void BlockUntilReleased_IgnoresTheButtonThatWasAlreadyDown()
        {
            var hold = new HoldTracker(0f);
            hold.BlockUntilReleased();

            Assert.IsFalse(hold.Update(true, 0.016f));
            Assert.IsFalse(hold.Update(true, 0.016f));

            hold.Update(false, 0.016f);
            Assert.IsTrue(hold.Update(true, 0.016f));
        }

        [Test]
        public void Configure_ForgetsTheGestureInProgress()
        {
            var hold = new HoldTracker(1f);
            hold.Update(true, 0.5f);

            hold.Configure(2f);

            Assert.AreEqual(2f, hold.Duration, 0.001f);
            Assert.AreEqual(0f, hold.Progress, 0.001f);
        }
    }

    public sealed class InteractionScoringTests
    {
        [Test]
        public void TooFar_IsRejected()
        {
            Assert.IsFalse(InteractionScoring.TryScore(3.1f, 3f, 0f, 180f, 0, out _));
        }

        [Test]
        public void OutsideTheCone_IsRejected()
        {
            Assert.IsFalse(InteractionScoring.TryScore(1f, 3f, 120f, 90f, 0, out _));
        }

        [Test]
        public void Nearer_ScoresHigher()
        {
            InteractionScoring.TryScore(1f, 3f, 0f, 90f, 0, out var near);
            InteractionScoring.TryScore(2f, 3f, 0f, 90f, 0, out var far);

            Assert.Greater(near, far);
        }

        [Test]
        public void MoreCentred_ScoresHigher()
        {
            InteractionScoring.TryScore(2f, 3f, 5f, 90f, 0, out var centred);
            InteractionScoring.TryScore(2f, 3f, 60f, 90f, 0, out var aside);

            Assert.Greater(centred, aside);
        }

        [Test]
        public void HigherPriority_BeatsDistanceAndAngle()
        {
            InteractionScoring.TryScore(0.1f, 3f, 0f, 90f, 0, out var close);
            InteractionScoring.TryScore(2.9f, 3f, 80f, 90f, 1, out var important);

            Assert.Greater(important, close);
        }

        [Test]
        public void ConeOf180_AcceptsAnyDirection()
        {
            Assert.IsTrue(InteractionScoring.TryScore(1f, 3f, 179f, 180f, 0, out _));
        }
    }

    public sealed class KeySetTests
    {
        [Test]
        public void Add_TrimsAndIgnoresBlankNames()
        {
            var keys = new KeySet();

            Assert.IsTrue(keys.Add("  Red Key "));
            Assert.IsFalse(keys.Add("   "));
            Assert.IsFalse(keys.Add(null));

            Assert.AreEqual(1, keys.Count);
            Assert.IsTrue(keys.Has("Red Key"));
        }

        [Test]
        public void HasAll_IgnoresEmptyRequirements()
        {
            var keys = new KeySet();
            keys.Add("A");

            Assert.IsTrue(keys.HasAll(new[] { "A", "", "  " }));
            Assert.IsTrue(keys.HasAll(null));
            Assert.IsTrue(keys.HasAll(new string[0]));
        }

        [Test]
        public void FirstMissing_ReturnsTheKeyThePlayerLacks()
        {
            var keys = new KeySet();
            keys.Add("A");

            Assert.AreEqual("B", keys.FirstMissing(new[] { "A", "B", "C" }));
            Assert.AreEqual(string.Empty, keys.FirstMissing(new[] { "A" }));
        }

        [Test]
        public void Remove_TakesTheKeyAway()
        {
            var keys = new KeySet();
            keys.Add("A");

            Assert.IsTrue(keys.Remove("A"));
            Assert.IsFalse(keys.Has("A"));
        }
    }

    public sealed class InteractionPromptsTests
    {
        [TestCase(InteractionKind.Door, false, "Open")]
        [TestCase(InteractionKind.Door, true, "Close")]
        [TestCase(InteractionKind.Lever, false, "Pull")]
        [TestCase(InteractionKind.Lever, true, "Release")]
        [TestCase(InteractionKind.Pickup, false, "Pick up")]
        [TestCase(InteractionKind.Talk, false, "Talk")]
        [TestCase(InteractionKind.Custom, false, "Use")]
        public void DefaultFor_MatchesTheKind(InteractionKind kind, bool active, string expected)
        {
            Assert.AreEqual(expected, InteractionPrompts.DefaultFor(kind, active));
        }

        [Test]
        public void Format_JoinsTheKeyAndTheAction()
        {
            Assert.AreEqual("E \u00B7 Open", InteractionPrompts.Format("E", "Open"));
            Assert.AreEqual("Open", InteractionPrompts.Format(string.Empty, "Open"));
            Assert.AreEqual(string.Empty, InteractionPrompts.Format(null, null));
        }
    }

    public sealed class DoorMotionTests
    {
        [Test]
        public void Step_MovesTowardsTheGoalAtTheRightSpeed()
        {
            Assert.AreEqual(0.5f, DoorMotion.Step(0f, true, 0.4f, 0.8f), 0.001f);
            Assert.AreEqual(0.5f, DoorMotion.Step(1f, false, 0.4f, 0.8f), 0.001f);
        }

        [Test]
        public void Step_NeverOvershoots()
        {
            Assert.AreEqual(1f, DoorMotion.Step(0.9f, true, 5f, 1f), 0.001f);
            Assert.AreEqual(0f, DoorMotion.Step(0.1f, false, 5f, 1f), 0.001f);
        }

        [Test]
        public void Step_ZeroDurationJumpsToTheGoal()
        {
            Assert.AreEqual(1f, DoorMotion.Step(0f, true, 0.016f, 0f), 0.001f);
        }

        [Test]
        public void Ease_KeepsTheEndsAndIsSmoothInTheMiddle()
        {
            Assert.AreEqual(0f, DoorMotion.Ease(0f), 0.001f);
            Assert.AreEqual(1f, DoorMotion.Ease(1f), 0.001f);
            Assert.AreEqual(0.5f, DoorMotion.Ease(0.5f), 0.001f);
            Assert.Less(DoorMotion.Ease(0.1f), 0.1f);
        }
    }
}
