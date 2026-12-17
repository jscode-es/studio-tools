using System.Collections.Generic;
using NUnit.Framework;
using Studio.Runtime.Interaction;
using UnityEngine;

namespace Studio.Editor.Modules.InteractionSystem.Tests
{
    public sealed class InteractableTests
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

        private GameObject Make(string name)
        {
            var go = new GameObject(name);
            _objects.Add(go);
            return go;
        }

        private Interactable MakeInteractable(InteractionKind kind)
        {
            var interactable = Make("Thing").AddComponent<Interactable>();
            interactable.SetKind(kind);
            return interactable;
        }

        private Interactor MakeInteractor()
        {
            return Make("Player").AddComponent<Interactor>();
        }

        [Test]
        public void Custom_RaisesItsEventAndReportsSuccess()
        {
            var interactable = MakeInteractable(InteractionKind.Custom);
            var raised = 0;
            interactable.OnInteracted.AddListener(_ => raised++);

            var used = interactable.TryInteract(MakeInteractor(), out var reason);

            Assert.IsTrue(used);
            Assert.AreEqual(string.Empty, reason);
            Assert.AreEqual(1, raised);
        }

        [Test]
        public void WithoutTheKey_IsRefusedWithTheReason()
        {
            var interactable = MakeInteractable(InteractionKind.Door);
            interactable.ConfigureKeys(new[] { "Red Key" }, false, string.Empty);
            var denied = string.Empty;
            interactable.OnDenied.AddListener(message => denied = message);

            var used = interactable.TryInteract(MakeInteractor(), out var reason);

            Assert.IsFalse(used);
            Assert.AreEqual("Needs Red Key", reason);
            Assert.AreEqual("Needs Red Key", denied);
            Assert.IsFalse(interactable.IsActive);
        }

        [Test]
        public void LockedMessage_ReplacesTheDefaultReason()
        {
            var interactable = MakeInteractable(InteractionKind.Door);
            interactable.ConfigureKeys(new[] { "Red Key" }, false, "The door is locked");

            interactable.TryInteract(MakeInteractor(), out var reason);

            Assert.AreEqual("The door is locked", reason);
        }

        [Test]
        public void WithTheKey_Opens_AndKeepsTheKeyByDefault()
        {
            var interactable = MakeInteractable(InteractionKind.Door);
            interactable.ConfigureKeys(new[] { "Red Key" }, false, string.Empty);
            var interactor = MakeInteractor();
            interactor.Keys.Add("Red Key");

            var used = interactable.TryInteract(interactor, out _);

            Assert.IsTrue(used);
            Assert.IsTrue(interactable.IsActive);
            Assert.IsTrue(interactor.Keys.Has("Red Key"));
        }

        [Test]
        public void ConsumeKeys_TakesTheKeyAway()
        {
            var interactable = MakeInteractable(InteractionKind.Door);
            interactable.ConfigureKeys(new[] { "Red Key" }, true, string.Empty);
            var interactor = MakeInteractor();
            interactor.Keys.Add("Red Key");

            interactable.TryInteract(interactor, out _);

            Assert.IsFalse(interactor.Keys.Has("Red Key"));
        }

        [Test]
        public void Door_TogglesAndRaisesTheStateEvent()
        {
            var interactable = MakeInteractable(InteractionKind.Door);
            var states = new List<bool>();
            interactable.OnStateChanged.AddListener(states.Add);
            var interactor = MakeInteractor();

            interactable.TryInteract(interactor, out _);
            interactable.TryInteract(interactor, out _);

            CollectionAssert.AreEqual(new[] { true, false }, states);
            Assert.IsFalse(interactable.IsActive);
        }

        [Test]
        public void Door_RotatesItsTargetWhenTicked()
        {
            var interactable = MakeInteractable(InteractionKind.Door);
            interactable.ConfigureMotion(interactable.transform, MotionStyle.Rotate, new Vector3(0f, 90f, 0f), Vector3.zero, 1f);

            interactable.TryInteract(MakeInteractor(), out _);
            interactable.Tick(2f);

            Assert.Less(Quaternion.Angle(interactable.transform.localRotation, Quaternion.Euler(0f, 90f, 0f)), 0.5f);
        }

        [Test]
        public void Door_SlidesItsTargetAndComesBack()
        {
            var interactable = MakeInteractable(InteractionKind.Door);
            interactable.transform.localPosition = new Vector3(1f, 0f, 0f);
            interactable.ConfigureMotion(interactable.transform, MotionStyle.Slide, Vector3.zero, new Vector3(0f, 2f, 0f), 1f);
            var interactor = MakeInteractor();

            interactable.TryInteract(interactor, out _);
            interactable.Tick(2f);
            Assert.AreEqual(new Vector3(1f, 2f, 0f), interactable.transform.localPosition);

            interactable.TryInteract(interactor, out _);
            interactable.Tick(2f);
            Assert.AreEqual(new Vector3(1f, 0f, 0f), interactable.transform.localPosition);
        }

        [Test]
        public void Pickup_GivesTheKeyAndIsUsedUp()
        {
            var interactable = MakeInteractable(InteractionKind.Pickup);
            interactable.ConfigurePickup("Garage Card", false);
            var interactor = MakeInteractor();

            var used = interactable.TryInteract(interactor, out _);

            Assert.IsTrue(used);
            Assert.IsTrue(interactor.Keys.Has("Garage Card"));
            Assert.IsTrue(interactable.IsUsedUp);
            Assert.IsFalse(interactable.gameObject.activeSelf);
        }

        [Test]
        public void OneShot_CannotBeUsedTwice()
        {
            var interactable = MakeInteractable(InteractionKind.Custom);
            var oneShot = new UnityEditor.SerializedObject(interactable);
            oneShot.FindProperty("_oneShot").boolValue = true;
            oneShot.ApplyModifiedPropertiesWithoutUndo();
            var interactor = MakeInteractor();

            Assert.IsTrue(interactable.TryInteract(interactor, out _));
            Assert.IsFalse(interactable.TryInteract(interactor, out _));
            Assert.IsFalse(interactable.IsAvailable);
        }

        [Test]
        public void RestoreState_PutsADoorBackWithoutRaisingEvents()
        {
            var interactable = MakeInteractable(InteractionKind.Door);
            interactable.ConfigureMotion(interactable.transform, MotionStyle.Rotate, new Vector3(0f, 90f, 0f), Vector3.zero, 1f);
            var raised = 0;
            interactable.OnStateChanged.AddListener(_ => raised++);

            interactable.RestoreState(true, false);

            Assert.IsTrue(interactable.IsActive);
            Assert.AreEqual(0, raised);
            Assert.Less(Quaternion.Angle(interactable.transform.localRotation, Quaternion.Euler(0f, 90f, 0f)), 0.5f);
        }

        [Test]
        public void RestoreState_BringsAPickupBackOrHidesIt()
        {
            var interactable = MakeInteractable(InteractionKind.Pickup);

            interactable.RestoreState(false, true);
            Assert.IsFalse(interactable.gameObject.activeSelf);

            interactable.gameObject.SetActive(true);
            interactable.RestoreState(false, false);
            Assert.IsTrue(interactable.gameObject.activeSelf);
            Assert.IsFalse(interactable.IsUsedUp);
        }

        [Test]
        public void GetPrompt_ShowsTheActionOrTheReason()
        {
            var interactable = MakeInteractable(InteractionKind.Door);
            interactable.ConfigureKeys(new[] { "Red Key" }, false, string.Empty);
            var interactor = MakeInteractor();

            var locked = interactable.GetPrompt(interactor, out var canWhenLocked);
            interactor.Keys.Add("Red Key");
            var open = interactable.GetPrompt(interactor, out var canWhenOpen);

            Assert.IsFalse(canWhenLocked);
            Assert.AreEqual("Needs Red Key", locked);
            Assert.IsTrue(canWhenOpen);
            Assert.AreEqual("Open", open);
        }
    }

    public sealed class InteractableChecksTests
    {
        private GameObject _object;

        [TearDown]
        public void TearDown()
        {
            if (_object != null)
            {
                UnityEngine.Object.DestroyImmediate(_object);
            }
        }

        private Interactable Make(InteractionKind kind, bool withCollider)
        {
            _object = new GameObject("Thing");
            if (withCollider)
            {
                _object.AddComponent<BoxCollider>();
            }

            var interactable = _object.AddComponent<Interactable>();
            interactable.SetKind(kind);
            return interactable;
        }

        private static bool Has(List<InteractionIssue> issues, IssueSeverity severity)
        {
            return issues.Exists(issue => issue.Severity == severity);
        }

        [Test]
        public void WithoutACollider_IsAnError()
        {
            var issues = InteractableChecks.Evaluate(Make(InteractionKind.Custom, false));

            Assert.IsTrue(Has(issues, IssueSeverity.Error));
        }

        [Test]
        public void ColliderOnAChild_IsEnough()
        {
            var interactable = Make(InteractionKind.Door, false);
            var child = new GameObject("Child");
            child.transform.SetParent(interactable.transform);
            child.AddComponent<BoxCollider>();

            var issues = InteractableChecks.Evaluate(interactable);

            Assert.IsFalse(Has(issues, IssueSeverity.Error));
        }

        [Test]
        public void DoorThatCannotMove_IsAWarning()
        {
            var interactable = Make(InteractionKind.Door, true);
            interactable.ConfigureMotion(interactable.transform, MotionStyle.Rotate, Vector3.zero, Vector3.zero, 1f);

            Assert.IsTrue(Has(InteractableChecks.Evaluate(interactable), IssueSeverity.Warning));
        }

        [Test]
        public void ConfiguredDoor_HasNoProblems()
        {
            var interactable = Make(InteractionKind.Door, true);
            interactable.ConfigureMotion(interactable.transform, MotionStyle.Rotate, new Vector3(0f, 90f, 0f), Vector3.zero, 1f);

            Assert.IsFalse(InteractableChecks.HasProblems(InteractableChecks.Evaluate(interactable)));
        }

        [Test]
        public void CustomWithoutEvents_IsAWarning()
        {
            var issues = InteractableChecks.Evaluate(Make(InteractionKind.Custom, true));

            Assert.IsTrue(Has(issues, IssueSeverity.Warning));
        }

        [Test]
        public void PickupThatGivesNothing_IsAWarning()
        {
            var issues = InteractableChecks.Evaluate(Make(InteractionKind.Pickup, true));

            Assert.IsTrue(Has(issues, IssueSeverity.Warning));
        }

        [Test]
        public void PickupWithAKey_HasNoProblems()
        {
            var interactable = Make(InteractionKind.Pickup, true);
            interactable.ConfigurePickup("Key", false);

            Assert.IsFalse(InteractableChecks.HasProblems(InteractableChecks.Evaluate(interactable)));
        }

        [Test]
        public void BlankRequiredKey_IsAWarning()
        {
            var interactable = Make(InteractionKind.Door, true);
            interactable.ConfigureMotion(interactable.transform, MotionStyle.Rotate, new Vector3(0f, 90f, 0f), Vector3.zero, 1f);
            interactable.ConfigureKeys(new[] { " " }, false, string.Empty);

            Assert.IsTrue(Has(InteractableChecks.Evaluate(interactable), IssueSeverity.Warning));
        }

        [Test]
        public void Worst_ReturnsTheMostSevere()
        {
            var issues = new List<InteractionIssue>
            {
                new InteractionIssue(IssueSeverity.Info, "a"),
                new InteractionIssue(IssueSeverity.Error, "b"),
                new InteractionIssue(IssueSeverity.Warning, "c")
            };

            Assert.AreEqual(IssueSeverity.Error, InteractableChecks.Worst(issues));
        }
    }
}
