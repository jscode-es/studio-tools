using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Studio.Editor.Core;
using Studio.Editor.UI;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.TerrainToolkit
{
    /// <summary>
    /// One window for the whole terrain workflow: create a terrain, give it a shape, sculpt it with rules, paint
    /// its layers by height and slope, and keep the shape as editable layers. Every change to the terrain is one Undo step.
    /// </summary>
    public sealed class TerrainToolkitWindow : EditorWindow
    {
        private const string StylePath = "Packages/com.studio.terrain/Editor/TerrainToolkit.uss";

        // Target
        private Terrain _terrain;
        private ObjectField _terrainField;
        private Label _terrainInfo;
        private VisualElement _noticeArea;

        // Create
        private string _newName = "Terrain";
        private TerrainSizePreset _sizePreset = TerrainSizePreset.Medium;
        private Vector3 _newSize = TerrainSizes.SizeOf(TerrainSizePreset.Medium);
        private int _newHeightmapResolution = TerrainSizes.HeightmapResolutionOf(TerrainSizePreset.Medium);
        private int _newAlphamapResolution = 512;
        private FloatField _widthField;
        private FloatField _heightField;
        private FloatField _lengthField;
        private DropdownField _heightmapResolutionField;

        // Shape
        private NoisePreset _noisePreset = NoisePreset.Hills;
        private NoiseSettings _noise = NoiseSettings.FromPreset(NoisePreset.Hills, 1234);
        private IntegerField _seedField;
        private FloatField _featureField;
        private IntegerField _octavesField;
        private FloatField _persistenceField;
        private FloatField _lacunarityField;
        private Toggle _ridgedField;
        private FloatField _powerField;
        private FloatField _heightScaleField;
        private FloatField _edgeField;
        private Texture2D _heightmapTexture;
        private bool _rawLittleEndian = true;

        // Sculpt
        private Transform _zone;
        private float _zoneRadius = 30f;
        private float _zoneFalloff = 20f;
        private bool _flattenAtCentre = true;
        private float _flattenHeight;
        private int _smoothIterations = 3;
        private int _erosionIterations = 30;
        private float _talusDegrees = 35f;
        private Transform _pathRoot;
        private float _pathWidth = 6f;
        private float _pathFalloff = 8f;
        private int _pathSmoothing = 8;

        private int _dropletCount = 100000;
        private int _dropletSeed = 1;
        private float _dropletInertia = 0.05f;
        private float _dropletCapacity = 4f;

        // Paint
        private TerrainPaintRules _rules;

        // Vegetation
        private TerrainVegetationRules _vegetationRules;

        // Layers
        private TerrainLayersPanel _layersPanel;

        [MenuItem(StudioMenuPaths.WorldBuilding + "Terrain Toolkit", false, StudioMenuPriority.WorldBuilding)]
        public static void Open()
        {
            var window = GetWindow<TerrainToolkitWindow>();
            window.titleContent = new GUIContent("Terrain Toolkit");
            window.minSize = new Vector2(420f, 460f);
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

            page.Add(Title("Terrain Toolkit", "studio-title"));
            page.Add(Title("Create terrains, shape them, sculpt with rules and paint the layers automatically.", "studio-subtitle"));

            BuildTarget(page);
            _noticeArea = new VisualElement();
            page.Add(_noticeArea);
            BuildCreate(page);
            BuildShape(page);
            BuildSculpt(page);
            BuildPaint(page);
            BuildVegetation(page);
            _layersPanel?.Dispose();
            _layersPanel = new TerrainLayersPanel(page, TryGetTarget, () => _terrain, SetNotice, Run, ProgressBar);

            if (_terrain == null)
            {
                _terrain = Terrain.activeTerrain;
            }

            RefreshTarget();
        }

        private void OnDisable()
        {
            _layersPanel?.Dispose();
            _layersPanel = null;
        }

        private void OnSelectionChange()
        {
            if (_terrainField == null || Selection.activeGameObject == null)
            {
                return;
            }

            var selected = Selection.activeGameObject.GetComponent<Terrain>();
            if (selected != null && selected != _terrain)
            {
                _terrain = selected;
                RefreshTarget();
            }
        }

        // ---- Building the window ----

        private static Label Title(string text, string cssClass)
        {
            var label = new Label(text);
            label.AddToClassList(cssClass);
            return label;
        }

        private static Foldout Section(VisualElement parent, string title, string hint, bool open)
        {
            var foldout = new Foldout { text = title, value = open };
            foldout.AddToClassList("terrain-section");
            if (!string.IsNullOrEmpty(hint))
            {
                foldout.Add(Title(hint, "terrain-hint"));
            }

            parent.Add(foldout);
            return foldout;
        }

        private static VisualElement Row(VisualElement parent)
        {
            var row = new VisualElement();
            row.AddToClassList("terrain-row");
            parent.Add(row);
            return row;
        }

        private static Button AddButton(VisualElement parent, string text, Action action, bool primary = false)
        {
            var button = new Button(action) { text = text };
            if (primary)
            {
                button.AddToClassList("terrain-primary");
            }

            parent.Add(button);
            return button;
        }

        private static FloatField AddFloat(VisualElement parent, string label, float value, Action<float> set, string tooltip = null)
        {
            var field = new FloatField(label) { value = value, tooltip = tooltip };
            field.RegisterValueChangedCallback(evt => set(evt.newValue));
            parent.Add(field);
            return field;
        }

        private static IntegerField AddInt(VisualElement parent, string label, int value, Action<int> set, string tooltip = null)
        {
            var field = new IntegerField(label) { value = value, tooltip = tooltip };
            field.RegisterValueChangedCallback(evt => set(evt.newValue));
            parent.Add(field);
            return field;
        }

        private static Toggle AddToggle(VisualElement parent, string label, bool value, Action<bool> set, string tooltip = null)
        {
            var field = new Toggle(label) { value = value, tooltip = tooltip };
            field.RegisterValueChangedCallback(evt => set(evt.newValue));
            parent.Add(field);
            return field;
        }

        private static ObjectField AddObject<T>(VisualElement parent, string label, T value, Action<T> set, bool allowScene) where T : UnityEngine.Object
        {
            var field = new ObjectField(label) { objectType = typeof(T), allowSceneObjects = allowScene, value = value };
            field.RegisterValueChangedCallback(evt => set(evt.newValue as T));
            parent.Add(field);
            return field;
        }

        private static DropdownField AddResolution(VisualElement parent, string label, int[] values, int current, Action<int> set)
        {
            var choices = new List<string>();
            foreach (var value in values)
            {
                choices.Add(value.ToString(CultureInfo.InvariantCulture));
            }

            var index = Math.Max(0, choices.IndexOf(current.ToString(CultureInfo.InvariantCulture)));
            var field = new DropdownField(label, choices, index);
            field.RegisterValueChangedCallback(evt => set(int.Parse(evt.newValue, CultureInfo.InvariantCulture)));
            parent.Add(field);
            return field;
        }

        private void BuildTarget(VisualElement page)
        {
            _terrainField = AddObject<Terrain>(page, "Terrain", _terrain, terrain =>
            {
                _terrain = terrain;
                RefreshTarget();
            }, true);
            _terrainInfo = Title(string.Empty, "terrain-info");
            page.Add(_terrainInfo);
        }

        private void BuildCreate(VisualElement page)
        {
            var section = Section(page, "1. Create", "A new terrain with a standard size and resolution, saved in Assets/_Project/Terrain.", false);

            var name = new TextField("Name") { value = _newName };
            name.RegisterValueChangedCallback(evt => _newName = evt.newValue);
            section.Add(name);

            var preset = new EnumField("Size", _sizePreset);
            preset.RegisterValueChangedCallback(evt =>
            {
                _sizePreset = (TerrainSizePreset)evt.newValue;
                if (_sizePreset != TerrainSizePreset.Custom)
                {
                    _newSize = TerrainSizes.SizeOf(_sizePreset);
                    _newHeightmapResolution = TerrainSizes.HeightmapResolutionOf(_sizePreset);
                    _widthField.SetValueWithoutNotify(_newSize.x);
                    _heightField.SetValueWithoutNotify(_newSize.y);
                    _lengthField.SetValueWithoutNotify(_newSize.z);
                    _heightmapResolutionField.SetValueWithoutNotify(_newHeightmapResolution.ToString(CultureInfo.InvariantCulture));
                }
            });
            section.Add(preset);

            _widthField = AddFloat(section, "Width (m)", _newSize.x, value => { _newSize.x = value; _sizePreset = TerrainSizePreset.Custom; preset.SetValueWithoutNotify(_sizePreset); });
            _heightField = AddFloat(section, "Height (m)", _newSize.y, value => { _newSize.y = value; _sizePreset = TerrainSizePreset.Custom; preset.SetValueWithoutNotify(_sizePreset); });
            _lengthField = AddFloat(section, "Length (m)", _newSize.z, value => { _newSize.z = value; _sizePreset = TerrainSizePreset.Custom; preset.SetValueWithoutNotify(_sizePreset); });
            _heightmapResolutionField = AddResolution(section, "Heightmap resolution", TerrainSizes.HeightmapResolutions, _newHeightmapResolution, value => _newHeightmapResolution = value);
            AddResolution(section, "Paint resolution", TerrainSizes.AlphamapResolutions, _newAlphamapResolution, value => _newAlphamapResolution = value);

            var row = Row(section);
            AddButton(row, "Create terrain", CreateTerrain, true);
        }

        private void BuildShape(VisualElement page)
        {
            var section = Section(page, "2. Shape", "Generate a relief with noise (the same seed always gives the same terrain), or import a heightmap. Both replace the whole shape.", false);

            var preset = new EnumField("Preset", _noisePreset);
            preset.RegisterValueChangedCallback(evt =>
            {
                _noisePreset = (NoisePreset)evt.newValue;
                _noise = NoiseSettings.FromPreset(_noisePreset, _noise.Seed);
                SyncNoiseFields();
            });
            section.Add(preset);

            _seedField = AddInt(section, "Seed", _noise.Seed, value => _noise.Seed = value);
            _featureField = AddFloat(section, "Feature size (m)", _noise.FeatureSize, value => _noise.FeatureSize = value, "Size of the biggest hills or mountains.");
            _octavesField = AddInt(section, "Octaves", _noise.Octaves, value => _noise.Octaves = value, "Layers of detail, 1 to 8.");
            _persistenceField = AddFloat(section, "Persistence", _noise.Persistence, value => _noise.Persistence = value, "How strong each layer of detail is.");
            _lacunarityField = AddFloat(section, "Lacunarity", _noise.Lacunarity, value => _noise.Lacunarity = value, "How much smaller each layer of detail is.");
            _ridgedField = AddToggle(section, "Ridged", _noise.Ridged, value => _noise.Ridged = value, "Sharp ridges, for mountains.");
            _powerField = AddFloat(section, "Power", _noise.Power, value => _noise.Power = value, "Above 1 flattens the low areas.");
            _heightScaleField = AddFloat(section, "Height used (0-1)", _noise.HeightScale, value => _noise.HeightScale = value, "Fraction of the terrain height the relief may use.");
            _edgeField = AddFloat(section, "Island edge (0-1)", _noise.EdgeFalloff, value => _noise.EdgeFalloff = value, "Sinks the borders of the terrain.");

            BuildNoisePresets(section);

            var row = Row(section);
            AddButton(row, "Random seed", () =>
            {
                _noise.Seed = new System.Random().Next(1, 100000);
                _seedField.SetValueWithoutNotify(_noise.Seed);
            });
            AddButton(row, "Generate relief", GenerateRelief, true);

            section.Add(Title("Import a heightmap", "terrain-subtitle"));
            AddObject<Texture2D>(section, "Texture", _heightmapTexture, texture => _heightmapTexture = texture, false);
            var textureRow = Row(section);
            AddButton(textureRow, "Import from texture", ImportTexture);
            AddToggle(section, "RAW is little-endian (Windows)", _rawLittleEndian, value => _rawLittleEndian = value, "Turn off for RAW files written by Mac tools.");
            var rawRow = Row(section);
            AddButton(rawRow, "Import 16-bit RAW file...", ImportRaw);
        }

        private void BuildSculpt(VisualElement page)
        {
            var section = Section(page, "3. Sculpt with rules", "Flatten and smooth around an object, erode the whole terrain, or open a path along the children of an object.", false);

            section.Add(Title("Zone", "terrain-subtitle"));
            AddObject<Transform>(section, "Centre object", _zone, value => _zone = value, true);
            AddFloat(section, "Radius (m)", _zoneRadius, value => _zoneRadius = value);
            AddFloat(section, "Falloff (m)", _zoneFalloff, value => _zoneFalloff = value, "Metres over which the effect fades out around the radius.");
            AddToggle(section, "Flatten at the centre's height", _flattenAtCentre, value => _flattenAtCentre = value);
            AddFloat(section, "Or flatten to height (m)", _flattenHeight, value => _flattenHeight = value);
            AddInt(section, "Smooth passes", _smoothIterations, value => _smoothIterations = value);
            var zoneRow = Row(section);
            AddButton(zoneRow, "Flatten zone", FlattenZone, true);
            AddButton(zoneRow, "Smooth zone", () => Smooth(true));
            AddButton(zoneRow, "Smooth all", () => Smooth(false));

            section.Add(Title("Erosion", "terrain-subtitle"));
            AddInt(section, "Iterations", _erosionIterations, value => _erosionIterations = value);
            AddFloat(section, "Steepest stable slope (deg)", _talusDegrees, value => _talusDegrees = value, "Material slides down wherever the slope is steeper than this.");
            var erosionRow = Row(section);
            AddButton(erosionRow, "Erode", Erode, true);

            section.Add(Title("Water erosion", "terrain-subtitle"));
            section.Add(Title("Droplets roll downhill, pick up soil and drop it where they slow down. It cuts valleys and builds fans of sediment that the simple erosion above cannot.", "terrain-hint"));
            AddInt(section, "Droplets", _dropletCount, value => _dropletCount = value, "More droplets give deeper valleys and take longer. 100000 suits a 1000 m terrain.");
            AddInt(section, "Seed", _dropletSeed, value => _dropletSeed = value, "The same seed on the same terrain always gives the same result.");
            AddFloat(section, "Inertia", _dropletInertia, value => _dropletInertia = value, "0 follows the slope strictly; higher makes smoother, wider valleys.");
            AddFloat(section, "Carrying capacity", _dropletCapacity, value => _dropletCapacity = value, "How much soil a droplet can carry. Higher cuts deeper.");
            var waterRow = Row(section);
            AddButton(waterRow, "Erode with water", ErodeWithWater, true);

            section.Add(Title("Path", "terrain-subtitle"));
            AddObject<Transform>(section, "Path object", _pathRoot, value => _pathRoot = value, true);
            AddFloat(section, "Width (m)", _pathWidth, value => _pathWidth = value);
            AddFloat(section, "Falloff (m)", _pathFalloff, value => _pathFalloff = value);
            AddInt(section, "Levelling", _pathSmoothing, value => _pathSmoothing = value, "How much the road's height is averaged along its length. Higher is gentler.");
            var pathRow = Row(section);
            AddButton(pathRow, "Carve path", CarvePath, true);
        }

        private void BuildPaint(VisualElement page)
        {
            var section = Section(page, "4. Paint automatically", "The layers are spread by height and slope. The first rule is the base; each later rule is painted over the ones before it.", false);

            AddObject<TerrainPaintRules>(section, "Rules", _rules, value => _rules = value, false);
            var row = Row(section);
            AddButton(row, "New rules asset", CreateRules);
            AddButton(row, "Apply paint", ApplyPaint, true);
        }

        private void BuildVegetation(VisualElement page)
        {
            var section = Section(page, "5. Vegetation", "Places trees and bushes by height and slope, in clumps with clearings, on the terrain's own tree system. Needs a rules asset with a prefab for every rule.", false);

            AddObject<TerrainVegetationRules>(section, "Rules", _vegetationRules, value => _vegetationRules = value, false);
            var row = Row(section);
            AddButton(row, "New rules asset", CreateVegetationRules);
            AddButton(row, "Scatter vegetation", ScatterVegetation, true);
            var clearRow = Row(section);
            AddButton(clearRow, "Remove all trees", ClearVegetation);
        }

        private const string NoisePresetToolId = "studio.terrain.noise";

        private DropdownField _savedReliefs;
        private TextField _savedReliefName;

        private void BuildNoisePresets(VisualElement section)
        {
            section.Add(Title("Saved reliefs", "terrain-subtitle"));
            _savedReliefs = new DropdownField("Saved") { tooltip = "Relief settings you saved before. They are stored for you only, not in the project." };
            section.Add(_savedReliefs);
            _savedReliefName = new TextField("Name") { tooltip = "Saving with an existing name replaces it." };
            section.Add(_savedReliefName);

            var row = Row(section);
            AddButton(row, "Save", SaveNoisePreset);
            AddButton(row, "Load", LoadNoisePreset);
            AddButton(row, "Delete", DeleteNoisePreset);
            RefreshSavedReliefs(null);
        }

        private void RefreshSavedReliefs(string select)
        {
            var names = StudioToolStateStore.Default.For(NoisePresetToolId).PresetNames();
            _savedReliefs.choices = names;
            if (names.Count == 0)
            {
                return;
            }

            var index = select == null ? -1 : names.FindIndex(name => string.Equals(name, select, StringComparison.OrdinalIgnoreCase));
            _savedReliefs.index = index >= 0 ? index : 0;
        }

        private void SaveNoisePreset()
        {
            var store = StudioToolStateStore.Default;
            var name = StudioToolState.NormalizePresetName(_savedReliefName.value);
            if (name.Length == 0)
            {
                StudioLog.Warning("Type a name to save the relief settings.");
                return;
            }

            if (!store.For(NoisePresetToolId).SavePreset(name, JsonUtility.ToJson(_noise), out var replaced))
            {
                StudioLog.Warning("The relief settings could not be saved: there is no room for more than " + StudioToolState.MaxPresets + " saved reliefs.");
                return;
            }

            store.Save();
            RefreshSavedReliefs(name);
            StudioLog.Info((replaced ? "Replaced the saved relief '" : "Saved the relief '") + name + "'.");
        }

        private void LoadNoisePreset()
        {
            var name = _savedReliefs.value;
            if (string.IsNullOrEmpty(name) || !StudioToolStateStore.Default.For(NoisePresetToolId).TryGetPreset(name, out var json))
            {
                StudioLog.Warning("Choose a saved relief to load.");
                return;
            }

            var loaded = new NoiseSettings();
            try
            {
                JsonUtility.FromJsonOverwrite(json, loaded);
            }
            catch (ArgumentException exception)
            {
                StudioLog.Exception("The saved relief '" + name + "' could not be read.", exception);
                return;
            }

            _noise = loaded.Clamped();
            SyncNoiseFields();
            _savedReliefName.SetValueWithoutNotify(name);
        }

        private void DeleteNoisePreset()
        {
            var name = _savedReliefs.value;
            var store = StudioToolStateStore.Default;
            if (string.IsNullOrEmpty(name) || !store.For(NoisePresetToolId).DeletePreset(name))
            {
                return;
            }

            store.Save();
            _savedReliefs.SetValueWithoutNotify(string.Empty);
            RefreshSavedReliefs(null);
        }

        private void SyncNoiseFields()
        {
            _seedField.SetValueWithoutNotify(_noise.Seed);
            _featureField.SetValueWithoutNotify(_noise.FeatureSize);
            _octavesField.SetValueWithoutNotify(_noise.Octaves);
            _persistenceField.SetValueWithoutNotify(_noise.Persistence);
            _lacunarityField.SetValueWithoutNotify(_noise.Lacunarity);
            _ridgedField.SetValueWithoutNotify(_noise.Ridged);
            _powerField.SetValueWithoutNotify(_noise.Power);
            _heightScaleField.SetValueWithoutNotify(_noise.HeightScale);
            _edgeField.SetValueWithoutNotify(_noise.EdgeFalloff);
        }

        private void RefreshTarget()
        {
            _terrainField.SetValueWithoutNotify(_terrain);
            if (_terrain == null || _terrain.terrainData == null)
            {
                _terrainInfo.text = "No terrain picked. Create one below, or select a terrain in the scene.";
                return;
            }

            var data = _terrain.terrainData;
            _terrainInfo.text = string.Format(
                CultureInfo.InvariantCulture,
                "{0} x {1} m, {2} m high - heightmap {3}, paint {4}, {5} layer(s)",
                data.size.x,
                data.size.z,
                data.size.y,
                data.heightmapResolution,
                data.alphamapResolution,
                data.terrainLayers != null ? data.terrainLayers.Length : 0);
        }

        // ---- Notices and helpers ----

        private void SetNotice(string message, HelpBoxMessageType type)
        {
            _noticeArea.Clear();
            _noticeArea.Add(new HelpBox(message, type));
        }

        private void ClearNotice()
        {
            _noticeArea.Clear();
        }

        private bool TryGetTarget(out TerrainData data)
        {
            data = null;
            ClearNotice();
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                SetNotice("Stop Play Mode to edit the terrain.", HelpBoxMessageType.Warning);
                return false;
            }

            if (_terrain == null || _terrain.terrainData == null)
            {
                SetNotice("Pick a terrain first, or create one in section 1.", HelpBoxMessageType.Warning);
                return false;
            }

            data = _terrain.terrainData;
            return true;
        }

        private static bool Confirm(string title, string message, string accept)
        {
            return EditorUtility.DisplayDialog(title, message, accept, "Cancel");
        }

        private void Run(Action action)
        {
            try
            {
                action();
            }
            catch (Exception exception)
            {
                EditorUtility.ClearProgressBar();
                SetNotice("The operation failed: " + exception.Message, HelpBoxMessageType.Error);
                Debug.LogException(exception);
            }
        }

        private static Func<float, bool> ProgressBar(string title)
        {
            return progress => EditorUtility.DisplayCancelableProgressBar(title, "Working... (the Cancel button stops it)", progress);
        }

        private bool TryGetZoneCentre(out Vector2 centre)
        {
            centre = default;
            if (_zone == null)
            {
                SetNotice("Pick the object that marks the centre of the zone.", HelpBoxMessageType.Warning);
                return false;
            }

            centre = TerrainEditing.ToTerrainMeters(_terrain, _zone.position);
            return true;
        }

        // ---- Operations ----

        private void CreateTerrain()
        {
            Run(() =>
            {
                ClearNotice();
                var terrain = TerrainFactory.Create(_newName, _newSize, _newHeightmapResolution, _newAlphamapResolution, out var error);
                if (terrain == null)
                {
                    SetNotice(error, HelpBoxMessageType.Error);
                    return;
                }

                _terrain = terrain;
                Selection.activeGameObject = terrain.gameObject;
                RefreshTarget();
                SetNotice($"Created '{terrain.name}'. Its data is in {TerrainFactory.TerrainFolder}. Next, give it a shape in section 2.", HelpBoxMessageType.Info);
            });
        }

        private void GenerateRelief()
        {
            Run(() =>
            {
                if (!TryGetTarget(out var data))
                {
                    return;
                }

                if (!Confirm("Generate relief", $"This replaces the whole shape of '{_terrain.name}'. You can undo it with Ctrl+Z. Continue?", "Generate"))
                {
                    return;
                }

                float[,] heights;
                try
                {
                    heights = HeightmapGenerator.Generate(_noise, data.heightmapResolution, TerrainEditing.SizeMeters(data), ProgressBar("Generating relief"));
                }
                finally
                {
                    EditorUtility.ClearProgressBar();
                }

                if (heights == null)
                {
                    SetNotice("Cancelled: the terrain was not changed.", HelpBoxMessageType.Info);
                    return;
                }

                TerrainEditing.WriteHeights(data, heights, "Studio Terrain: Generate relief");
                RefreshTarget();
                SetNotice($"Generated the relief with seed {_noise.Seed}.", HelpBoxMessageType.Info);
            });
        }

        private void ImportTexture()
        {
            Run(() =>
            {
                if (!TryGetTarget(out var data))
                {
                    return;
                }

                if (!HeightmapImporter.TryFromTexture(_heightmapTexture, out var source, out var error))
                {
                    SetNotice(error, HelpBoxMessageType.Warning);
                    return;
                }

                ApplyImported(data, source, "texture");
            });
        }

        private void ImportRaw()
        {
            Run(() =>
            {
                if (!TryGetTarget(out var data))
                {
                    return;
                }

                var path = EditorUtility.OpenFilePanel("Import RAW heightmap", string.Empty, "raw,r16");
                if (string.IsNullOrEmpty(path))
                {
                    return;
                }

                if (!HeightmapImporter.TryReadRaw16(File.ReadAllBytes(path), _rawLittleEndian, out var source, out var error))
                {
                    SetNotice(error, HelpBoxMessageType.Warning);
                    return;
                }

                ApplyImported(data, source, Path.GetFileName(path));
            });
        }

        private void ApplyImported(TerrainData data, float[,] source, string origin)
        {
            if (!Confirm("Import heightmap", $"This replaces the whole shape of '{_terrain.name}' with {origin}. You can undo it with Ctrl+Z. Continue?", "Import"))
            {
                return;
            }

            var resolution = data.heightmapResolution;
            var heights = HeightmapOps.Resample(source, resolution, resolution);
            TerrainEditing.WriteHeights(data, heights, "Studio Terrain: Import heightmap");
            RefreshTarget();
            SetNotice($"Imported {origin} ({source.GetLength(1)} x {source.GetLength(0)}) at {resolution} x {resolution}.", HelpBoxMessageType.Info);
        }

        private void FlattenZone()
        {
            Run(() =>
            {
                if (!TryGetTarget(out var data) || !TryGetZoneCentre(out var centre))
                {
                    return;
                }

                var heights = TerrainEditing.ReadHeights(data);
                var size = TerrainEditing.SizeMeters(data);
                var resolution = data.heightmapResolution;
                var mask = HeightmapOps.BuildCircleMask(resolution, resolution, size, centre, Mathf.Max(0f, _zoneRadius), Mathf.Max(0f, _zoneFalloff));
                var target = _flattenAtCentre
                    ? HeightmapOps.SampleBilinear(heights, centre.x / size.x, centre.y / size.y)
                    : _flattenHeight / Mathf.Max(0.0001f, data.size.y);

                HeightmapOps.Flatten(heights, mask, target);
                TerrainEditing.WriteHeights(data, heights, "Studio Terrain: Flatten zone");
                SetNotice($"Flattened the zone at {(target * data.size.y).ToString("0.#", CultureInfo.InvariantCulture)} m.", HelpBoxMessageType.Info);
            });
        }

        private void Smooth(bool zoneOnly)
        {
            Run(() =>
            {
                if (!TryGetTarget(out var data))
                {
                    return;
                }

                float[,] mask = null;
                if (zoneOnly)
                {
                    if (!TryGetZoneCentre(out var centre))
                    {
                        return;
                    }

                    var resolution = data.heightmapResolution;
                    mask = HeightmapOps.BuildCircleMask(resolution, resolution, TerrainEditing.SizeMeters(data), centre, Mathf.Max(0f, _zoneRadius), Mathf.Max(0f, _zoneFalloff));
                }

                var heights = TerrainEditing.ReadHeights(data);
                HeightmapOps.Smooth(heights, Mathf.Clamp(_smoothIterations, 1, 50), mask);
                TerrainEditing.WriteHeights(data, heights, "Studio Terrain: Smooth");
                SetNotice(zoneOnly ? "Smoothed the zone." : "Smoothed the whole terrain.", HelpBoxMessageType.Info);
            });
        }

        private void Erode()
        {
            Run(() =>
            {
                if (!TryGetTarget(out var data))
                {
                    return;
                }

                var heights = TerrainEditing.ReadHeights(data);
                bool completed;
                try
                {
                    completed = HeightmapOps.Erode(heights, data.size, Mathf.Clamp(_erosionIterations, 1, 500), _talusDegrees, ProgressBar("Eroding terrain"));
                }
                finally
                {
                    EditorUtility.ClearProgressBar();
                }

                if (!completed)
                {
                    SetNotice("Cancelled: the terrain was not changed.", HelpBoxMessageType.Info);
                    return;
                }

                TerrainEditing.WriteHeights(data, heights, "Studio Terrain: Erode");
                SetNotice("Eroded the terrain.", HelpBoxMessageType.Info);
            });
        }

        private void ErodeWithWater()
        {
            Run(() =>
            {
                if (!TryGetTarget(out var data))
                {
                    return;
                }

                var settings = new HydraulicErosionSettings(_dropletCount, _dropletSeed, _dropletInertia, _dropletCapacity);
                var heights = TerrainEditing.ReadHeights(data);
                bool completed;
                try
                {
                    completed = HydraulicErosion.Run(heights, data.size, settings, ProgressBar("Eroding terrain with water"));
                }
                finally
                {
                    EditorUtility.ClearProgressBar();
                }

                if (!completed)
                {
                    SetNotice("Cancelled: the terrain was not changed.", HelpBoxMessageType.Info);
                    return;
                }

                TerrainEditing.WriteHeights(data, heights, "Studio Terrain: Water erosion");
                SetNotice("Eroded the terrain with " + settings.Droplets.ToString(CultureInfo.InvariantCulture) + " droplets. Undo with Ctrl+Z.", HelpBoxMessageType.Info);
            });
        }

        private void CarvePath()
        {
            Run(() =>
            {
                if (!TryGetTarget(out var data))
                {
                    return;
                }

                if (_pathRoot == null || _pathRoot.childCount < 2)
                {
                    SetNotice("Pick an object with at least two children. The path goes through them in the order they have in the Hierarchy.", HelpBoxMessageType.Warning);
                    return;
                }

                var points = new List<Vector2>(_pathRoot.childCount);
                foreach (Transform child in _pathRoot)
                {
                    points.Add(TerrainEditing.ToTerrainMeters(_terrain, child.position));
                }

                var heights = TerrainEditing.ReadHeights(data);
                var changed = PathCarver.Carve(heights, data.size, points, Mathf.Max(0.5f, _pathWidth), Mathf.Max(0f, _pathFalloff), Mathf.Max(0, _pathSmoothing));
                TerrainEditing.WriteHeights(data, heights, "Studio Terrain: Carve path");
                SetNotice($"Carved a path through {points.Count} points ({changed} heightmap cells changed).", HelpBoxMessageType.Info);
            });
        }

        private void CreateRules()
        {
            Run(() =>
            {
                ClearNotice();
                TerrainFactory.EnsureTerrainFolder();
                var rules = CreateInstance<TerrainPaintRules>();
                rules.ResetToDefaults();
                var path = AssetDatabase.GenerateUniqueAssetPath(TerrainFactory.TerrainFolder + "/TerrainPaintRules.asset");
                AssetDatabase.CreateAsset(rules, path);
                AssetDatabase.SaveAssets();
                _rules = rules;
                Selection.activeObject = rules;
                EditorGUIUtility.PingObject(rules);
                SetNotice($"Created {path} with sand, snow and rock rules over a grass base. Assign a Terrain Layer to every rule, then press Apply paint.", HelpBoxMessageType.Info);
            });
        }

        private void CreateVegetationRules()
        {
            Run(() =>
            {
                ClearNotice();
                TerrainFactory.EnsureTerrainFolder();
                var rules = CreateInstance<TerrainVegetationRules>();
                rules.ResetToDefaults();
                var path = AssetDatabase.GenerateUniqueAssetPath(TerrainFactory.TerrainFolder + "/TerrainVegetationRules.asset");
                AssetDatabase.CreateAsset(rules, path);
                AssetDatabase.SaveAssets();
                _vegetationRules = rules;
                Selection.activeObject = rules;
                EditorGUIUtility.PingObject(rules);
                SetNotice($"Created {path} with trees, bushes and rocks. Assign a prefab to every rule, then press Scatter vegetation.", HelpBoxMessageType.Info);
            });
        }

        private void ScatterVegetation()
        {
            Run(() =>
            {
                if (!TryGetTarget(out var data))
                {
                    return;
                }

                if (_vegetationRules == null)
                {
                    SetNotice("Pick a vegetation rules asset, or create one with New rules asset.", HelpBoxMessageType.Warning);
                    return;
                }

                var problems = _vegetationRules.FindProblems();
                if (problems.Count > 0)
                {
                    SetNotice("The rules cannot be applied yet:\n- " + string.Join("\n- ", problems), HelpBoxMessageType.Warning);
                    return;
                }

                var existing = data.treeInstances.Length;
                var message = _vegetationRules.ReplaceExisting && existing > 0
                    ? $"This replaces the {existing} trees of '{_terrain.name}'. You can undo it with Ctrl+Z. Continue?"
                    : $"This adds vegetation to '{_terrain.name}'. You can undo it with Ctrl+Z. Continue?";
                if (!Confirm("Scatter vegetation", message, "Scatter"))
                {
                    return;
                }

                var heights = TerrainEditing.ReadHeights(data);
                List<VegetationPoint> points;
                try
                {
                    points = VegetationScatter.Generate(
                        heights, data.size, _vegetationRules.ToData(), _vegetationRules.Seed, _vegetationRules.MaxInstances, ProgressBar("Placing vegetation"));
                }
                finally
                {
                    EditorUtility.ClearProgressBar();
                }

                if (points == null)
                {
                    SetNotice("Cancelled: the terrain was not changed.", HelpBoxMessageType.Info);
                    return;
                }

                var prefabs = new GameObject[_vegetationRules.Rules.Count];
                for (var i = 0; i < prefabs.Length; i++)
                {
                    prefabs[i] = _vegetationRules.Rules[i].Prefab;
                }

                TerrainEditing.WriteTrees(data, prefabs, points, !_vegetationRules.ReplaceExisting, "Studio Terrain: Scatter vegetation");
                RefreshTarget();
                var reachedLimit = points.Count >= _vegetationRules.MaxInstances;
                SetNotice(
                    "Placed " + points.Count.ToString(CultureInfo.InvariantCulture) + " instances."
                    + (reachedLimit ? " The instance limit was reached, so the last rules may have fewer than expected; raise the limit in the rules asset if you need more." : string.Empty),
                    reachedLimit ? HelpBoxMessageType.Warning : HelpBoxMessageType.Info);
            });
        }

        private void ClearVegetation()
        {
            Run(() =>
            {
                if (!TryGetTarget(out var data))
                {
                    return;
                }

                var count = data.treeInstances.Length;
                if (count == 0)
                {
                    SetNotice("The terrain has no trees.", HelpBoxMessageType.Info);
                    return;
                }

                if (!Confirm("Remove all trees", $"This removes the {count} trees of '{_terrain.name}'. You can undo it with Ctrl+Z. Continue?", "Remove"))
                {
                    return;
                }

                TerrainEditing.ClearTrees(data, "Studio Terrain: Remove trees");
                SetNotice($"Removed {count} trees.", HelpBoxMessageType.Info);
            });
        }

        private void ApplyPaint()
        {
            Run(() =>
            {
                if (!TryGetTarget(out var data))
                {
                    return;
                }

                if (_rules == null)
                {
                    SetNotice("Pick a rules asset, or create one with New rules asset.", HelpBoxMessageType.Warning);
                    return;
                }

                var problems = _rules.FindProblems();
                if (problems.Count > 0)
                {
                    SetNotice("The rules cannot be applied yet:\n- " + string.Join("\n- ", problems), HelpBoxMessageType.Warning);
                    return;
                }

                if (!Confirm("Apply paint", $"This replaces the layers and the painting of '{_terrain.name}'. You can undo it with Ctrl+Z. Continue?", "Apply"))
                {
                    return;
                }

                var heights = TerrainEditing.ReadHeights(data);
                float[,,] map;
                try
                {
                    map = SplatCalculator.Compute(heights, data.size, data.alphamapResolution, _rules.ToData(), _rules.Seed, ProgressBar("Painting terrain"));
                }
                finally
                {
                    EditorUtility.ClearProgressBar();
                }

                if (map == null)
                {
                    SetNotice("Cancelled: the terrain was not changed.", HelpBoxMessageType.Info);
                    return;
                }

                TerrainEditing.WriteLayers(data, _rules.GetLayers(), map, "Studio Terrain: Apply paint");
                RefreshTarget();
                SetNotice($"Painted {_rules.Rules.Count} layer(s).", HelpBoxMessageType.Info);
            });
        }
    }
}
