using System.Collections.Generic;
using NUnit.Framework;
using Studio.Runtime.Interaction;
using UnityEngine;

namespace Studio.Editor.Modules.InteractionSystem.Tests
{
    public sealed class InteractionPoseMathTests
    {
        [TestCase(0.5f, PoseHand.Right)]
        [TestCase(0f, PoseHand.Right)]
        [TestCase(-0.5f, PoseHand.Left)]
        public void ChooseHand_UsesTheNearerSide(float lateral, PoseHand expected)
        {
            Assert.AreEqual(expected, InteractionPoseMath.ChooseHand(lateral));
        }

        [Test]
        public void ReachWeight_IsFullNearAndZeroFar()
        {
            Assert.AreEqual(1f, InteractionPoseMath.ReachWeight(0.3f, 0.5f, 0.9f), 0.0001f);
            Assert.AreEqual(0f, InteractionPoseMath.ReachWeight(1.2f, 0.5f, 0.9f), 0.0001f);
        }

        [Test]
        public void ReachWeight_FadesLinearlyBetweenTheTwoDistances()
        {
            Assert.AreEqual(0.5f, InteractionPoseMath.ReachWeight(0.7f, 0.5f, 0.9f), 0.0001f);
        }

        [Test]
        public void ReachWeight_WithInvertedLimitsActsAsAHardCut()
        {
            Assert.AreEqual(1f, InteractionPoseMath.ReachWeight(0.4f, 0.5f, 0.5f), 0.0001f);
            Assert.AreEqual(0f, InteractionPoseMath.ReachWeight(0.6f, 0.5f, 0.4f), 0.0001f);
        }

        [Test]
        public void MoveWeight_NeverOvershootsTheTarget()
        {
            Assert.AreEqual(1f, InteractionPoseMath.MoveWeight(0.9f, 1f, 10f, 1f), 0.0001f);
            Assert.AreEqual(0.4f, InteractionPoseMath.MoveWeight(0.2f, 1f, 2f, 0.1f), 0.0001f);
            Assert.AreEqual(0f, InteractionPoseMath.MoveWeight(0.1f, 0f, 10f, 1f), 0.0001f);
        }

        [Test]
        public void MoveWeight_WithNoTimeOrSpeedStaysWhereItIs()
        {
            Assert.AreEqual(0.3f, InteractionPoseMath.MoveWeight(0.3f, 1f, 5f, 0f), 0.0001f);
            Assert.AreEqual(0.3f, InteractionPoseMath.MoveWeight(0.3f, 1f, -5f, 1f), 0.0001f);
        }

        [Test]
        public void TrySelectPose_PicksTheExactBand()
        {
            var entries = Entries((HeightBand.Low, "Crouch"), (HeightBand.High, "Reach"));

            Assert.IsTrue(InteractionPoseMath.TrySelectPose(entries, HeightBand.High, out var pose));
            Assert.AreEqual("Reach", pose.state);
        }

        [Test]
        public void TrySelectPose_UsesTheNearestBandWhenMissing()
        {
            var entries = Entries((HeightBand.Low, "Crouch"), (HeightBand.High, "Reach"));

            Assert.IsTrue(InteractionPoseMath.TrySelectPose(entries, HeightBand.Overhead, out var overhead));
            Assert.AreEqual("Reach", overhead.state);
        }

        [Test]
        public void TrySelectPose_LowerBandWinsATie()
        {
            var entries = Entries((HeightBand.Low, "Crouch"), (HeightBand.High, "Reach"));

            Assert.IsTrue(InteractionPoseMath.TrySelectPose(entries, HeightBand.Mid, out var pose));
            Assert.AreEqual("Crouch", pose.state);
        }

        [Test]
        public void TrySelectPose_IgnoresEntriesWithoutAName()
        {
            var entries = Entries((HeightBand.Mid, " "), (HeightBand.Low, "Crouch"));

            Assert.IsTrue(InteractionPoseMath.TrySelectPose(entries, HeightBand.Mid, out var pose));
            Assert.AreEqual("Crouch", pose.state);
        }

        [Test]
        public void TrySelectPose_FailsWithNothingUsable()
        {
            Assert.IsFalse(InteractionPoseMath.TrySelectPose(null, HeightBand.Mid, out _));
            Assert.IsFalse(InteractionPoseMath.TrySelectPose(new List<PoseEntry>(), HeightBand.Mid, out _));
            Assert.IsFalse(InteractionPoseMath.TrySelectPose(Entries((HeightBand.Mid, string.Empty)), HeightBand.Mid, out _));
        }

        private static List<PoseEntry> Entries(params (HeightBand band, string state)[] items)
        {
            var list = new List<PoseEntry>();
            for (var i = 0; i < items.Length; i++)
            {
                list.Add(new PoseEntry { band = items[i].band, state = items[i].state });
            }

            return list;
        }
    }

    public sealed class InteractionPoseTimelineTests
    {
        [Test]
        public void StartsIdle()
        {
            var timeline = new InteractionPoseTimeline();

            Assert.AreEqual(PosePhase.Idle, timeline.Phase);
            Assert.IsFalse(timeline.IsActive);
            Assert.AreEqual(PoseTick.None, timeline.Tick(1f));
        }

        [Test]
        public void Begin_StartsReaching()
        {
            var timeline = new InteractionPoseTimeline();

            timeline.Begin(0.5f, 2f);

            Assert.AreEqual(PosePhase.Reaching, timeline.Phase);
            Assert.IsTrue(timeline.IsActive);
        }

        [Test]
        public void NotifyGrab_WorksOnlyOnce()
        {
            var timeline = new InteractionPoseTimeline();
            timeline.Begin(0.5f, 2f);

            Assert.IsTrue(timeline.NotifyGrab());
            Assert.IsFalse(timeline.NotifyGrab());
            Assert.AreEqual(PosePhase.Grabbed, timeline.Phase);
        }

        [Test]
        public void NotifyGrab_DoesNothingWhenIdle()
        {
            Assert.IsFalse(new InteractionPoseTimeline().NotifyGrab());
        }

        [Test]
        public void Tick_GrabsByItselfWhenTheEventNeverComes()
        {
            var timeline = new InteractionPoseTimeline();
            timeline.Begin(0.5f, 2f);

            Assert.AreEqual(PoseTick.None, timeline.Tick(0.4f));
            Assert.AreEqual(PoseTick.GrabTimedOut, timeline.Tick(0.2f));
            Assert.AreEqual(PosePhase.Grabbed, timeline.Phase);
            Assert.AreEqual(PoseTick.None, timeline.Tick(0.2f));
        }

        [Test]
        public void Tick_DoesNotTimeOutTheGrabAfterTheEventCame()
        {
            var timeline = new InteractionPoseTimeline();
            timeline.Begin(0.5f, 2f);
            timeline.NotifyGrab();

            Assert.AreEqual(PoseTick.None, timeline.Tick(1f));
        }

        [Test]
        public void Tick_EndsAfterTheMaximumDuration()
        {
            var timeline = new InteractionPoseTimeline();
            timeline.Begin(0.5f, 2f);
            timeline.NotifyGrab();

            Assert.AreEqual(PoseTick.None, timeline.Tick(1.9f));
            Assert.AreEqual(PoseTick.EndedByTimeout, timeline.Tick(0.2f));
            Assert.IsFalse(timeline.IsActive);
        }

        [Test]
        public void Begin_KeepsTheMaximumAtLeastAsLongAsTheGrabTimeout()
        {
            var timeline = new InteractionPoseTimeline();
            timeline.Begin(1f, 0.2f);

            // The pose cannot end before it had the chance to grab.
            Assert.AreEqual(PoseTick.EndedByTimeout, timeline.Tick(1.1f));
        }

        [Test]
        public void NotifyEnd_StopsTheTimelineAndReportsIt()
        {
            var timeline = new InteractionPoseTimeline();
            timeline.Begin(0.5f, 2f);

            Assert.IsTrue(timeline.NotifyEnd());
            Assert.IsFalse(timeline.IsActive);
            Assert.IsFalse(timeline.NotifyEnd());
        }

        [Test]
        public void Cancel_ReturnsToIdle()
        {
            var timeline = new InteractionPoseTimeline();
            timeline.Begin(0.5f, 2f);
            timeline.Tick(0.3f);

            timeline.Cancel();

            Assert.AreEqual(PosePhase.Idle, timeline.Phase);
            Assert.AreEqual(0f, timeline.Elapsed, 0.0001f);
        }
    }

    public sealed class InteractorGateTests
    {
        private readonly List<GameObject> _objects = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            for (var i = 0; i < _objects.Count; i++)
            {
                if (_objects[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(_objects[i]);
                }
            }

            _objects.Clear();
        }

        [Test]
        public void WithoutAGate_UseTakesEffectAtOnce()
        {
            var interactor = MakeInteractor();
            var thing = MakeInteractable();
            var used = 0;
            interactor.Interacted += _ => used++;

            Assert.IsTrue(interactor.Use(thing));
            Assert.AreEqual(1, used);
        }

        [Test]
        public void ADeferringGate_HoldsTheInteractionUntilComplete()
        {
            var interactor = MakeInteractor();
            var thing = MakeInteractable();
            var gate = new FakeGate { Defer = true };
            interactor.Gate = gate;
            var used = 0;
            interactor.Interacted += _ => used++;

            Assert.IsTrue(interactor.Use(thing));
            Assert.AreEqual(1, gate.Deferred);
            Assert.AreEqual(0, used);

            Assert.IsTrue(interactor.Complete(thing));
            Assert.AreEqual(1, used);
        }

        [Test]
        public void AGateThatDeclines_LetsTheInteractionHappenAtOnce()
        {
            var interactor = MakeInteractor();
            var thing = MakeInteractable();
            var gate = new FakeGate { Defer = false };
            interactor.Gate = gate;
            var used = 0;
            interactor.Interacted += _ => used++;

            Assert.IsTrue(interactor.Use(thing));
            Assert.AreEqual(1, gate.Asked);
            Assert.AreEqual(1, used);
        }

        [Test]
        public void ARefusedInteraction_NeverReachesTheGate()
        {
            var interactor = MakeInteractor();
            var thing = MakeInteractable();
            thing.ConfigureKeys(new[] { "Red Key" }, false, string.Empty);
            var gate = new FakeGate { Defer = true };
            interactor.Gate = gate;
            string reason = null;
            interactor.Denied += (_, message) => reason = message;

            Assert.IsFalse(interactor.Use(thing));
            Assert.AreEqual(0, gate.Asked);
            Assert.AreEqual("Needs Red Key", reason);
        }

        [Test]
        public void Complete_WithNothingDoesNothing()
        {
            Assert.IsFalse(MakeInteractor().Complete(null));
        }

        private Interactor MakeInteractor()
        {
            var go = new GameObject("Player");
            _objects.Add(go);
            return go.AddComponent<Interactor>();
        }

        private Interactable MakeInteractable()
        {
            var go = new GameObject("Thing");
            _objects.Add(go);
            var interactable = go.AddComponent<Interactable>();
            interactable.SetKind(InteractionKind.Custom);
            return interactable;
        }

        private sealed class FakeGate : IInteractionGate
        {
            public bool Defer;
            public int Asked;
            public int Deferred;

            public bool IsBusy => false;

            public bool TryDefer(Interactor interactor, Interactable interactable)
            {
                Asked++;
                if (Defer)
                {
                    Deferred++;
                }

                return Defer;
            }
        }
    }

    public sealed class InteractionAnimatorChecksTests
    {
        private static InteractionAnimatorFacts Facts(
            bool interactor = true,
            bool controller = true,
            bool humanoid = true,
            bool ik = true,
            bool ikPass = true,
            PoseDriveMode mode = PoseDriveMode.Parameters,
            bool trigger = true,
            int poses = 0,
            int missing = 0)
        {
            return new InteractionAnimatorFacts(interactor, controller, humanoid, ik, ikPass, mode, trigger, poses, missing);
        }

        [Test]
        public void ACompleteSetup_HasNoIssues()
        {
            Assert.AreEqual(0, InteractionAnimatorChecks.Evaluate(Facts()).Count);
        }

        [Test]
        public void WithoutAnInteractor_IsAnError()
        {
            var issues = InteractionAnimatorChecks.Evaluate(Facts(interactor: false));

            Assert.AreEqual(1, issues.Count);
            Assert.AreEqual(IssueSeverity.Error, issues[0].Severity);
        }

        [Test]
        public void WithoutAController_WarnsOnceAndSkipsTheTriggerCheck()
        {
            var issues = InteractionAnimatorChecks.Evaluate(Facts(controller: false, trigger: false, ikPass: false));

            Assert.AreEqual(1, issues.Count);
            Assert.AreEqual(IssueSeverity.Warning, issues[0].Severity);
        }

        [Test]
        public void ParametersMode_WarnsWhenTheTriggerIsMissing()
        {
            var issues = InteractionAnimatorChecks.Evaluate(Facts(trigger: false));

            Assert.AreEqual(1, issues.Count);
            StringAssert.Contains("trigger", issues[0].Message);
        }

        [Test]
        public void StatesMode_WarnsWhenNoPoseIsListed()
        {
            var issues = InteractionAnimatorChecks.Evaluate(Facts(mode: PoseDriveMode.States, poses: 0));

            Assert.AreEqual(1, issues.Count);
        }

        [Test]
        public void StatesMode_WarnsAboutStatesThatDoNotExist()
        {
            var issues = InteractionAnimatorChecks.Evaluate(Facts(mode: PoseDriveMode.States, poses: 3, missing: 2));

            Assert.AreEqual(1, issues.Count);
            StringAssert.Contains("2", issues[0].Message);
        }

        [Test]
        public void StatesMode_DoesNotNeedTheTrigger()
        {
            Assert.AreEqual(0, InteractionAnimatorChecks.Evaluate(Facts(mode: PoseDriveMode.States, poses: 2, trigger: false)).Count);
        }

        [Test]
        public void HandIk_OnANonHumanoidIsOnlyInformation()
        {
            var issues = InteractionAnimatorChecks.Evaluate(Facts(humanoid: false));

            Assert.AreEqual(1, issues.Count);
            Assert.AreEqual(IssueSeverity.Info, issues[0].Severity);
        }

        [Test]
        public void HandIk_WithoutAnIkPassWarns()
        {
            var issues = InteractionAnimatorChecks.Evaluate(Facts(ikPass: false));

            Assert.AreEqual(1, issues.Count);
            Assert.AreEqual(IssueSeverity.Warning, issues[0].Severity);
        }

        [Test]
        public void HandIkOff_SkipsTheIkChecks()
        {
            Assert.AreEqual(0, InteractionAnimatorChecks.Evaluate(Facts(ik: false, humanoid: false, ikPass: false)).Count);
        }
    }
}
