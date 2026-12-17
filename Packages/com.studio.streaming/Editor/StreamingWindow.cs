using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Studio.Editor.Core;
using Studio.Editor.UI;
using Studio.Runtime.Streaming;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.Streaming
{
    /// <summary>
    /// World Streaming in one window: set up the world, split a scene or a terrain into cells, see which cells exist and
    /// are loaded, open several cells to edit them together, and validate the result.
    /// </summary>
    public sealed class StreamingWindow : EditorWindow
    {
        private const string StylePath = "Packages/com.studio.streaming/Editor/StreamingWindow.uss";
        private const int MaxRows = 150;
        private const int MaxMapSide = 40;

        private enum Tab
        {
            World,
            Split,
            Map,
            Validator
        }

        private Tab _tab;
        private VisualElement _tabBar;
        private VisualElement _content;
        private IVisualElementScheduledItem _mapTimer;

        private string _message = string.Empty;
        private string _newWorldName = "World";
        private StreamingReport _report;
        private bool _problemsOnly = true;
        private ScenePreview _preview;
        private Terrain _terrain;
        private int _tiles = 4;
        private readonly HashSet<string> _selected = new HashSet<string>();
        private readonly Dictionary<string, Button> _cellButtons = new Dictionary<string, Button>();

        [MenuItem(StudioMenuPaths.WorldBuilding + "World Streaming", false, StudioMenuPriority.WorldBuilding + 1)]
        public static void Open()
        {
            var window = GetWindow<StreamingWindow>();
            window.titleContent = new GUIContent("World Streaming");
            window.minSize = new Vector2(440f, 480f);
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

            page.Add(MakeLabel("World Streaming", "studio-title"));
            page.Add(MakeLabel("Load and unload a big world in cells around the player. Set up the world, split what you have into cells, see what is loaded and check that nothing is missing.", "studio-subtitle"));

            _tabBar = new VisualElement();
            _tabBar.AddToClassList("sstr-tabs");
            page.Add(_tabBar);
            _content = new VisualElement();
            page.Add(_content);

            ShowTab(_tab);
        }

        private void OnDisable()
        {
            _mapTimer?.Pause();
        }

        private void ShowTab(Tab tab)
        {
            _tab = tab;
            _mapTimer?.Pause();
            _mapTimer = null;
            _tabBar.Clear();
            AddTab(Tab.World, "World");
            AddTab(Tab.Split, "Split");
            AddTab(Tab.Map, "Map");
            AddTab(Tab.Validator, "Validator");
            _content.Clear();
            switch (tab)
            {
                case Tab.World:
                    BuildWorld();
                    break;
                case Tab.Split:
                    BuildSplit();
                    break;
                case Tab.Map:
                    BuildMap();
                    break;
                default:
                    BuildValidator();
                    break;
            }
        }

        private void AddTab(Tab tab, string title)
        {
            var button = new Button(() => ShowTab(tab)) { text = title };
            button.EnableInClassList("sstr-tab--active", tab == _tab);
            _tabBar.Add(button);
        }

        // ---- World ----

        private void BuildWorld()
        {
            var world = StreamingProject.FindWorld();
            _content.Add(MakeMessage());

            var pick = new ObjectField("Streaming World") { objectType = typeof(StreamingWorld), allowSceneObjects = false };
            pick.SetValueWithoutNotify(world);
            pick.RegisterValueChangedCallback(evt =>
            {
                StreamingProject.SelectWorld(evt.newValue as StreamingWorld);
                ShowTab(_tab);
            });
            _content.Add(pick);

            var create = new VisualElement();
            create.AddToClassList("sstr-row");
            var nameField = new TextField("New world") { value = _newWorldName };
            nameField.AddToClassList("sstr-grow");
            nameField.RegisterValueChangedCallback(evt => _newWorldName = evt.newValue);
            create.Add(nameField);
            create.Add(new Button(() =>
            {
                var created = StreamingProject.CreateWorld(string.IsNullOrWhiteSpace(_newWorldName) ? "World" : _newWorldName.Trim());
                _message = "Created " + AssetDatabase.GetAssetPath(created) + ".";
                ShowTab(_tab);
            }) { text = "Create" });
            _content.Add(create);

            if (world == null)
            {
                _content.Add(MakeLabel("The project has no Streaming World yet. A world holds the cell size, the layers with their radii and the list of cell scenes.", "sstr-notice"));
                return;
            }

            _content.Add(MakeLabel("Settings", "sstr-section-title"));
            var serialized = new SerializedObject(world);
            _content.Add(new PropertyField(serialized.FindProperty("_cellSize"), "Cell size (m)"));
            _content.Add(new PropertyField(serialized.FindProperty("_origin"), "Origin (X, Z)"));
            _content.Add(new PropertyField(serialized.FindProperty("_layers"), "Layers"));
            _content.Add(new PropertyField(serialized.FindProperty("_maxConcurrentLoads"), "Max concurrent loads"));
            _content.Add(new PropertyField(serialized.FindProperty("_lookAhead"), "Look ahead (m)"));
            _content.Bind(serialized);
            _content.TrackSerializedObjectValue(serialized, _ => AssetDatabase.SaveAssetIfDirty(world));

            _content.Add(MakeLabel("In the scene", "sstr-section-title"));
            _content.Add(MakeLabel("Add a World Streamer to the scene that stays loaded (the Bootstrap scene is a good place), then point its Focus at the player.", "sstr-notice"));
            _content.Add(new Button(() => AddStreamer(world)) { text = "Add a World Streamer to the open scene" });

            var grid = new Toggle("Draw the cell grid in the Scene view") { value = StreamingEditorSettings.instance.ShowGridInSceneView };
            grid.RegisterValueChangedCallback(evt =>
            {
                StreamingEditorSettings.instance.SetShowGrid(evt.newValue);
                SceneView.RepaintAll();
            });
            _content.Add(grid);
        }

        private void AddStreamer(StreamingWorld world)
        {
            if (EditorApplication.isPlaying)
            {
                _message = "Stop Play mode first.";
                ShowTab(_tab);
                return;
            }

            var go = new GameObject("World Streamer");
            Undo.RegisterCreatedObjectUndo(go, "Add World Streamer");
            var streamer = go.AddComponent<WorldStreamer>();
            var serialized = new SerializedObject(streamer);
            serialized.FindProperty("_world").objectReferenceValue = world;
            var camera = Camera.main;
            if (camera != null)
            {
                serialized.FindProperty("_focus").objectReferenceValue = camera.transform;
            }

            serialized.ApplyModifiedProperties();
            Selection.activeGameObject = go;
            _message = camera != null
                ? "Added a World Streamer that follows the main camera. Point its Focus at the player when you have one."
                : "Added a World Streamer. Assign its Focus (the player) in the Inspector.";
            ShowTab(_tab);
        }

        // ---- Split ----

        private void BuildSplit()
        {
            var world = StreamingProject.FindWorld();
            _content.Add(MakeMessage());
            if (world == null)
            {
                _content.Add(MakeLabel("Create a Streaming World in the World tab first.", "sstr-notice"));
                return;
            }

            BuildSceneSplit(world);
            BuildTerrainSplit(world);
        }

        private void BuildSceneSplit(StreamingWorld world)
        {
            _content.Add(MakeLabel("Split the open scene", "sstr-section-title"));
            _content.Add(MakeLabel("Every top-level object goes to the cell that holds the centre of its bounds. Cameras, audio listeners, directional lights and objects whose name starts with _ stay out. The source scene is not changed.", "sstr-notice"));

            var scene = SceneManager.GetActiveScene();
            _content.Add(MakeLabel("Scene: " + (scene.IsValid() ? (string.IsNullOrEmpty(scene.path) ? "(unsaved)" : scene.path) : "(none)"), "sstr-notice"));

            var result = new VisualElement();
            var bar = new VisualElement();
            bar.AddToClassList("sstr-row");
            bar.Add(new Button(() =>
            {
                if (!CanSplit(scene, out var reason))
                {
                    _message = reason;
                    ShowTab(_tab);
                    return;
                }

                _preview = WorldSceneSplitter.Preview(scene, world, StreamingEditorSettings.instance.ToRules().CrossingTolerance);
                FillPreview(result, world);
            }) { text = "Preview" });

            var apply = new Button(() => ApplySceneSplit(world)) { text = "Split into cells" };
            bar.Add(apply);
            _content.Add(bar);

            var addToBuild = new Toggle("Add the new scenes to the Build Settings") { value = StreamingEditorSettings.instance.AddCellsToBuild };
            addToBuild.RegisterValueChangedCallback(evt => StreamingEditorSettings.instance.SetAddCellsToBuild(evt.newValue));
            _content.Add(addToBuild);

            _content.Add(result);
            FillPreview(result, world);
        }

        private static bool CanSplit(Scene scene, out string reason)
        {
            reason = string.Empty;
            if (EditorApplication.isPlaying)
            {
                reason = "Stop Play mode first.";
            }
            else if (!scene.IsValid() || string.IsNullOrEmpty(scene.path))
            {
                reason = "Save the scene first: the split needs a scene file to come back to.";
            }
            else if (SceneManager.sceneCount > 1)
            {
                reason = "Close the other open scenes first, so only the scene to split is open.";
            }

            return reason.Length == 0;
        }

        private void FillPreview(VisualElement result, StreamingWorld world)
        {
            result.Clear();
            if (_preview == null || _preview.Plan == null)
            {
                return;
            }

            if (world.Layers.Count == 0)
            {
                result.Add(MakeLabel("The world has no layers. Add one in the World tab.", "sstr-error"));
                return;
            }

            var plan = _preview.Plan;
            var box = new VisualElement();
            box.AddToClassList("sstr-plan");
            box.Add(MakeLabel(
                _preview.Items.Count + " object(s) go into " + plan.Cells.Count + " cell scene(s) in "
                + WorldSceneSplitter.DefaultFolder(world) + ". " + _preview.Skipped.Count + " object(s) stay in the source scene.",
                "sstr-notice"));

            var shown = 0;
            for (var i = 0; i < plan.Cells.Count && shown < 30; i++, shown++)
            {
                var cell = plan.Cells[i];
                var layer = cell.Layer < world.Layers.Count ? world.Layers[cell.Layer].Name : cell.Layer.ToString(CultureInfo.InvariantCulture);
                box.Add(MakeLabel("(" + cell.Cell + ") " + layer + ": " + cell.ItemIndexes.Count + " object(s)", "sstr-item__side"));
            }

            if (plan.Cells.Count > shown)
            {
                box.Add(MakeLabel("... and " + (plan.Cells.Count - shown) + " more cell(s).", "sstr-notice"));
            }

            result.Add(box);

            for (var i = 0; i < _preview.Warnings.Count && i < 30; i++)
            {
                result.Add(MakeLabel(_preview.Warnings[i], "sstr-warning sstr-notice"));
            }

            if (_preview.Warnings.Count > 30)
            {
                result.Add(MakeLabel("... and " + (_preview.Warnings.Count - 30) + " more warning(s).", "sstr-notice"));
            }
        }

        private void ApplySceneSplit(StreamingWorld world)
        {
            var scene = SceneManager.GetActiveScene();
            if (!CanSplit(scene, out var reason))
            {
                _message = reason;
                ShowTab(_tab);
                return;
            }

            if (_preview == null || _preview.Plan == null || _preview.Plan.Cells.Count == 0 || world.Layers.Count == 0)
            {
                _message = "Preview the split first. There is nothing to split yet.";
                ShowTab(_tab);
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            // Saving may have changed the scene: work out the split again from what is on disk.
            _preview = WorldSceneSplitter.Preview(scene, world, StreamingEditorSettings.instance.ToRules().CrossingTolerance);
            var folder = WorldSceneSplitter.DefaultFolder(world);
            var question = "Create " + _preview.Plan.Cells.Count + " scene(s) in " + folder + " and add them to '" + world.name
                           + "'? The source scene is not changed on disk. Moving the objects cannot be undone with Ctrl+Z; the scene is reopened afterwards.";
            if (!EditorUtility.DisplayDialog("Split into cells", question, "Split", "Cancel"))
            {
                return;
            }

            _message = WorldSceneSplitter.Apply(_preview, world, folder, StreamingEditorSettings.instance.AddCellsToBuild);
            _preview = null;
            _report = null;
            ShowTab(_tab);
        }

        private void BuildTerrainSplit(StreamingWorld world)
        {
            _content.Add(MakeLabel("Split a terrain", "sstr-section-title"));
            _content.Add(MakeLabel("Cuts one big terrain into square tiles with the same heights and textures. Run Split the open scene afterwards to put each tile in its cell. Trees and details are not copied.", "sstr-notice"));

            var info = MakeLabel(string.Empty, "sstr-notice");
            var field = new ObjectField("Terrain") { objectType = typeof(Terrain), allowSceneObjects = true };
            field.SetValueWithoutNotify(_terrain);
            var tiles = new SliderInt("Tiles per side", 2, 16) { value = _tiles, showInputField = true };
            var apply = new Button(() => ApplyTerrainSplit(world)) { text = "Split terrain" };

            void Refresh()
            {
                if (_terrain == null || _terrain.terrainData == null)
                {
                    info.text = "Pick a terrain from the scene.";
                    apply.SetEnabled(false);
                    return;
                }

                var plan = PlanFor(world);
                var text = plan.IsValid
                    ? plan.TileCount + " tiles of " + plan.TileSize.ToString("0.##", CultureInfo.InvariantCulture) + " m ("
                      + plan.TileHeightmapResolution + " heightmap, " + plan.TileAlphamapResolution + " alphamap)."
                    : "Cannot split: " + string.Join(" ", plan.Problems);
                if (plan.Notes.Count > 0)
                {
                    text += "\n" + string.Join("\n", plan.Notes);
                }

                info.text = text;
                apply.SetEnabled(plan.IsValid);
            }

            field.RegisterValueChangedCallback(evt =>
            {
                _terrain = evt.newValue as Terrain;
                Refresh();
            });
            tiles.RegisterValueChangedCallback(evt =>
            {
                _tiles = evt.newValue;
                Refresh();
            });

            _content.Add(field);
            _content.Add(tiles);
            _content.Add(info);
            _content.Add(apply);
            Refresh();
        }

        private TerrainSplitPlan PlanFor(StreamingWorld world)
        {
            var data = _terrain.terrainData;
            return TerrainSplitPlan.Create(data.heightmapResolution, data.alphamapResolution, data.size.x, data.size.z, _tiles, world.CellSize);
        }

        private void ApplyTerrainSplit(StreamingWorld world)
        {
            if (_terrain == null || _terrain.terrainData == null)
            {
                return;
            }

            if (EditorApplication.isPlaying)
            {
                _message = "Stop Play mode first.";
                ShowTab(_tab);
                return;
            }

            var plan = PlanFor(world);
            var folder = StreamingProject.ScenesFolder + "/" + world.name + "/Terrain";
            var question = "Create " + plan.TileCount + " terrain tiles in " + folder + " and hide '" + _terrain.name + "'? Undo can bring the objects back, but the new terrain data assets stay in the project.";
            if (!plan.IsValid || !EditorUtility.DisplayDialog("Split terrain", question, "Split", "Cancel"))
            {
                return;
            }

            _message = TerrainSplitter.Apply(_terrain, plan, folder);
            _terrain = null;
            ShowTab(_tab);
        }

        // ---- Map ----

        private void BuildMap()
        {
            var world = StreamingProject.FindWorld();
            _cellButtons.Clear();
            _content.Add(MakeMessage());
            if (world == null || world.Cells.Count == 0)
            {
                _content.Add(MakeLabel(world == null ? "Create a Streaming World in the World tab first." : "The world has no cells yet. Split a scene or a terrain in the Split tab.", "sstr-notice"));
                return;
            }

            var minX = int.MaxValue;
            var minZ = int.MaxValue;
            var maxX = int.MinValue;
            var maxZ = int.MinValue;
            for (var i = 0; i < world.Cells.Count; i++)
            {
                minX = Math.Min(minX, world.Cells[i].X);
                maxX = Math.Max(maxX, world.Cells[i].X);
                minZ = Math.Min(minZ, world.Cells[i].Z);
                maxZ = Math.Max(maxZ, world.Cells[i].Z);
            }

            var legend = new VisualElement();
            legend.AddToClassList("sstr-legend");
            legend.Add(MakeLabel("grey: closed", string.Empty));
            legend.Add(MakeLabel("blue: open in the Editor", string.Empty));
            legend.Add(MakeLabel("yellow: loading", string.Empty));
            legend.Add(MakeLabel("green: loaded in Play mode", string.Empty));
            _content.Add(legend);

            if (maxX - minX + 1 > MaxMapSide || maxZ - minZ + 1 > MaxMapSide)
            {
                _content.Add(MakeLabel("The world spans more than " + MaxMapSide + " cells on a side, too many to draw as a grid. Use the Scene view overlay, which draws the cells around you.", "sstr-notice"));
                return;
            }

            var map = new VisualElement();
            map.AddToClassList("sstr-map");
            for (var z = maxZ; z >= minZ; z--)
            {
                var row = new VisualElement();
                row.AddToClassList("sstr-map-row");
                for (var x = minX; x <= maxX; x++)
                {
                    row.Add(MakeCellButton(world, x, z));
                }

                map.Add(row);
            }

            _content.Add(map);

            var bar = new VisualElement();
            bar.AddToClassList("sstr-row");
            bar.Add(new Button(() => OpenSelected(world)) { text = "Open selected" });
            bar.Add(new Button(() => CloseSelected(world)) { text = "Close selected" });
            bar.Add(new Button(() =>
            {
                _selected.Clear();
                RefreshMap(world);
            }) { text = "Clear selection" });
            _content.Add(bar);
            _content.Add(MakeLabel("Click cells to select them, then open them together to edit across the border. The size in a cell's tooltip is the scene file on disk.", "sstr-notice"));

            RefreshMap(world);
            _mapTimer = _content.schedule.Execute(() => RefreshMap(world)).Every(500);
        }

        private Button MakeCellButton(StreamingWorld world, int x, int z)
        {
            var key = x + "/" + z;
            var entry = FindEntry(world, x, z);
            var button = new Button { text = entry == null ? string.Empty : x + "," + z };
            button.AddToClassList("sstr-cell");
            if (entry == null)
            {
                button.SetEnabled(false);
                return button;
            }

            button.AddToClassList("sstr-cell--defined");
            button.tooltip = DescribeCell(entry);
            button.clicked += () =>
            {
                if (!_selected.Add(key))
                {
                    _selected.Remove(key);
                }

                RefreshMap(world);
            };
            _cellButtons[key] = button;
            return button;
        }

        private static CellEntry FindEntry(StreamingWorld world, int x, int z)
        {
            for (var i = 0; i < world.Cells.Count; i++)
            {
                if (world.Cells[i].X == x && world.Cells[i].Z == z)
                {
                    return world.Cells[i];
                }
            }

            return null;
        }

        private static string DescribeCell(CellEntry entry)
        {
            var lines = new List<string>();
            for (var i = 0; i < entry.Scenes.Count; i++)
            {
                var path = entry.Scenes[i].Scene;
                var size = string.Empty;
                if (!string.IsNullOrEmpty(path) && File.Exists(path))
                {
                    size = "  " + (new FileInfo(path).Length / (1024f * 1024f)).ToString("F2", CultureInfo.InvariantCulture) + " MB";
                }

                lines.Add("layer " + entry.Scenes[i].Layer + ": " + (string.IsNullOrEmpty(path) ? "(no scene)" : path) + size);
            }

            return string.Join("\n", lines);
        }

        private void RefreshMap(StreamingWorld world)
        {
            var playing = new Dictionary<string, WorldStreamer.CellState>();
            if (EditorApplication.isPlaying && WorldStreamer.Active != null)
            {
                var cells = new List<WorldStreamer.CellInfo>();
                WorldStreamer.Active.GetCells(cells);
                for (var i = 0; i < cells.Count; i++)
                {
                    var key = cells[i].Key.Cell.X + "/" + cells[i].Key.Cell.Z;
                    if (!playing.ContainsKey(key) || cells[i].State == WorldStreamer.CellState.Loaded)
                    {
                        playing[key] = cells[i].State;
                    }
                }
            }

            foreach (var pair in _cellButtons)
            {
                var button = pair.Value;
                var parts = pair.Key.Split('/');
                var entry = FindEntry(world, int.Parse(parts[0], CultureInfo.InvariantCulture), int.Parse(parts[1], CultureInfo.InvariantCulture));

                var open = false;
                if (entry != null)
                {
                    for (var s = 0; s < entry.Scenes.Count && !open; s++)
                    {
                        var scene = SceneManager.GetSceneByPath(entry.Scenes[s].Scene);
                        open = scene.IsValid() && scene.isLoaded;
                    }
                }

                var hasState = playing.TryGetValue(pair.Key, out var state);
                button.EnableInClassList("sstr-cell--loaded", hasState && state == WorldStreamer.CellState.Loaded);
                button.EnableInClassList("sstr-cell--loading", hasState && state != WorldStreamer.CellState.Loaded);
                button.EnableInClassList("sstr-cell--open", !hasState && open);
                button.EnableInClassList("sstr-cell--selected", _selected.Contains(pair.Key));
            }
        }

        private void OpenSelected(StreamingWorld world)
        {
            if (EditorApplication.isPlaying)
            {
                _message = "Stop Play mode first.";
                ShowTab(_tab);
                return;
            }

            var opened = 0;
            foreach (var key in _selected)
            {
                var entry = EntryOf(world, key);
                for (var s = 0; entry != null && s < entry.Scenes.Count; s++)
                {
                    var path = entry.Scenes[s].Scene;
                    if (string.IsNullOrEmpty(path) || AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null)
                    {
                        continue;
                    }

                    var scene = SceneManager.GetSceneByPath(path);
                    if (!scene.IsValid() || !scene.isLoaded)
                    {
                        EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                        opened++;
                    }
                }
            }

            _message = opened == 0 ? "Nothing to open: select cells that are closed." : "Opened " + opened + " scene(s) additively.";
            ShowTab(_tab);
        }

        private void CloseSelected(StreamingWorld world)
        {
            if (EditorApplication.isPlaying)
            {
                _message = "Stop Play mode first.";
                ShowTab(_tab);
                return;
            }

            var closed = 0;
            foreach (var key in _selected)
            {
                var entry = EntryOf(world, key);
                for (var s = 0; entry != null && s < entry.Scenes.Count; s++)
                {
                    var scene = SceneManager.GetSceneByPath(entry.Scenes[s].Scene);
                    if (scene.IsValid() && scene.isLoaded && SceneManager.sceneCount > 1
                        && EditorSceneManager.CloseScene(scene, true))
                    {
                        closed++;
                    }
                }
            }

            _message = closed == 0 ? "Nothing to close." : "Closed " + closed + " scene(s). Unsaved changes in them were not kept: save before closing.";
            ShowTab(_tab);
        }

        private static CellEntry EntryOf(StreamingWorld world, string key)
        {
            var parts = key.Split('/');
            return FindEntry(world, int.Parse(parts[0], CultureInfo.InvariantCulture), int.Parse(parts[1], CultureInfo.InvariantCulture));
        }

        // ---- Validator ----

        private void BuildValidator()
        {
            var world = StreamingProject.FindWorld();
            if (world == null)
            {
                _content.Add(MakeLabel("Create a Streaming World in the World tab first.", "sstr-notice"));
                return;
            }

            _content.Add(MakeLabel("Checks the world, the cell scene files and the Build Settings. Cells that are open in the Editor are also inspected for empty scenes and objects that cross their border.", "sstr-notice"));
            var bar = new VisualElement();
            bar.AddToClassList("sstr-row");
            var list = new VisualElement();
            var status = MakeLabel(_report == null ? string.Empty : _report.Summary(), "sstr-notice");
            bar.Add(new Button(() =>
            {
                _report = StreamingValidator.Analyze(StreamingProject.Collect(world, true), StreamingEditorSettings.instance.ToRules());
                status.text = _report.Summary();
                FillReport(list);
            }) { text = "Check the world" });
            var problems = new Toggle("Problems only") { value = _problemsOnly };
            problems.RegisterValueChangedCallback(evt =>
            {
                _problemsOnly = evt.newValue;
                FillReport(list);
            });
            bar.Add(problems);
            _content.Add(bar);
            _content.Add(status);
            _content.Add(list);
            FillReport(list);
        }

        private void FillReport(VisualElement list)
        {
            list.Clear();
            if (_report == null)
            {
                return;
            }

            var shown = 0;
            for (var i = 0; i < _report.Findings.Count; i++)
            {
                var finding = _report.Findings[i];
                if (_problemsOnly && finding.Severity == StreamingSeverity.Info)
                {
                    continue;
                }

                if (shown >= MaxRows)
                {
                    list.Add(MakeLabel("Showing the first " + MaxRows + " rows.", "sstr-notice"));
                    return;
                }

                shown++;
                list.Add(BuildFinding(finding));
            }

            if (shown == 0)
            {
                list.Add(MakeLabel("No problems found.", "sstr-notice"));
            }
        }

        private static VisualElement BuildFinding(StreamingFinding finding)
        {
            var item = new VisualElement();
            item.AddToClassList("sstr-item");
            var main = MakeLabel(finding.Message, "sstr-item__main");
            main.AddToClassList(finding.Severity == StreamingSeverity.Error ? "sstr-error" : finding.Severity == StreamingSeverity.Warning ? "sstr-warning" : "sstr-info");
            item.Add(main);
            var location = finding.Location;
            item.RegisterCallback<ClickEvent>(evt => Ping(location));
            return item;
        }

        private static void Ping(string location)
        {
            if (string.IsNullOrEmpty(location))
            {
                return;
            }

            var target = AssetDatabase.LoadAssetAtPath<SceneAsset>(location);
            if (target != null)
            {
                Selection.activeObject = target;
                EditorGUIUtility.PingObject(target);
            }
        }

        // ---- Helpers ----

        private Label MakeMessage()
        {
            return MakeLabel(_message, "sstr-message");
        }

        private static Label MakeLabel(string text, string classes)
        {
            var label = new Label(text);
            foreach (var name in classes.Split(' '))
            {
                if (name.Length > 0)
                {
                    label.AddToClassList(name);
                }
            }

            return label;
        }
    }
}
