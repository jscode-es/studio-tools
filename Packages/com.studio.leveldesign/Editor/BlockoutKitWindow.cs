using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Studio.Editor.Core;
using Studio.Editor.UI;
using Studio.Runtime.LevelDesign;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.LevelDesign
{
    /// <summary>
    /// The Blockout Kit: place greybox pieces at real scale, colour them, swap them for final art and show or hide them.
    /// </summary>
    public sealed class BlockoutKitWindow : EditorWindow
    {
        private const string UxmlPath = "Packages/com.studio.leveldesign/Editor/BlockoutKitWindow.uxml";
        private const float DragThreshold = 6f;

        private VisualElement _messages;
        private VisualElement _presetGrid;
        private VisualElement _palette;
        private Label _gridLabel;
        private Label _selectionLabel;
        private Label _replaceResult;
        private Label _metricsLabel;
        private ColorField _customColourField;
        private ObjectField _artField;
        private EnumField _fitField;
        private Toggle _alignToggle;
        private Button _applyColourButton;
        private Button _resetColourButton;
        private Button _replaceButton;
        private Button _revertButton;
        private VisualElement _pressedItem;
        private Vector3 _pressPosition;

        [MenuItem(StudioMenuPaths.LevelDesign + "Blockout Kit", false, StudioMenuPriority.LevelDesign)]
        public static void Open()
        {
            var window = GetWindow<BlockoutKitWindow>();
            window.titleContent = new GUIContent("Blockout Kit");
            window.minSize = new Vector2(360f, 360f);
            window.Show();
        }

        private void CreateGUI()
        {
            var root = rootVisualElement;
            var tree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UxmlPath);
            if (tree == null)
            {
                root.Add(new HelpBox($"Could not load '{UxmlPath}'.", HelpBoxMessageType.Error));
                return;
            }

            tree.CloneTree(root);
            StudioTheme.Apply(root);

            _messages = root.Q<VisualElement>("messages");
            _presetGrid = root.Q<VisualElement>("preset-grid");
            _palette = root.Q<VisualElement>("palette");
            _gridLabel = root.Q<Label>("grid-label");
            _selectionLabel = root.Q<Label>("selection-label");
            _replaceResult = root.Q<Label>("replace-result");
            _metricsLabel = root.Q<Label>("metrics-label");
            var colourHost = root.Q<VisualElement>("custom-colour-host");
            var artHost = root.Q<VisualElement>("art-host");
            var fitHost = root.Q<VisualElement>("fit-host");
            _alignToggle = root.Q<Toggle>("align-toggle");
            _applyColourButton = root.Q<Button>("apply-colour-button");
            _resetColourButton = root.Q<Button>("reset-colour-button");
            _replaceButton = root.Q<Button>("replace-button");
            _revertButton = root.Q<Button>("revert-button");
            var selectAll = root.Q<Button>("select-all-button");
            var show = root.Q<Button>("show-button");
            var hide = root.Q<Button>("hide-button");
            var restyle = root.Q<Button>("restyle-button");
            var reference = root.Q<Button>("reference-button");
            var settings = root.Q<Button>("settings-button");

            if (_messages == null || _presetGrid == null || _palette == null || _gridLabel == null || _selectionLabel == null
                || _replaceResult == null || _metricsLabel == null || colourHost == null || artHost == null
                || fitHost == null || _alignToggle == null || _applyColourButton == null || _resetColourButton == null
                || _replaceButton == null || _revertButton == null || selectAll == null || show == null || hide == null
                || restyle == null || reference == null || settings == null)
            {
                // Happens when the UXML and the code are out of sync, for example while scripts are recompiling.
                _messages = null;
                root.Clear();
                root.Add(new HelpBox("The window layout does not match its code. Close and reopen the window.", HelpBoxMessageType.Error));
                return;
            }

            BuildPresets();
            BuildPalette();

            // These editor fields are created in code so the UXML does not depend on their namespaces.
            _customColourField = new ColorField("Custom colour") { value = new Color(0.25f, 0.5f, 0.95f, 1f) };
            colourHost.Add(_customColourField);
            _artField = new ObjectField("Art prefab") { objectType = typeof(GameObject), allowSceneObjects = false };
            artHost.Add(_artField);
            _fitField = new EnumField("Fit", BlockoutFitMode.FitUniform);
            fitHost.Add(_fitField);

            _applyColourButton.clicked += () => ApplyColour(_customColourField.value);
            _resetColourButton.clicked += ResetColour;
            _replaceButton.clicked += ReplaceSelected;
            _revertButton.clicked += RevertSelected;
            selectAll.clicked += () => Report($"Selected {BlockoutSceneTools.SelectAll()} pieces.");
            show.clicked += () => Report($"Showing {BlockoutSceneTools.SetVisible(true)} pieces.");
            hide.clicked += () => Report($"Hid {BlockoutSceneTools.SetVisible(false)} pieces. Use Show blockout to bring them back.");
            restyle.clicked += RestyleAll;
            reference.clicked += AddReference;
            settings.clicked += () => SettingsService.OpenProjectSettings(StudioPaths.SettingsPagePath);

            Refresh();
        }

        private void OnSelectionChange()
        {
            if (_messages != null)
            {
                Refresh();
            }
        }

        private void OnFocus()
        {
            // Settings may have changed in Project Settings.
            if (_messages != null)
            {
                BuildPalette();
                foreach (var preview in _presetGrid.Query<BlockoutPreviewElement>().ToList())
                {
                    preview.RefreshColour();
                }

                Refresh();
            }
        }

        private void BuildPresets()
        {
            _presetGrid.Clear();
            foreach (var preset in BlockoutPresets.All)
            {
                _presetGrid.Add(CreatePresetItem(preset));
            }
        }

        // A preset is a card with a thumbnail. A click places it at the centre of the scene view; dragging it into the
        // scene view places it where it is dropped.
        private VisualElement CreatePresetItem(BlockoutPreset preset)
        {
            var size = preset.Size;
            var item = new VisualElement
            {
                tooltip = "Click to place it at the centre of the scene view, or drag it into the scene.",
            };
            item.AddToClassList("blockout-item");
            item.Add(new BlockoutPreviewElement(preset));

            var name = new Label(preset.Name);
            name.AddToClassList("blockout-item__name");
            item.Add(name);

            var dimensions = new Label($"{Format(size.x)} x {Format(size.y)} x {Format(size.z)} m");
            dimensions.AddToClassList("blockout-item__size");
            item.Add(dimensions);

            item.RegisterCallback<PointerDownEvent>(evt =>
            {
                if (evt.button != 0)
                {
                    return;
                }

                _pressedItem = item;
                _pressPosition = evt.position;
                item.CapturePointer(evt.pointerId);
                evt.StopPropagation();
            });
            item.RegisterCallback<PointerMoveEvent>(evt =>
            {
                if (_pressedItem != item || !item.HasPointerCapture(evt.pointerId))
                {
                    return;
                }

                if ((evt.position - _pressPosition).sqrMagnitude < DragThreshold * DragThreshold)
                {
                    return;
                }

                _pressedItem = null;
                item.ReleasePointer(evt.pointerId);
                BlockoutDragAndDrop.Begin(preset);
            });
            item.RegisterCallback<PointerUpEvent>(evt =>
            {
                if (_pressedItem != item)
                {
                    return;
                }

                _pressedItem = null;
                item.ReleasePointer(evt.pointerId);
                Place(preset);
            });
            return item;
        }

        private void BuildPalette()
        {
            _palette.Clear();
            foreach (var entry in BlockoutSettings.instance.Palette)
            {
                var colour = entry.Color;
                var swatch = new Button(() => ApplyColour(colour)) { tooltip = entry.Name };
                BlockoutSwatch.Style(swatch, colour);
                _palette.Add(swatch);
            }
        }

        private void Refresh()
        {
            var settings = BlockoutSettings.instance;
            _gridLabel.text = $"Click a piece to place it at the centre of the scene view, or drag it into the scene. It snaps to a {Format(settings.GridSize)} m grid.";

            var pieces = SelectedPieces();
            _selectionLabel.text = pieces.Count == 0
                ? "Select one or more blockout pieces to change their colour."
                : $"{pieces.Count} piece{(pieces.Count == 1 ? string.Empty : "s")} selected. Pick a colour:";
            _applyColourButton.SetEnabled(pieces.Count > 0);
            _resetColourButton.SetEnabled(pieces.Count > 0);
            _replaceButton.SetEnabled(pieces.Count > 0);
            _revertButton.SetEnabled(SelectedLinks().Count > 0);

            var m = settings.Metrics;
            _metricsLabel.text =
                $"Player {Format(m.PlayerHeight)} m tall, radius {Format(m.PlayerRadius)} m. " +
                $"Steps up to {Format(m.StepHeight)} m, jumps to {Format(m.JumpHeight)} m, walks slopes up to {Format(m.MaxSlopeDegrees)} degrees. " +
                $"Doors at least {Format(m.MinDoorHeight)} x {Format(m.MinPassageWidth)} m. Pieces warn you in their inspector when they break these.";
        }

        private static List<BlockoutPiece> SelectedPieces()
        {
            return Selection.GetFiltered<BlockoutPiece>(SelectionMode.Editable).ToList();
        }

        private static List<BlockoutArtLink> SelectedLinks()
        {
            return Selection.GetFiltered<BlockoutArtLink>(SelectionMode.Editable).ToList();
        }

        private void Place(BlockoutPreset preset)
        {
            if (BlockoutMaterials.Get(false) == null)
            {
                Report("The blockout shader was not found. Is the Universal Render Pipeline installed?", true);
                return;
            }

            BlockoutPlacer.Place(preset);
            Report($"Placed '{preset.Name}'.");
        }

        private void ApplyColour(Color colour)
        {
            var count = BlockoutSceneTools.SetCustomColor(SelectedPieces(), colour);
            Report(count == 0 ? "Select a blockout piece first." : $"Coloured {count} piece{(count == 1 ? string.Empty : "s")}.", count == 0);
        }

        private void ResetColour()
        {
            var count = BlockoutSceneTools.ResetColor(SelectedPieces());
            Report(count == 0 ? "Select a blockout piece first." : $"{count} piece{(count == 1 ? " uses" : "s use")} the colour of its role again.", count == 0);
        }

        private void ReplaceSelected()
        {
            var prefab = _artField.value as GameObject;
            var mode = (BlockoutFitMode)_fitField.value;
            var results = new List<GameObject>();
            var message = string.Empty;
            var failed = false;
            foreach (var piece in SelectedPieces())
            {
                var result = BlockoutReplacer.Replace(piece, prefab, mode, _alignToggle.value);
                message = result.Message;
                if (!result.Success)
                {
                    failed = true;
                    break;
                }

                results.Add(result.Result);
            }

            _replaceResult.text = failed || results.Count <= 1 ? message : $"Replaced {results.Count} pieces.";
            if (results.Count > 0)
            {
                Selection.objects = results.Cast<Object>().ToArray();
            }
        }

        private void RevertSelected()
        {
            var restored = new List<GameObject>();
            var message = string.Empty;
            foreach (var link in SelectedLinks())
            {
                var result = BlockoutReplacer.Revert(link);
                message = result.Message;
                if (result.Success)
                {
                    restored.Add(result.Result);
                }
            }

            _replaceResult.text = restored.Count > 1 ? $"Restored {restored.Count} pieces." : message;
            if (restored.Count > 0)
            {
                Selection.objects = restored.Cast<Object>().ToArray();
            }
        }

        private void RestyleAll()
        {
            BlockoutMaterials.ApplyGridSize();
            var changed = BlockoutSceneTools.RestyleAll();
            Report($"Updated the grid size on the materials and restyled {changed} piece{(changed == 1 ? string.Empty : "s")}.");
        }

        private void AddReference()
        {
            var created = new GameObject("Blockout Metrics");
            Undo.RegisterCreatedObjectUndo(created, "Add blockout metrics reference");
            created.transform.SetParent(BlockoutPlacer.GetOrCreateRoot().transform, false);
            var sceneView = SceneView.lastActiveSceneView;
            created.transform.position = BlockoutPlacer.Snap(sceneView != null ? sceneView.pivot : Vector3.zero, BlockoutSettings.instance.GridSize);
            var reference = Undo.AddComponent<BlockoutMetricsReference>(created);
            reference.Metrics = BlockoutSettings.instance.Metrics.Clone();
            Selection.activeGameObject = created;
            Report("Added the player measures to the scene. They are drawn in the scene view when gizmos are on.");
        }

        private void Report(string message, bool isError = false)
        {
            _messages.Clear();
            var box = new HelpBox(message, isError ? HelpBoxMessageType.Warning : HelpBoxMessageType.Info);
            box.AddToClassList("blockout-message");
            _messages.Add(box);
            Refresh();
        }

        private static string Format(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);
    }
}
