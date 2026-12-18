using System.Collections.Generic;
using Studio.Editor.Core;
using Studio.Editor.UI;
using Studio.Runtime.Interaction;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.InteractionSystem
{
    /// <summary>Sets up the player, turns objects into interactables, and lists every interactable in the open scenes with its problems.</summary>
    public sealed class InteractionWindow : EditorWindow
    {
        private const string StylePath = "Packages/com.studio.interaction/Editor/InteractionWindow.uss";

        private DetectionMode _mode = DetectionMode.Look;
        private bool _addPrompt = true;
        private InteractionKind _kind = InteractionKind.Door;
        private string _search = string.Empty;
        private bool _problemsOnly;

        private Label _selectionLabel;
        private Button _setupButton;
        private Button _addButton;
        private Button _poseButton;
        private Label _notice;
        private Label _summary;
        private VisualElement _list;
        private bool _refreshQueued;

        [MenuItem(StudioMenuPaths.Gameplay + "Interaction System", false, StudioMenuPriority.Gameplay + 1)]
        public static void Open()
        {
            var window = GetWindow<InteractionWindow>();
            window.titleContent = new GUIContent("Interaction System");
            window.minSize = new Vector2(380f, 460f);
            window.Show();
        }

        private void CreateGUI()
        {
            var root = rootVisualElement;
            var style = AssetDatabase.LoadAssetAtPath<StyleSheet>(StylePath);
            if (style != null)
            {
                root.styleSheets.Add(style);
            }

            StudioTheme.Apply(root);

            var page = new ScrollView();
            page.AddToClassList("studio-root");
            root.Add(page);

            page.Add(MakeLabel("Interaction System", "studio-title"));
            page.Add(MakeLabel("Use doors, pick things up and talk to people the same way in every game.", "studio-subtitle"));

            _notice = new Label();
            _notice.AddToClassList("si-notice");
            page.Add(_notice);

            page.Add(BuildPlayerSection());
            page.Add(BuildAddSection());
            page.Add(BuildPoseSection());
            page.Add(BuildListSection());

            UpdateSelectionState();
            Refresh();
        }

        private void OnEnable()
        {
            Selection.selectionChanged += OnSelectionChanged;
        }

        private void OnDisable()
        {
            Selection.selectionChanged -= OnSelectionChanged;
        }

        private void OnHierarchyChange()
        {
            QueueRefresh();
        }

        private void OnSelectionChanged()
        {
            UpdateSelectionState();
        }

        private VisualElement BuildPlayerSection()
        {
            var section = Section("1. The player");

            _selectionLabel = new Label();
            _selectionLabel.AddToClassList("si-notice");
            section.Add(_selectionLabel);

            var modeField = new EnumField("Detection", _mode);
            modeField.tooltip = "Look: the camera aims at it (first person). Proximity: the best thing around the player (third person, top-down, isometric).";
            modeField.RegisterValueChangedCallback(evt => _mode = (DetectionMode)evt.newValue);
            section.Add(modeField);

            var promptToggle = new Toggle("Show the prompt on screen") { value = _addPrompt };
            promptToggle.RegisterValueChangedCallback(evt => _addPrompt = evt.newValue);
            section.Add(promptToggle);

            _setupButton = new Button(SetUpPlayer) { text = "Set up the selected player" };
            section.Add(_setupButton);
            return section;
        }

        private VisualElement BuildAddSection()
        {
            var section = Section("2. Interactables");

            var kindField = new EnumField("Kind", _kind);
            kindField.RegisterValueChangedCallback(evt => _kind = (InteractionKind)evt.newValue);
            section.Add(kindField);

            _addButton = new Button(AddInteractables) { text = "Make the selected objects interactable" };
            section.Add(_addButton);
            return section;
        }

        private VisualElement BuildPoseSection()
        {
            var section = Section("3. Poses (optional)");

            var hint = new Label("The player plays a pose chosen by the height of what it uses (crouch for a low one, reach up for a high one), and the interaction takes effect when the hand grabs.");
            hint.AddToClassList("si-notice");
            section.Add(hint);

            _poseButton = new Button(AddPoseToSelected) { text = "Add a pose to the selected player" };
            section.Add(_poseButton);

            section.Add(new Button(CreateTestRoom) { text = "Create a test room with a lever at each height" });
            return section;
        }

        private VisualElement BuildListSection()
        {
            var section = Section("4. In the open scenes");

            var bar = new VisualElement();
            bar.AddToClassList("si-row");

            var search = new ToolbarSearchField();
            search.AddToClassList("si-grow");
            search.RegisterValueChangedCallback(evt =>
            {
                _search = evt.newValue ?? string.Empty;
                Refresh();
            });
            bar.Add(search);

            var problems = new Toggle("Problems only") { value = _problemsOnly };
            problems.RegisterValueChangedCallback(evt =>
            {
                _problemsOnly = evt.newValue;
                Refresh();
            });
            bar.Add(problems);

            bar.Add(new Button(Refresh) { text = "Refresh" });
            section.Add(bar);

            _summary = new Label();
            _summary.AddToClassList("si-notice");
            section.Add(_summary);

            _list = new VisualElement();
            section.Add(_list);
            return section;
        }

        private void AddPoseToSelected()
        {
            _notice.text = InteractionPoseSetup.AddAnimatorTo(Selection.activeGameObject);
            Refresh();
        }

        private void CreateTestRoom()
        {
            _notice.text = InteractionPoseSetup.CreateTestRoom(Selection.activeGameObject);
            Refresh();
        }

        private void SetUpPlayer()
        {
            var result = PlayerSetup.Apply(Selection.activeGameObject, _mode, _addPrompt);
            _notice.text = result.Message;
            Refresh();
        }

        private void AddInteractables()
        {
            var objects = Selection.gameObjects;
            if (objects.Length == 0)
            {
                _notice.text = "Select one or more objects in the scene first.";
                return;
            }

            var messages = new List<string>();
            for (var i = 0; i < objects.Length; i++)
            {
                messages.Add(InteractableFactory.AddTo(objects[i], _kind));
            }

            _notice.text = string.Join(" ", messages);
            Refresh();
        }

        private void UpdateSelectionState()
        {
            if (_selectionLabel == null)
            {
                return;
            }

            var selected = Selection.activeGameObject;
            var inScene = selected != null && selected.scene.IsValid() && !EditorUtility.IsPersistent(selected);
            _selectionLabel.text = inScene
                ? "Selected: " + selected.name
                : "Select the player in the scene (the object that moves).";
            _setupButton.SetEnabled(inScene);
            _addButton.SetEnabled(Selection.gameObjects.Length > 0);
            _poseButton.SetEnabled(inScene);
        }

        private void QueueRefresh()
        {
            if (_refreshQueued || rootVisualElement == null)
            {
                return;
            }

            _refreshQueued = true;
            rootVisualElement.schedule.Execute(() =>
            {
                _refreshQueued = false;
                Refresh();
            }).ExecuteLater(250);
        }

        private void Refresh()
        {
            if (_list == null)
            {
                return;
            }

            _list.Clear();
            var all = UnityEngine.Object.FindObjectsByType<Interactable>(FindObjectsInactive.Include);
            var interactors = UnityEngine.Object.FindObjectsByType<Interactor>(FindObjectsInactive.Include);

            var shown = 0;
            var withProblems = 0;
            var needle = _search.Trim();

            for (var i = 0; i < all.Length; i++)
            {
                var interactable = all[i];
                var issues = InteractableChecks.Evaluate(interactable);
                var hasProblems = InteractableChecks.HasProblems(issues);
                if (hasProblems)
                {
                    withProblems++;
                }

                if (_problemsOnly && !hasProblems)
                {
                    continue;
                }

                if (needle.Length > 0 && interactable.name.IndexOf(needle, System.StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                _list.Add(BuildItem(interactable, issues));
                shown++;
            }

            if (all.Length == 0)
            {
                _list.Add(new StudioEmptyState("No interactables yet", "Select an object and use \"Make the selected objects interactable\"."));
            }
            else if (shown == 0)
            {
                _list.Add(new StudioEmptyState("Nothing to show", "No interactable matches the search or the filter."));
            }

            var summary = all.Length + " interactable" + (all.Length == 1 ? string.Empty : "s") + ", " + withProblems + " with problems.";
            if (all.Length > 0 && interactors.Length == 0)
            {
                summary += " No player has an Interactor yet: set one up above.";
            }

            _summary.text = summary;
            UpdateSelectionState();
        }

        private VisualElement BuildItem(Interactable interactable, List<InteractionIssue> issues)
        {
            var wrapper = new VisualElement();

            var item = new VisualElement();
            item.AddToClassList("si-item");
            item.RegisterCallback<ClickEvent>(_ => SelectInScene(interactable));

            var name = new Label(interactable.name);
            name.AddToClassList("si-item__name");
            item.Add(name);

            var kind = new Label(interactable.Kind.ToString());
            kind.AddToClassList("si-item__kind");
            item.Add(kind);

            if (issues.Count > 0)
            {
                var worst = InteractableChecks.Worst(issues);
                var badge = new Label(issues.Count.ToString());
                badge.AddToClassList("si-item__badge");
                badge.AddToClassList("si-item__badge--" + worst.ToString().ToLowerInvariant());
                item.Add(badge);
            }

            wrapper.Add(item);

            for (var i = 0; i < issues.Count; i++)
            {
                var line = new Label("\u2022 " + issues[i].Message);
                line.AddToClassList("si-problems");
                wrapper.Add(line);
            }

            return wrapper;
        }

        private static void SelectInScene(Interactable interactable)
        {
            if (interactable == null)
            {
                return;
            }

            Selection.activeGameObject = interactable.gameObject;
            EditorGUIUtility.PingObject(interactable.gameObject);
            var view = SceneView.lastActiveSceneView;
            if (view != null)
            {
                view.FrameSelected();
            }
        }

        private static VisualElement Section(string title)
        {
            var section = new VisualElement();
            section.AddToClassList("si-section");
            section.Add(MakeLabel(title, "si-section__title"));
            return section;
        }

        private static Label MakeLabel(string text, string className)
        {
            var label = new Label(text);
            label.AddToClassList(className);
            return label;
        }
    }
}
