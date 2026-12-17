using System;
using Studio.Runtime.Interaction;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.InteractionSystem
{
    /// <summary>The Inspector of an Interactable: only the settings of its kind, plus what is wrong with it.</summary>
    [CustomEditor(typeof(Interactable), false)]
    public sealed class InteractableEditor : UnityEditor.Editor
    {
        private VisualElement _issues;
        private VisualElement _motion;
        private VisualElement _pickup;
        private VisualElement _optional;
        private VisualElement _points;

        public override VisualElement CreateInspectorGUI()
        {
            var root = new VisualElement();
            _issues = new VisualElement();
            root.Add(_issues);

            root.Add(Group("Interaction", "_kind", "_promptOverride", "_holdDuration", "_priority", "_maxDistance", "_promptOffset"));

            _points = new VisualElement();
            root.Add(_points);
            root.Add(Group("Conditions", "_requiredKeys", "_consumeKeys", "_lockedMessage", "_oneShot"));

            _motion = Group("Motion", "_motionTarget", "_motionStyle", "_motionRotation", "_motionOffset", "_motionDuration");
            root.Add(_motion);

            _pickup = Group("Pickup", "_pickupKey", "_destroyOnPickup");
            root.Add(_pickup);

            root.Add(Group("Highlight", "_highlight", "_highlightColor", "_highlightStrength"));
            root.Add(Group("Events", "_onInteracted", "_onDenied", "_onStateChanged", "_onFocusChanged"));

            _optional = new VisualElement();
            root.Add(_optional);

            root.TrackSerializedObjectValue(serializedObject, _ => Refresh());
            Refresh();
            return root;
        }

        private VisualElement Group(string title, params string[] properties)
        {
            var foldout = new Foldout { text = title, value = true };
            for (var i = 0; i < properties.Length; i++)
            {
                var property = serializedObject.FindProperty(properties[i]);
                if (property != null)
                {
                    foldout.Add(new PropertyField(property));
                }
            }

            return foldout;
        }

        private void Refresh()
        {
            var interactable = target as Interactable;
            if (interactable == null)
            {
                return;
            }

            var kind = interactable.Kind;
            SetShown(_motion, kind == InteractionKind.Door || kind == InteractionKind.Lever);
            SetShown(_pickup, kind == InteractionKind.Pickup);

            _issues.Clear();
            var issues = InteractableChecks.Evaluate(interactable);
            for (var i = 0; i < issues.Count; i++)
            {
                _issues.Add(new HelpBox(issues[i].Message, ToMessageType(issues[i].Severity)));
            }

            RefreshPoints(interactable);
            RefreshOptional(interactable);
        }

        private void RefreshPoints(Interactable interactable)
        {
            _points.Clear();

            var foldout = new Foldout { text = "Interaction points", value = true };
            var points = interactable.GetComponentsInChildren<InteractionPoint>(true);
            if (points.Length == 0)
            {
                foldout.Add(new HelpBox(
                    "No points: the whole object is used, from the middle of its colliders. Add a point where the hand goes (a handle, a lever) to give it a height, a side and a place for the prompt.",
                    HelpBoxMessageType.Info));
            }

            for (var i = 0; i < points.Length; i++)
            {
                var point = points[i];
                var title = string.IsNullOrEmpty(point.Label) ? point.name : point.Label;
                var row = new VisualElement { style = { flexDirection = FlexDirection.Row } };
                var select = new Button(() => Selection.activeGameObject = point.gameObject) { text = title };
                select.style.flexGrow = 1f;
                row.Add(select);
                foldout.Add(row);
            }

            foldout.Add(new Button(() =>
            {
                InteractionPointFactory.AddTo(interactable);
                Refresh();
            })
            {
                text = "Add interaction point"
            });

            _points.Add(foldout);
        }

        private void RefreshOptional(Interactable interactable)
        {
            _optional.Clear();

            var sound = OptionalTypes.Find(OptionalTypes.SoundComponent);
            var save = OptionalTypes.Find(OptionalTypes.SaveStateComponent);
            if (sound == null && save == null)
            {
                return;
            }

            var foldout = new Foldout { text = "Optional integrations", value = true };
            if (sound != null && interactable.GetComponent(sound) == null)
            {
                foldout.Add(MakeAddButton("Add sounds (Audio Manager)", interactable.gameObject, sound, null));
            }

            if (save != null && interactable.GetComponent(save) == null)
            {
                foldout.Add(MakeAddButton("Save its state (Save System)", interactable.gameObject, save, OptionalTypes.Find(OptionalTypes.Saveable)));
            }

            if (foldout.childCount > 0)
            {
                _optional.Add(foldout);
            }
        }

        private Button MakeAddButton(string label, GameObject target, Type component, Type required)
        {
            return new Button(() =>
            {
                Undo.IncrementCurrentGroup();
                Undo.SetCurrentGroupName("Add " + component.Name);
                var group = Undo.GetCurrentGroup();
                if (required != null && target.GetComponent(required) == null)
                {
                    Undo.AddComponent(target, required);
                }

                Undo.AddComponent(target, component);
                Undo.CollapseUndoOperations(group);
                Refresh();
            })
            {
                text = label
            };
        }

        private static void SetShown(VisualElement element, bool shown)
        {
            element.style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private static HelpBoxMessageType ToMessageType(IssueSeverity severity)
        {
            switch (severity)
            {
                case IssueSeverity.Error:
                    return HelpBoxMessageType.Error;
                case IssueSeverity.Warning:
                    return HelpBoxMessageType.Warning;
                default:
                    return HelpBoxMessageType.Info;
            }
        }
    }
}
