using System.Collections.Generic;
using System.Globalization;
using Studio.Editor.Core;
using Studio.Editor.UI;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.LevelDesign
{
    /// <summary>
    /// The Prefab Painter window: choose a palette, pick which prefabs to use, set the brush rules and turn painting on.
    /// The painting itself happens in the scene view (see <see cref="PrefabPainterTool"/>).
    /// </summary>
    public sealed class PrefabPainterWindow : EditorWindow
    {
        private const string UxmlPath = "Packages/com.studio.leveldesign/Editor/PrefabPainterWindow.uxml";
        private const int ThumbnailTries = 40;

        private VisualElement _messages;
        private VisualElement _paletteHost;
        private VisualElement _containerHost;
        private VisualElement _brushHost;
        private VisualElement _pathHost;
        private Label _pathHint;
        private Button _pathPlaceButton;
        private Button _pathCreateButton;
        private VisualElement _searchHost;
        private VisualElement _prefabGrid;
        private Label _modeHint;
        private Label _prefabsHint;
        private Label _emptyLabel;
        private Label _pageLabel;
        private Button _previousButton;
        private Button _nextButton;
        private Button _modeOff;
        private Button _modeBrush;
        private Button _modePlace;
        private Button _selectPaletteButton;
        private Button _addSelectionButton;
        private ObjectField _paletteField;
        private TextField _searchField;

        private SerializedObject _serialized;
        private PrefabPalette _boundPalette;
        private string _query = string.Empty;
        private int _page;

        [MenuItem(StudioMenuPaths.LevelDesign + "Prefab Painter", false, StudioMenuPriority.LevelDesign)]
        public static void Open()
        {
            var window = GetWindow<PrefabPainterWindow>();
            window.titleContent = new GUIContent("Prefab Painter");
            window.minSize = new Vector2(360f, 380f);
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
            _paletteHost = root.Q<VisualElement>("palette-host");
            _containerHost = root.Q<VisualElement>("container-host");
            _brushHost = root.Q<VisualElement>("brush-host");
            _pathHost = root.Q<VisualElement>("path-host");
            _pathHint = root.Q<Label>("path-hint");
            _pathPlaceButton = root.Q<Button>("path-place-button");
            _pathCreateButton = root.Q<Button>("path-create-button");
            _searchHost = root.Q<VisualElement>("search-host");
            _prefabGrid = root.Q<VisualElement>("prefab-grid");
            _modeHint = root.Q<Label>("mode-hint");
            _prefabsHint = root.Q<Label>("prefabs-hint");
            _emptyLabel = root.Q<Label>("empty-label");
            _pageLabel = root.Q<Label>("page-label");
            _previousButton = root.Q<Button>("prev-button");
            _nextButton = root.Q<Button>("next-button");
            _modeOff = root.Q<Button>("mode-off-button");
            _modeBrush = root.Q<Button>("mode-brush-button");
            _modePlace = root.Q<Button>("mode-place-button");
            _selectPaletteButton = root.Q<Button>("select-palette-button");
            _addSelectionButton = root.Q<Button>("add-selection-button");
            var newPaletteButton = root.Q<Button>("new-palette-button");
            var prefabsFoldout = root.Q<Foldout>("prefabs-foldout");

            if (_messages == null || _paletteHost == null || _containerHost == null || _brushHost == null || _searchHost == null
                || _prefabGrid == null || _modeHint == null || _prefabsHint == null || _emptyLabel == null || _pageLabel == null
                || _previousButton == null || _nextButton == null || _modeOff == null || _modeBrush == null || _modePlace == null
                || _selectPaletteButton == null || _addSelectionButton == null || newPaletteButton == null || prefabsFoldout == null
                || _pathHost == null || _pathHint == null || _pathPlaceButton == null || _pathCreateButton == null)
            {
                // Happens when the UXML and the code are out of sync, for example while scripts are recompiling.
                _messages = null;
                root.Clear();
                root.Add(new HelpBox("The window layout does not match its code. Close and reopen the window.", HelpBoxMessageType.Error));
                return;
            }

            PrefabPainterState.Restore();

            // The editor fields are created in code so the UXML does not depend on their namespaces.
            _paletteField = new ObjectField("Palette") { objectType = typeof(PrefabPalette), allowSceneObjects = false };
            _paletteField.RegisterValueChangedCallback(evt => PrefabPainterState.SetPalette(evt.newValue as PrefabPalette));
            _paletteHost.Add(_paletteField);

            _searchField = new TextField("Search") { tooltip = "Filter by prefab name or folder." };
            _searchField.RegisterValueChangedCallback(evt =>
            {
                _query = evt.newValue;
                _page = 0;
                RenderPrefabs();
            });
            _searchHost.Add(_searchField);

            newPaletteButton.clicked += CreatePalette;
            _selectPaletteButton.clicked += () =>
            {
                if (PrefabPainterState.Palette != null)
                {
                    Selection.activeObject = PrefabPainterState.Palette;
                    EditorGUIUtility.PingObject(PrefabPainterState.Palette);
                }
            };
            _pathHint.text = PrefabPathSource.HasExtraReaders
                ? "Select an object with a spline, or an object whose child objects are the points, and press Place. The blue line and circles show where the prefabs will go."
                : "Select an object whose child objects are the points of the path (at least two) and press Place. Install the Splines package to use a spline as well.";
            _pathPlaceButton.clicked += PlaceAlongPath;
            _pathCreateButton.clicked += () =>
            {
                PrefabPathFactory.Create();
                Report("Created a path with three points. Move them, add more child objects, then press Place.");
            };
            PrefabPathGizmos.Enabled = true;
            SceneView.RepaintAll();

            _modeOff.clicked += () => SetMode(PrefabPainterMode.Off);
            _modeBrush.clicked += () => SetMode(PrefabPainterMode.Brush);
            _modePlace.clicked += () => SetMode(PrefabPainterMode.Place);
            _previousButton.clicked += () => GoToPage(_page - 1);
            _nextButton.clicked += () => GoToPage(_page + 1);
            _addSelectionButton.clicked += () => AddPrefabs(PrefabsFromPaths(Selection.assetGUIDs, true));

            // Prefabs and folders can be dragged from the Project window onto the list.
            prefabsFoldout.RegisterCallback<DragUpdatedEvent>(_ => DragAndDrop.visualMode = DragAndDropVisualMode.Copy);
            prefabsFoldout.RegisterCallback<DragPerformEvent>(_ =>
            {
                DragAndDrop.AcceptDrag();
                AddPrefabs(PrefabsFromPaths(DragAndDrop.paths, false));
            });

            PrefabPainterState.Changed += OnStateChanged;
            root.RegisterCallback<DetachFromPanelEvent>(_ => PrefabPainterState.Changed -= OnStateChanged);

            RebuildPalette();
        }

        private void OnDestroy()
        {
            // Closing the window must not leave the scene view capturing clicks.
            PrefabPainterState.SetMode(PrefabPainterMode.Off);
            PrefabPathGizmos.Enabled = false;
            SceneView.RepaintAll();
        }

        private void OnProjectChange()
        {
            if (_messages != null && PrefabPainterState.Palette != null)
            {
                RenderPrefabs();
            }
        }

        private void OnStateChanged()
        {
            if (_messages == null)
            {
                return;
            }

            if (_boundPalette != PrefabPainterState.Palette)
            {
                RebuildPalette();
            }
            else
            {
                UpdateModeButtons();
            }
        }

        // ---- Palette ----

        private void RebuildPalette()
        {
            var palette = PrefabPainterState.Palette;
            _boundPalette = palette;
            _paletteField.SetValueWithoutNotify(palette);
            _selectPaletteButton.SetEnabled(palette != null);
            _pathPlaceButton.SetEnabled(palette != null);
            _addSelectionButton.SetEnabled(palette != null);

            _containerHost.Clear();
            _brushHost.Clear();
            _pathHost.Clear();
            _serialized = null;
            if (palette != null)
            {
                _serialized = new SerializedObject(palette);
                _containerHost.Add(Field("_containerPath", "Container"));
                _brushHost.Add(Field("_radius", "Radius (m)"));
                _brushHost.Add(Field("_density", "Density (per m2)"));
                _brushHost.Add(Field("_minDistance", "Min distance (m)"));
                _brushHost.Add(Field("_scaleMin", "Scale min"));
                _brushHost.Add(Field("_scaleMax", "Scale max"));
                _brushHost.Add(Field("_randomYaw", "Random turn"));
                _brushHost.Add(Field("_maxTilt", "Max tilt (degrees)"));
                _brushHost.Add(Field("_alignToNormal", "Align to surface"));
                _brushHost.Add(Field("_verticalOffset", "Vertical offset (m)"));
                _brushHost.Add(Field("_snapToGrid", "Snap to grid (Place)"));
                _brushHost.Add(Field("_minSlope", "Min slope (degrees)"));
                _brushHost.Add(Field("_maxSlope", "Max slope (degrees)"));
                _brushHost.Add(Field("_useHeightRange", "Limit by height"));
                _brushHost.Add(Field("_minHeight", "Lowest height (m)"));
                _brushHost.Add(Field("_maxHeight", "Highest height (m)"));
                _pathHost.Add(Field("_pathSpacing", "Spacing (m)"));
                _pathHost.Add(Field("_pathSideOffset", "Side offset (m)"));
                _pathHost.Add(Field("_pathJitter", "Random side shift (m)"));
                _pathHost.Add(Field("_pathAlign", "Follow the path"));
                _pathHost.Add(Field("_pathYaw", "Extra turn (degrees)"));
                _pathHost.Add(Field("_pathSnapToSurface", "Drop onto surface"));
                _pathHost.Add(Field("_pathClosed", "Close the loop (child points)"));
                _containerHost.Bind(_serialized);
                _brushHost.Bind(_serialized);
                _pathHost.Bind(_serialized);
            }

            _page = 0;
            UpdateModeButtons();
            RenderPrefabs();
        }

        private void PlaceAlongPath()
        {
            var result = PrefabPathPlacer.Place(PrefabPainterState.Palette, Selection.activeGameObject);
            Report(result.Message, !result.Success);
        }

        private PropertyField Field(string propertyName, string label)
        {
            return new PropertyField(_serialized.FindProperty(propertyName), label);
        }

        private void CreatePalette()
        {
            var folder = AssetDatabase.IsValidFolder("Assets/_Project") ? "Assets/_Project" : "Assets";
            var path = EditorUtility.SaveFilePanelInProject("New prefab palette", "PP_Props", "asset", "Where to save the palette.", folder);
            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            var palette = ScriptableObject.CreateInstance<PrefabPalette>();
            AssetDatabase.CreateAsset(palette, path);
            AssetDatabase.SaveAssets();
            PrefabPainterState.SetPalette(palette);
            Report("Palette created. Add prefabs by dragging them from the Project window, or select them and press Add selected prefabs.");
        }

        // ---- Mode ----

        private void SetMode(PrefabPainterMode mode)
        {
            var palette = PrefabPainterState.Palette;
            if (mode != PrefabPainterMode.Off && palette == null)
            {
                Report("Choose or create a palette first.", true);
                return;
            }

            if (mode != PrefabPainterMode.Off && palette.ValidItems().Count == 0)
            {
                Report("The palette has no prefabs yet. Add some first.", true);
                return;
            }

            PrefabPainterState.SetMode(mode);
        }

        private void UpdateModeButtons()
        {
            var mode = PrefabPainterState.Mode;
            _modeOff.EnableInClassList("pp-mode--active", mode == PrefabPainterMode.Off);
            _modeBrush.EnableInClassList("pp-mode--active", mode == PrefabPainterMode.Brush);
            _modePlace.EnableInClassList("pp-mode--active", mode == PrefabPainterMode.Place);

            var palette = PrefabPainterState.Palette;
            switch (mode)
            {
                case PrefabPainterMode.Brush:
                    _modeHint.text = "Drag in the scene view to paint. Hold Shift to erase, Ctrl + mouse wheel changes the size, Esc stops. "
                        + $"Everything goes into '{PrefabContainers.Normalize(palette.ContainerPath)}'.";
                    break;
                case PrefabPainterMode.Place:
                    _modeHint.text = "Click in the scene view to place one prefab. The outline shows where it lands. R turns it 90 degrees, Esc stops.";
                    break;
                default:
                    _modeHint.text = palette == null
                        ? "Choose or create a palette to start."
                        : "Pick Brush to scatter prefabs, or Place to put them down one by one. Every stroke is one Undo step.";
                    break;
            }
        }

        // ---- Prefab list ----

        private void RenderPrefabs()
        {
            _prefabGrid.Clear();
            var palette = PrefabPainterState.Palette;
            if (palette == null)
            {
                _prefabsHint.text = "No palette selected.";
                _emptyLabel.style.display = DisplayStyle.None;
                _pageLabel.text = string.Empty;
                _previousButton.SetEnabled(false);
                _nextButton.SetEnabled(false);
                return;
            }

            var matches = PrefabPaletteQuery.Filter(palette.Items, _query);
            _page = BlockoutPresetPager.ClampPage(_page, matches.Count);
            var pageCount = BlockoutPresetPager.PageCount(matches.Count);
            foreach (var item in BlockoutPresetPager.Page(matches, _page))
            {
                _prefabGrid.Add(CreateCard(palette, item));
            }

            var total = palette.ValidItems().Count;
            _prefabsHint.text = total == 0
                ? "Drag prefabs or folders from the Project window here, or select them and press Add selected prefabs."
                : "Click a prefab to use it or leave it out. The number is its weight: how often it is picked.";
            _emptyLabel.text = total == 0 ? string.Empty : "No prefab matches your search.";
            _emptyLabel.style.display = matches.Count == 0 && total > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            _pageLabel.text = matches.Count == 0
                ? "0 prefabs"
                : $"Page {_page + 1} of {pageCount}  ({matches.Count} prefab{(matches.Count == 1 ? string.Empty : "s")})";
            _previousButton.SetEnabled(_page > 0);
            _nextButton.SetEnabled(_page < pageCount - 1);
        }

        private void GoToPage(int page)
        {
            _page = page;
            RenderPrefabs();
        }

        private VisualElement CreateCard(PrefabPalette palette, PrefabPalette.Item item)
        {
            var prefab = item.Prefab;
            var card = new VisualElement { tooltip = AssetDatabase.GetAssetPath(prefab) };
            card.AddToClassList("pp-card");
            card.EnableInClassList("pp-card--off", !PrefabPainterState.IsInUse(prefab));

            var thumbnail = new Image { scaleMode = ScaleMode.ScaleToFit };
            thumbnail.AddToClassList("pp-card__thumb");
            LoadThumbnail(thumbnail, prefab);
            card.Add(thumbnail);

            var name = new Label(prefab.name);
            name.AddToClassList("pp-card__name");
            card.Add(name);

            void Toggle(ClickEvent _)
            {
                PrefabPainterState.ToggleInUse(prefab);
                card.EnableInClassList("pp-card--off", !PrefabPainterState.IsInUse(prefab));
            }

            thumbnail.RegisterCallback<ClickEvent>(Toggle);
            name.RegisterCallback<ClickEvent>(Toggle);

            var footer = new VisualElement();
            footer.AddToClassList("pp-card__footer");
            var weight = new FloatField { value = item.Weight, tooltip = "Weight: how often this prefab is picked compared with the others. Zero never picks it." };
            weight.AddToClassList("pp-card__weight");
            weight.RegisterValueChangedCallback(evt =>
            {
                Undo.RecordObject(palette, "Change prefab weight");
                item.Weight = Mathf.Max(0f, evt.newValue);
                EditorUtility.SetDirty(palette);
            });
            footer.Add(weight);

            var remove = new Button(() => RemovePrefab(palette, item)) { text = "x", tooltip = "Remove from the palette" };
            remove.AddToClassList("pp-card__remove");
            footer.Add(remove);
            card.Add(footer);
            return card;
        }

        // The preview of a prefab is generated in the background, so it is polled until it is ready.
        private static void LoadThumbnail(Image image, GameObject prefab)
        {
            var tries = 0;
            image.schedule.Execute(() =>
            {
                var preview = AssetPreview.GetAssetPreview(prefab);
                if (preview != null)
                {
                    image.image = preview;
                }
                else if (++tries > ThumbnailTries)
                {
                    image.image = AssetPreview.GetMiniThumbnail(prefab);
                }
            }).Every(150).Until(() => image.image != null);
        }

        private void RemovePrefab(PrefabPalette palette, PrefabPalette.Item item)
        {
            var index = IndexOf(palette, item);
            if (index < 0)
            {
                return;
            }

            Undo.RecordObject(palette, "Remove prefab from palette");
            palette.RemoveAt(index);
            Persist(palette);
            RenderPrefabs();
        }

        private static int IndexOf(PrefabPalette palette, PrefabPalette.Item item)
        {
            for (var i = 0; i < palette.Items.Count; i++)
            {
                if (palette.Items[i] == item)
                {
                    return i;
                }
            }

            return -1;
        }

        private void AddPrefabs(List<GameObject> prefabs)
        {
            var palette = PrefabPainterState.Palette;
            if (palette == null)
            {
                Report("Choose or create a palette first.", true);
                return;
            }

            if (prefabs.Count == 0)
            {
                Report("No prefabs found. Select prefabs or folders in the Project window.", true);
                return;
            }

            Undo.RecordObject(palette, "Add prefabs to palette");
            var added = 0;
            foreach (var prefab in prefabs)
            {
                if (palette.Add(prefab))
                {
                    added++;
                }
            }

            Persist(palette);
            RenderPrefabs();
            Report(added == 0 ? "Those prefabs are already in the palette." : $"Added {added} prefab{(added == 1 ? string.Empty : "s")}.", added == 0);
        }

        private static List<GameObject> PrefabsFromPaths(IEnumerable<string> pathsOrGuids, bool areGuids)
        {
            var result = new List<GameObject>();
            foreach (var entry in pathsOrGuids)
            {
                CollectPrefabs(areGuids ? AssetDatabase.GUIDToAssetPath(entry) : entry, result);
            }

            return result;
        }

        private static void CollectPrefabs(string path, List<GameObject> result)
        {
            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            if (AssetDatabase.IsValidFolder(path))
            {
                foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { path }))
                {
                    CollectPrefabs(AssetDatabase.GUIDToAssetPath(guid), result);
                }

                return;
            }

            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset != null && PrefabUtility.IsPartOfPrefabAsset(asset) && !result.Contains(asset))
            {
                result.Add(asset);
            }
        }

        private static void Persist(PrefabPalette palette)
        {
            EditorUtility.SetDirty(palette);
            AssetDatabase.SaveAssetIfDirty(palette);
        }

        private void Report(string message, bool isError = false)
        {
            _messages.Clear();
            var box = new HelpBox(message, isError ? HelpBoxMessageType.Warning : HelpBoxMessageType.Info);
            box.AddToClassList("pp-message");
            _messages.Add(box);
        }

        private static string Format(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);
    }
}
