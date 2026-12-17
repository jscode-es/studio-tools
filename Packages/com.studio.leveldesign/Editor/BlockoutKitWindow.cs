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
        private Label _colourLabel;
        private Label _emptyLabel;
        private Label _pageLabel;
        private Button _previousButton;
        private Button _nextButton;
        private TextField _searchField;
        private string _query = string.Empty;
        private int _page;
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
            _colourLabel = root.Q<Label>("colour-label");
            _emptyLabel = root.Q<Label>("empty-label");
            _pageLabel = root.Q<Label>("page-label");
            _previousButton = root.Q<Button>("prev-button");
            _nextButton = root.Q<Button>("next-button");
            var searchHost = root.Q<VisualElement>("search-host");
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
                || fitHost == null || searchHost == null || _colourLabel == null || _emptyLabel == null || _pageLabel == null
                || _previousButton == null || _nextButton == null || _alignToggle == null || _applyColourButton == null || _resetColourButton == null
                || _replaceButton == null || _revertButton == null || selectAll == null || show == null || hide == null
                || restyle == null || reference == null || settings == null)
            {
                // Happens when the UXML and the code are out of sync, for example while scripts are recompiling.
                _messages = null;
                root.Clear();
                root.Add(new HelpBox("The window layout does not match its code. Close and reopen the window.", HelpBoxMessageType.Error));
                return;
            }

            _searchField = new TextField("Search") { tooltip = "Filter by name, group or shape, for example 'stairs', 'cover' or 'cylinder'." };
            _searchField.RegisterValueChangedCallback(evt =>
            {
                _query = evt.newValue;
                _page = 0;
                RenderPresets();
            });
            searchHost.Add(_searchField);
            _previousButton.clicked += () => GoToPage(_page - 1);
            _nextButton.clicked += () => GoToPage(_page + 1);

            // These editor fields are created in code so the UXML does not depend on their namespaces.
            _customColourField = new ColorField("Colour") { value = BlockoutColorState.Current, showAlpha = false };
            _customColourField.RegisterValueChangedCallback(evt => BlockoutColorState.Set(evt.newValue));
            colourHost.Add(_customColourField);
            _artField = new ObjectField("Art prefab") { objectType = typeof(GameObject), allowSceneObjects = false };
            artHost.Add(_artField);
            _fitField = new EnumField("Fit", BlockoutFitMode.FitUniform);
            fitHost.Add(_fitField);

            _applyColourButton.clicked += () => ApplyColour(BlockoutColorState.Current);
            _resetColourButton.clicked += ResetColour;
            BlockoutColorState.Changed += OnColourChanged;
            rootVisualElement.RegisterCallback<DetachFromPanelEvent>(_ => BlockoutColorState.Changed -= OnColourChanged);
            _replaceButton.clicked += ReplaceSelected;
            _revertButton.clicked += RevertSelected;
            selectAll.clicked += () => Report($"Selected {BlockoutSceneTools.SelectAll()} pieces.");
            show.clicked += () => Report($"Showing {BlockoutSceneTools.SetVisible(true)} pieces.");
            hide.clicked += () => Report($"Hid {BlockoutSceneTools.SetVisible(false)} pieces. Use Show blockout to bring them back.");
            restyle.clicked += RestyleAll;
            reference.clicked += AddReference;
            settings.clicked += () => SettingsService.OpenProjectSettings(StudioPaths.SettingsPagePath);

            RenderPresets();
            BuildPalette();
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
                OnColourChanged();
            }
        }

        private void RenderPresets()
        {
            var matches = BlockoutPresetPager.Filter(BlockoutPresets.All, _query);
            _page = BlockoutPresetPager.ClampPage(_page, matches.Count);
            var pageCount = BlockoutPresetPager.PageCount(matches.Count);

            _presetGrid.Clear();
            foreach (var preset in BlockoutPresetPager.Page(matches, _page))
            {
                _presetGrid.Add(CreatePresetItem(preset));
            }

            _emptyLabel.style.display = matches.Count == 0 ? DisplayStyle.Flex : DisplayStyle.None;
            _pageLabel.text = matches.Count == 0
                ? "0 pieces"
                : $"Page {_page + 1} of {pageCount}  ({matches.Count} piece{(matches.Count == 1 ? string.Empty : "s")})";
            _previousButton.SetEnabled(_page > 0);
            _nextButton.SetEnabled(_page < pageCount - 1);
        }

        private void GoToPage(int page)
        {
            _page = page;
            RenderPresets();
        }

        private void OnColourChanged()
        {
            if (_messages == null)
            {
                return;
            }

            _customColourField.SetValueWithoutNotify(BlockoutColorState.Current);
            BuildPalette();
            foreach (var preview in _presetGrid.Query<BlockoutPreviewElement>().ToList())
            {
                preview.RefreshColour();
            }

            Refresh();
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

            // The first swatch is the base grey of the project; the rest is the team palette.
            var settings = BlockoutSettings.instance;
            _palette.Add(CreateSwatch("Base grey", settings.BaseColor));
            foreach (var entry in settings.Palette)
            {
                _palette.Add(CreateSwatch(entry.Name, entry.Color));
            }
        }

        private Button CreateSwatch(string name, Color colour)
        {
            var swatch = new Button(() => PickColour(colour)) { tooltip = name };
            BlockoutSwatch.Style(swatch, colour, BlockoutColorState.IsCurrent(colour));
            return swatch;
        }

        // Picking a colour makes it the working colour (thumbnails and new pieces) and recolours the selection.
        private void PickColour(Color colour)
        {
            BlockoutColorState.Set(colour);
            if (SelectedPieces().Count > 0)
            {
                ApplyColour(colour);
            }
        }

        private void Refresh()
        {
            var settings = BlockoutSettings.instance;
            _gridLabel.text = $"Click a piece to place it at the centre of the scene view, or drag it into the scene. It snaps to a {Format(settings.GridSize)} m grid.";

            var pieces = SelectedPieces();
            _selectionLabel.text = pieces.Count == 0
                ? "No piece selected. A colour you pick applies to every thumbnail and to the pieces you place next."
                : $"{pieces.Count} piece{(pieces.Count == 1 ? string.Empty : "s")} selected: a colour you pick also recolours them.";
            _colourLabel.text = BlockoutColorState.IsBase(BlockoutColorState.Current)
                ? "Working colour: base grey."
                : "Working colour: new pieces come out in this colour.";
            _applyColourButton.SetEnabled(pieces.Count > 0);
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

        // The base grey is followed by the pieces, not stored on them, so picking it resets their own colour.
        private void ApplyColour(Color colour)
        {
            var pieces = SelectedPieces();
            var count = BlockoutColorState.IsBase(colour)
                ? BlockoutSceneTools.ResetColor(pieces)
                : BlockoutSceneTools.SetCustomColor(pieces, colour);
            Report(count == 0 ? "Select a blockout piece first." : $"Coloured {count} piece{(count == 1 ? string.Empty : "s")}.", count == 0);
        }

        // Back to the base grey for the thumbnails, the next pieces and any selected piece.
        private void ResetColour()
        {
            BlockoutColorState.Reset();
            var count = BlockoutSceneTools.ResetColor(SelectedPieces());
            Report(count == 0 ? "The working colour is the base grey again." : $"{count} piece{(count == 1 ? " is" : "s are")} back to the base grey.");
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
