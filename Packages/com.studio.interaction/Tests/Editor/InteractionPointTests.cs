using System.Collections.Generic;
using NUnit.Framework;
using Studio.Runtime.Interaction;
using UnityEngine;

namespace Studio.Editor.Modules.InteractionSystem.Tests
{
    public sealed class InteractionGeometryTests
    {
        private static readonly HeightThresholds Thresholds = HeightThresholds.Default;

        [TestCase(0.3f, HeightBand.Low)]
        [TestCase(1.0f, HeightBand.Mid)]
        [TestCase(1.8f, HeightBand.High)]
        [TestCase(2.5f, HeightBand.Overhead)]
        public void Classify_UsesTheFractionsOfTheBodyHeight(float height, HeightBand expected)
        {
            Assert.AreEqual(expected, InteractionGeometry.Classify(height, 1.8f, Thresholds));
        }

        [Test]
        public void Classify_ScalesWithTheBodyHeight()
        {
            // 1 metre is the middle of a tall player but above the head of a small one.
            Assert.AreEqual(HeightBand.Mid, InteractionGeometry.Classify(1f, 1.8f, Thresholds));
            Assert.AreEqual(HeightBand.Overhead, InteractionGeometry.Classify(1f, 0.6f, Thresholds));
        }

        [Test]
        public void AngleFromFront_IsZeroInFrontAndHalfTurnBehind()
        {
            var point = Vector3.zero;
            var forward = Vector3.forward;

            Assert.AreEqual(0f, InteractionGeometry.AngleFromFront(point, forward, new Vector3(0f, 0f, 2f)), 0.01f);
            Assert.AreEqual(90f, InteractionGeometry.AngleFromFront(point, forward, new Vector3(2f, 0f, 0f)), 0.01f);
            Assert.AreEqual(180f, InteractionGeometry.AngleFromFront(point, forward, new Vector3(0f, 0f, -2f)), 0.01f);
        }

        [Test]
        public void AngleFromFront_IgnoresHeight()
        {
            var angle = InteractionGeometry.AngleFromFront(new Vector3(0f, 3f, 0f), Vector3.forward, new Vector3(0f, 0f, 2f));

            Assert.AreEqual(0f, angle, 0.01f);
        }

        [Test]
        public void AngleFromFront_OnTheSpotCountsAsInFront()
        {
            Assert.AreEqual(0f, InteractionGeometry.AngleFromFront(Vector3.zero, Vector3.forward, Vector3.zero), 0.01f);
        }

        [Test]
        public void SideOf_TellsFrontBackLeftAndRight()
        {
            var point = Vector3.zero;
            var forward = Vector3.forward;

            Assert.AreEqual(ApproachSide.Front, Side(point, forward, new Vector3(0f, 0f, 2f)));
            Assert.AreEqual(ApproachSide.Back, Side(point, forward, new Vector3(0f, 0f, -2f)));
            Assert.AreEqual(ApproachSide.Right, Side(point, forward, new Vector3(2f, 0f, 0f)));
            Assert.AreEqual(ApproachSide.Left, Side(point, forward, new Vector3(-2f, 0f, 0f)));
        }

        [TestCase(90f, 90f, true)]
        [TestCase(91f, 90f, false)]
        [TestCase(170f, 180f, true)]
        [TestCase(170f, 0f, true)]
        public void IsApproachAllowed_ComparesTheAngleWithTheLimit(float angle, float allowed, bool expected)
        {
            Assert.AreEqual(expected, InteractionGeometry.IsApproachAllowed(angle, allowed));
        }

        [Test]
        public void IsWithinReach_IncludesBothEnds()
        {
            Assert.IsTrue(InteractionGeometry.IsWithinReach(-0.6f, -0.6f, 2.4f));
            Assert.IsTrue(InteractionGeometry.IsWithinReach(2.4f, -0.6f, 2.4f));
            Assert.IsFalse(InteractionGeometry.IsWithinReach(2.5f, -0.6f, 2.4f));
            Assert.IsFalse(InteractionGeometry.IsWithinReach(-0.7f, -0.6f, 2.4f));
        }

        [Test]
        public void Evaluate_GathersDistanceHeightBandAndSide()
        {
            var context = InteractionGeometry.Evaluate(Vector3.zero, new Vector3(0f, 1f, 2f), Vector3.back, 1.8f, Thresholds);

            Assert.AreEqual(2f, context.HorizontalDistance, 0.01f);
            Assert.AreEqual(1f, context.RelativeHeight, 0.01f);
            Assert.AreEqual(Mathf.Sqrt(5f), context.Distance, 0.01f);
            Assert.AreEqual(HeightBand.Mid, context.Band);
            Assert.AreEqual(ApproachSide.Front, context.Side);
        }

        private static ApproachSide Side(Vector3 point, Vector3 forward, Vector3 player)
        {
            return InteractionGeometry.SideOf(point, forward, player, InteractionGeometry.AngleFromFront(point, forward, player));
        }
    }

    public sealed class InteractionScoringHeightTests
    {
        [Test]
        public void WithHeight_RejectsWhatIsOutOfReach()
        {
            Assert.IsFalse(InteractionScoring.TryScore(1f, 3f, 0f, 180f, 0, 3f, -0.6f, 2.4f, out _));
            Assert.IsFalse(InteractionScoring.TryScore(1f, 3f, 0f, 180f, 0, -1f, -0.6f, 2.4f, out _));
        }

        [Test]
        public void WithHeight_StillRejectsWhatIsTooFar()
        {
            Assert.IsFalse(InteractionScoring.TryScore(4f, 3f, 0f, 180f, 0, 1f, -0.6f, 2.4f, out _));
        }

        [Test]
        public void WithHeight_PrefersTheNaturalHeightWhenOtherwiseEqual()
        {
            InteractionScoring.TryScore(1f, 3f, 0f, 180f, 0, InteractionScoring.PreferredHeight, -0.6f, 2.4f, out var natural);
            InteractionScoring.TryScore(1f, 3f, 0f, 180f, 0, 2f, -0.6f, 2.4f, out var high);

            Assert.Greater(natural, high);
        }

        [Test]
        public void WithHeight_PriorityStillBeatsHeight()
        {
            InteractionScoring.TryScore(1f, 3f, 0f, 180f, 1, 2.3f, -0.6f, 2.4f, out var important);
            InteractionScoring.TryScore(1f, 3f, 0f, 180f, 0, InteractionScoring.PreferredHeight, -0.6f, 2.4f, out var natural);

            Assert.Greater(important, natural);
        }
    }

    public sealed class InteractionPointTests
    {
        private readonly List<GameObject> _objects = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            for (var i = 0; i < _objects.Count; i++)
            {
                if (_objects[i] != null)
                {
                    Object.DestroyImmediate(_objects[i]);
                }
            }

            _objects.Clear();
        }

        private GameObject Make(string name)
        {
            var go = new GameObject(name);
            _objects.Add(go);
            return go;
        }

        private Interactor MakePlayer()
        {
            return Make("Player").AddComponent<Interactor>();
        }

        private Interactable MakeInteractable()
        {
            return Make("Door").AddComponent<Interactable>();
        }

        private static InteractionPoint AddPoint(Interactable owner, Vector3 position, Vector3 facing)
        {
            var child = new GameObject("Point");
            child.transform.SetParent(owner.transform, false);
            child.transform.position = position;
            child.transform.rotation = Quaternion.LookRotation(facing);
            var point = child.AddComponent<InteractionPoint>();
            owner.RefreshPoints();
            return point;
        }

        [Test]
        public void WithoutPoints_ThereIsNothingToEvaluate()
        {
            var interactable = MakeInteractable();

            Assert.IsFalse(interactable.HasPoints);
            Assert.IsFalse(interactable.TryEvaluate(MakePlayer(), out _));
        }

        [Test]
        public void PointInFront_IsEvaluatedWithItsHeightAndSide()
        {
            var interactable = MakeInteractable();
            var point = AddPoint(interactable, new Vector3(0f, 1f, 1f), Vector3.back);

            var found = interactable.TryEvaluate(MakePlayer(), out var evaluation);

            Assert.IsTrue(found);
            Assert.AreSame(point, evaluation.Point);
            Assert.AreEqual(HeightBand.Mid, evaluation.Context.Band);
            Assert.AreEqual(ApproachSide.Front, evaluation.Context.Side);
            Assert.AreEqual(1f, evaluation.Context.RelativeHeight, 0.01f);
        }

        [Test]
        public void PointFacingAway_IsRefusedWhenItOnlyAllowsTheFront()
        {
            var interactable = MakeInteractable();
            var point = AddPoint(interactable, new Vector3(0f, 1f, 1f), Vector3.forward);
            point.Configure("Handle", 0f, 90f, true);

            Assert.IsFalse(interactable.TryEvaluate(MakePlayer(), out _));
        }

        [Test]
        public void PointFacingAway_IsAcceptedWhenAnySideIsAllowed()
        {
            var interactable = MakeInteractable();
            AddPoint(interactable, new Vector3(0f, 1f, 1f), Vector3.forward);

            Assert.IsTrue(interactable.TryEvaluate(MakePlayer(), out var evaluation));
            Assert.AreEqual(ApproachSide.Back, evaluation.Context.Side);
        }

        [Test]
        public void PointAboveTheReach_IsRefused()
        {
            var interactable = MakeInteractable();
            AddPoint(interactable, new Vector3(0f, 3f, 1f), Vector3.back);

            Assert.IsFalse(interactable.TryEvaluate(MakePlayer(), out _));
        }

        [Test]
        public void PointBeyondTheRange_IsRefused()
        {
            var interactable = MakeInteractable();
            AddPoint(interactable, new Vector3(0f, 1f, 5f), Vector3.back);

            Assert.IsFalse(interactable.TryEvaluate(MakePlayer(), out _));
        }

        [Test]
        public void PointRadius_OverridesTheInteractableDistance()
        {
            var interactable = MakeInteractable();
            var point = AddPoint(interactable, new Vector3(0f, 1f, 2f), Vector3.back);
            point.Configure("Handle", 1f, 180f, true);

            Assert.IsFalse(interactable.TryEvaluate(MakePlayer(), out _));
        }

        [Test]
        public void WithTwoPoints_TheOneNearerTheNaturalHeightWins()
        {
            var interactable = MakeInteractable();
            AddPoint(interactable, new Vector3(0f, 2f, 1f), Vector3.back);
            var handle = AddPoint(interactable, new Vector3(0f, 0.9f, 1f), Vector3.back);

            Assert.IsTrue(interactable.TryEvaluate(MakePlayer(), out var evaluation));
            Assert.AreSame(handle, evaluation.Point);
        }

        [Test]
        public void Anchor_IsThePointThatAnchorsThePrompt()
        {
            var interactable = MakeInteractable();
            var position = new Vector3(0.2f, 1.1f, 1f);
            AddPoint(interactable, position, Vector3.back);

            Assert.IsTrue(interactable.TryEvaluate(MakePlayer(), out var evaluation));
            Assert.AreEqual(position.x, evaluation.Anchor.x, 0.001f);
            Assert.AreEqual(position.y, evaluation.Anchor.y, 0.001f);
            Assert.AreEqual(position.z, evaluation.Anchor.z, 0.001f);
        }

        [Test]
        public void Anchor_FallsBackToTheTopOfTheObjectWhenNoPointAnchors()
        {
            var interactable = MakeInteractable();
            interactable.transform.position = new Vector3(0f, 0f, 1f);
            var box = interactable.gameObject.AddComponent<BoxCollider>();
            box.size = new Vector3(1f, 2f, 1f);
            box.center = new Vector3(0f, 1f, 0f);
            Physics.SyncTransforms();
            var point = AddPoint(interactable, new Vector3(0f, 1f, 1f), Vector3.back);
            point.Configure("Height only", 0f, 180f, false);

            Assert.IsTrue(interactable.TryEvaluate(MakePlayer(), out var evaluation));
            Assert.AreEqual(2f, evaluation.Anchor.y, 0.01f);
        }

        [Test]
        public void Configure_ClampsItsValues()
        {
            var interactable = MakeInteractable();
            var point = AddPoint(interactable, Vector3.zero, Vector3.forward);

            point.Configure(null, -3f, 400f, true);

            Assert.AreEqual(string.Empty, point.Label);
            Assert.AreEqual(0f, point.Radius);
            Assert.AreEqual(180f, point.ApproachAngle);
        }
    }
}
