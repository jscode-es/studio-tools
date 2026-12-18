using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.TerrainToolkit
{
    internal delegate bool TerrainTargetGetter(out TerrainData data);

    /// <summary>
    /// Section 6 of the Terrain Toolkit window: pick or create a <see cref="TerrainLayerStack"/>, edit its layers and
    /// apply them. Layers with an area or a path also draw in the Scene view, with handles to move them.
    /// </summary>
    internal sealed class TerrainLayersPanel : IDisposable
    {
        private const int MaxLiveResolution = 1025;
        private const long LiveDelayMs = 350;
        private const string StackSessionKey = "Studio.Terrain.LayerStack";

        private readonly TerrainTargetGetter _tryGetTarget;
        private readonly Func<Terrain> _getTerrain;
        private readonly Action<string, HelpBoxMessageType> _notice;
        private readonly Action<Action> _run;
        private readonly Func<string, Func<float, bool>> _progress;
        private readonly HashSet<TerrainShapeLayer> _open = new HashSet<TerrainShapeLayer>();

        private readonly Foldout _section;
        private readonly ObjectField _stackField;
        private readonly Toggle _liveToggle;
        private readonly VisualElement _list;

        private TerrainLayerStack _stack;
        private TerrainLayerKind _newKind = TerrainLayerKind.Hill;
        private bool _live;
        private int _liveVersion;
        private bool _rebuildPending;
        private bool _disposed;

        public TerrainLayersPanel(
            VisualElement page,
            TerrainTargetGetter tryGetTarget,
            Func<Terrain> getTerrain,
            Action<string, HelpBoxMessageType> notice,
            Action<Action> run,
            Func<string, Func<float, bool>> progress)
        {
            _tryGetTarget = tryGetTarget;
            _getTerrain = getTerrain;
            _notice = notice;
            _run = run;
            _progress = progress;

            _section = new Foldout { text = "6. Layers (non-destructive)", value = false };
            _section.AddToClassList("terrain-section");
            _section.Add(MakeLabel("The shape of the terrain is a base heightmap plus layers: noise, hills, plateaus, smoothing, roads and rivers. Edit any layer and apply again: the terrain is rebuilt from the base, so nothing is lost. Sculpting by hand is overwritten by the next apply.", "terrain-hint"));
            page.Add(_section);

            _stackField = new ObjectField("Stack") { objectType = typeof(TerrainLayerStack), allowSceneObjects = false };
            _stackField.RegisterValueChangedCallback(evt => SetStack(evt.newValue as TerrainLayerStack));
            _section.Add(_stackField);

            var row = MakeRow(_section);
            AddButton(row, "New stack from this terrain", CreateStack);
            AddButton(row, "Apply layers", Apply, true);
            var row2 = MakeRow(_section);
            AddButton(row2, "Restore base", RestoreBase);
            AddButton(row2, "Use terrain as base", UseTerrainAsBase);

            _liveToggle = new Toggle("Live update") { tooltip = "Applies the stack a moment after every change. Only for heightmaps up to " + MaxLiveResolution.ToString(CultureInfo.InvariantCulture) + "." };
            _liveToggle.RegisterValueChangedCallback(evt =>
            {
                _live = evt.newValue;
                ScheduleLive();
            });
            _section.Add(_liveToggle);

            var addRow = MakeRow(_section);
            var kind = new EnumField("Add layer", _newKind);
            kind.RegisterValueChangedCallback(evt => _newKind = (TerrainLayerKind)evt.newValue);
            addRow.Add(kind);
            AddButton(addRow, "Add", AddLayer);

            _list = new VisualElement();
            _section.Add(_list);

            Undo.undoRedoPerformed += OnUndoRedo;
            SceneView.duringSceneGui += OnSceneGui;

            var remembered = SessionState.GetString(StackSessionKey, string.Empty);
            if (!string.IsNullOrEmpty(remembered))
            {
                _stack = AssetDatabase.LoadAssetAtPath<TerrainLayerStack>(AssetDatabase.GUIDToAssetPath(remembered));
                _stackField.SetValueWithoutNotify(_stack);
            }

            RebuildList();
        }

        public void Dispose()
        {
            _disposed = true;
            Undo.undoRedoPerformed -= OnUndoRedo;
            SceneView.duringSceneGui -= OnSceneGui;
        }

        // ---- Stack ----

        private void SetStack(TerrainLayerStack stack)
        {
            _stack = stack;
            _open.Clear();
            SessionState.SetString(StackSessionKey, stack != null ? AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(stack)) : string.Empty);
            _stackField.SetValueWithoutNotify(stack);
            RebuildList();
            SceneView.RepaintAll();
        }

        private void CreateStack()
        {
            _run(() =>
            {
                if (!_tryGetTarget(out var data))
                {
                    return;
                }

                var stack = TerrainLayerStackService.Create(data, _getTerrain().name);
                SetStack(stack);
                _notice("Created " + AssetDatabase.GetAssetPath(stack) + ". Its base is the terrain as it is now. Add layers and press Apply layers.", HelpBoxMessageType.Info);
            });
        }

        private bool RequireStack()
        {
            if (_stack != null)
            {
                return true;
            }

            _notice("Pick a layer stack first, or create one from this terrain.", HelpBoxMessageType.Warning);
            return false;
        }

        private void Apply()
        {
            _run(() =>
            {
                if (!_tryGetTarget(out var data) || !RequireStack())
                {
                    return;
                }

                var result = RunApply(data, false);
                if (result.Status == StackApplyStatus.TerrainChanged)
                {
                    var choice = EditorUtility.DisplayDialogComplex(
                        "The terrain was changed",
                        result.Message + "\n\nDiscard those changes, or keep them by making the terrain as it is now the new base.",
                        "Discard changes and apply",
                        "Cancel",
                        "Keep as new base");
                    if (choice == 0)
                    {
                        result = RunApply(data, true);
                    }
                    else if (choice == 2)
                    {
                        TerrainLayerStackService.CaptureBase(_stack, data);
                        result = RunApply(data, false);
                    }
                    else
                    {
                        return;
                    }
                }

                _notice(result.Message, result.Succeeded ? HelpBoxMessageType.Info : HelpBoxMessageType.Warning);
            });
        }

        private StackApplyResult RunApply(TerrainData data, bool force)
        {
            try
            {
                return TerrainLayerStackService.Apply(_stack, data, force, _progress("Applying terrain layers"));
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        private void RestoreBase()
        {
            _run(() =>
            {
                if (!_tryGetTarget(out var data) || !RequireStack())
                {
                    return;
                }

                var result = TerrainLayerStackService.RestoreBase(_stack, data);
                _notice(result.Message, result.Succeeded ? HelpBoxMessageType.Info : HelpBoxMessageType.Warning);
            });
        }

        private void UseTerrainAsBase()
        {
            _run(() =>
            {
                if (!_tryGetTarget(out var data) || !RequireStack())
                {
                    return;
                }

                if (!EditorUtility.DisplayDialog(
                        "Use the terrain as base?",
                        "The saved base heightmap is replaced by the terrain as it is now. The old base cannot be recovered. The layers stay in the stack but are not applied until you press Apply layers.",
                        "Replace base",
                        "Cancel"))
                {
                    return;
                }

                TerrainLayerStackService.CaptureBase(_stack, data);
                _notice("The terrain as it is now is the new base.", HelpBoxMessageType.Info);
            });
        }

        private void ScheduleLive()
        {
            if (!_live || _stack == null || _disposed)
            {
                return;
            }

            var version = ++_liveVersion;
            _section.schedule.Execute(() =>
            {
                if (version == _liveVersion && _live && !_disposed)
                {
                    ApplyLive();
                }
            }).StartingIn(LiveDelayMs);
        }

        private void ApplyLive()
        {
            _run(() =>
            {
                if (!_tryGetTarget(out var data))
                {
                    StopLive();
                    return;
                }

                if (data.heightmapResolution > MaxLiveResolution)
                {
                    StopLive();
                    _notice("Live update is only for heightmaps up to " + MaxLiveResolution.ToString(CultureInfo.InvariantCulture) + ". Use Apply layers.", HelpBoxMessageType.Info);
                    return;
                }

                var result = TerrainLayerStackService.Apply(_stack, data, false, null);
                if (!result.Succeeded)
                {
                    StopLive();
                    _notice("Live update stopped. " + result.Message, HelpBoxMessageType.Warning);
                }
            });
        }

        private void StopLive()
        {
            _live = false;
            _liveToggle.SetValueWithoutNotify(false);
        }

        // ---- Layers ----

        private void AddLayer()
        {
            if (!RequireStack())
            {
                return;
            }

            var terrain = _getTerrain();
            var size = terrain != null && terrain.terrainData != null ? new Vector2(terrain.terrainData.size.x, terrain.terrainData.size.z) : new Vector2(1000f, 1000f);
            var layer = TerrainShapeLayer.Create(_newKind, size);
            Edit(() => _stack.Layers.Add(layer), true);
            _open.Add(layer);
            RebuildList();
        }

        private void MoveLayer(int index, int delta)
        {
            var target = index + delta;
            if (target < 0 || target >= _stack.Layers.Count)
            {
                return;
            }

            Edit(() =>
            {
                var layer = _stack.Layers[index];
                _stack.Layers.RemoveAt(index);
                _stack.Layers.Insert(target, layer);
            }, true);
        }

        private void RemoveLayer(int index)
        {
            Edit(() =>
            {
                _open.Remove(_stack.Layers[index]);
                _stack.Layers.RemoveAt(index);
            }, true);
        }

        /// <summary>Records the stack for Undo, makes the change, and queues the live update. Structural changes rebuild the list.</summary>
        private void Edit(Action change, bool structural = false)
        {
            Undo.RecordObject(_stack, "Studio Terrain: Edit layer");
            change();
            EditorUtility.SetDirty(_stack);
            SceneView.RepaintAll();
            if (structural)
            {
                RequestRebuild();
            }

            ScheduleLive();
        }

        private void RequestRebuild()
        {
            if (_rebuildPending || _disposed)
            {
                return;
            }

            _rebuildPending = true;
            _section.schedule.Execute(() =>
            {
                _rebuildPending = false;
                if (!_disposed)
                {
                    RebuildList();
                }
            }).StartingIn(50);
        }

        private void OnUndoRedo()
        {
            if (!_disposed)
            {
                RebuildList();
                ScheduleLive();
            }
        }

        private void RebuildList()
        {
            _list.Clear();
            if (_stack == null)
            {
                _list.Add(MakeLabel("No stack picked. Create one from this terrain: its current shape becomes the base.", "terrain-hint"));
                return;
            }

            if (_stack.Layers.Count == 0)
            {
                _list.Add(MakeLabel("The stack has no layers yet. Add one above.", "terrain-hint"));
                return;
            }

            for (var i = 0; i < _stack.Layers.Count; i++)
            {
                if (_stack.Layers[i] != null)
                {
                    _list.Add(BuildCard(_stack.Layers[i], i));
                }
            }
        }

        private VisualElement BuildCard(TerrainShapeLayer layer, int index)
        {
            var card = new VisualElement();
            card.AddToClassList("terrain-layer");
            if (!layer.Enabled)
            {
                card.AddToClassList("terrain-layer-off");
            }

            var header = MakeRow(card);
            var enabled = new Toggle { value = layer.Enabled, tooltip = "Enabled" };
            enabled.RegisterValueChangedCallback(evt => Edit(() => layer.Enabled = evt.newValue, true));
            header.Add(enabled);

            var title = MakeLabel((index + 1).ToString(CultureInfo.InvariantCulture) + ". " + layer.Name + " (" + layer.Kind + ")", "terrain-layer-title");
            header.Add(title);
            var index1 = index;
            AddButton(header, "Up", () => MoveLayer(index1, -1));
            AddButton(header, "Down", () => MoveLayer(index1, 1));
            AddButton(header, "Remove", () => RemoveLayer(index1));

            var foldout = new Foldout { text = "Settings", value = _open.Contains(layer) };
            foldout.RegisterValueChangedCallback(evt =>
            {
                if (evt.target != foldout)
                {
                    return;
                }

                if (evt.newValue)
                {
                    _open.Add(layer);
                }
                else
                {
                    _open.Remove(layer);
                }

                SceneView.RepaintAll();
            });
            card.Add(foldout);

            var name = new TextField("Name") { value = layer.Name };
            name.RegisterValueChangedCallback(evt =>
            {
                Edit(() => layer.Name = evt.newValue);
                title.text = (index1 + 1).ToString(CultureInfo.InvariantCulture) + ". " + evt.newValue + " (" + layer.Kind + ")";
            });
            foldout.Add(name);

            var opacity = new Slider("Opacity", 0f, 1f) { value = layer.Opacity, showInputField = true };
            opacity.RegisterValueChangedCallback(evt => Edit(() => layer.Opacity = evt.newValue));
            foldout.Add(opacity);

            switch (layer.Kind)
            {
                case TerrainLayerKind.Noise:
                    BuildNoiseFields(foldout, layer);
                    break;
                case TerrainLayerKind.Hill:
                    BuildAreaFields(foldout, layer);
                    AddFloat(foldout, "Height (m)", layer.Height, value => layer.Height = value, "How much the ground rises at the centre. Negative digs a pit.");
                    break;
                case TerrainLayerKind.Plateau:
                    BuildAreaFields(foldout, layer);
                    AddToggle(foldout, "Use ground height", layer.UseGroundHeight, value => layer.UseGroundHeight = value, "Keep the height the terrain has at the centre.", true);
                    if (!layer.UseGroundHeight)
                    {
                        AddFloat(foldout, "Height (m)", layer.Height, value => layer.Height = value, "Height of the flat area above the terrain's lowest point.");
                    }

                    break;
                case TerrainLayerKind.Smooth:
                    AddToggle(foldout, "Limit to an area", layer.UseArea, value => layer.UseArea = value, null, true);
                    if (layer.UseArea)
                    {
                        BuildAreaFields(foldout, layer);
                    }

                    AddInt(foldout, "Iterations", layer.Iterations, value => layer.Iterations = Mathf.Clamp(value, 1, 50));
                    break;
                case TerrainLayerKind.Road:
                    BuildPathFields(foldout, layer, false);
                    break;
                case TerrainLayerKind.River:
                    BuildPathFields(foldout, layer, true);
                    break;
            }

            return card;
        }

        private void BuildNoiseFields(VisualElement parent, TerrainShapeLayer layer)
        {
            var blend = new EnumField("Blend", layer.Blend) { tooltip = "Add puts the noise on top of the terrain. Max keeps the higher. Replace swaps the terrain for the noise." };
            blend.RegisterValueChangedCallback(evt => Edit(() => layer.Blend = (TerrainNoiseBlend)evt.newValue));
            parent.Add(blend);

            AddToggle(parent, "Limit to an area", layer.UseArea, value => layer.UseArea = value, null, true);
            if (layer.UseArea)
            {
                BuildAreaFields(parent, layer);
            }

            var preset = new EnumField("Load preset", NoisePreset.Hills);
            preset.RegisterValueChangedCallback(evt => Edit(() => layer.Noise = NoiseSettings.FromPreset((NoisePreset)evt.newValue, layer.Noise.Seed), true));
            parent.Add(preset);

            var noise = layer.Noise;
            AddInt(parent, "Seed", noise.Seed, value => noise.Seed = value);
            AddFloat(parent, "Feature size (m)", noise.FeatureSize, value => noise.FeatureSize = value);
            AddInt(parent, "Octaves", noise.Octaves, value => noise.Octaves = value);
            AddFloat(parent, "Persistence", noise.Persistence, value => noise.Persistence = value);
            AddFloat(parent, "Lacunarity", noise.Lacunarity, value => noise.Lacunarity = value);
            AddToggle(parent, "Ridged", noise.Ridged, value => noise.Ridged = value);
            AddFloat(parent, "Power", noise.Power, value => noise.Power = value);
            AddFloat(parent, "Height scale", noise.HeightScale, value => noise.HeightScale = value, "Fraction of the terrain height this layer may add (0 to 1).");
            AddFloat(parent, "Edge falloff", noise.EdgeFalloff, value => noise.EdgeFalloff = value);
        }

        private void BuildAreaFields(VisualElement parent, TerrainShapeLayer layer)
        {
            var center = new Vector2Field("Centre (m)") { value = layer.Center, tooltip = "Position inside the terrain, in metres." };
            center.RegisterValueChangedCallback(evt => Edit(() => layer.Center = evt.newValue));
            parent.Add(center);
            AddButton(MakeRow(parent), "Centre on selected object", () =>
            {
                var terrain = _getTerrain();
                var selected = Selection.activeTransform;
                if (terrain == null || selected == null)
                {
                    _notice("Select an object in the scene first.", HelpBoxMessageType.Warning);
                    return;
                }

                Edit(() => layer.Center = TerrainEditing.ToTerrainMeters(terrain, selected.position), true);
            });
            AddFloat(parent, "Radius (m)", layer.Radius, value => layer.Radius = value);
            AddFloat(parent, "Falloff (m)", layer.Falloff, value => layer.Falloff = value, "Metres over which the edge eases out.");
        }

        private void BuildPathFields(VisualElement parent, TerrainShapeLayer layer, bool river)
        {
            AddFloat(parent, "Width (m)", layer.Width, value => layer.Width = value);
            AddFloat(parent, "Falloff (m)", layer.Falloff, value => layer.Falloff = value, "Width of the banks that blend into the ground.");
            if (river)
            {
                AddFloat(parent, "Depth (m)", layer.Depth, value => layer.Depth = value);
            }

            AddInt(parent, "Levelling", layer.Levelling, value => layer.Levelling = value, "How much the height is averaged along the path. Higher is gentler.");
            parent.Add(MakeLabel(layer.Points.Count.ToString(CultureInfo.InvariantCulture) + " path point(s). Drag them in the Scene view while this layer is open.", "terrain-hint"));

            var row = MakeRow(parent);
            AddButton(row, "Path from selected object", () => TakePath(layer));
            AddButton(row, "Clear path", () => Edit(() => layer.Points.Clear(), true));
        }

        private void TakePath(TerrainShapeLayer layer)
        {
            var terrain = _getTerrain();
            var selected = Selection.activeGameObject;
            if (terrain == null || terrain.terrainData == null || selected == null)
            {
                _notice("Select an object in the scene first: one with a Spline, or one with at least two children.", HelpBoxMessageType.Warning);
                return;
            }

            var points = new List<Vector2>();
            if (!TerrainPathSource.TryRead(terrain, selected, Mathf.Max(2f, terrain.terrainData.size.x / 256f), points, out var description))
            {
                _notice(selected.name + " has no usable path. Use an object with a Spline (needs the Splines package) or with at least two children.", HelpBoxMessageType.Warning);
                return;
            }

            Edit(() =>
            {
                layer.Points.Clear();
                layer.Points.AddRange(points);
            }, true);
            _notice("The path comes from " + description + " (" + points.Count.ToString(CultureInfo.InvariantCulture) + " points).", HelpBoxMessageType.Info);
        }

        // ---- Scene view ----

        private void OnSceneGui(SceneView view)
        {
            if (_disposed || _stack == null)
            {
                return;
            }

            var terrain = _getTerrain();
            if (terrain == null || terrain.terrainData == null)
            {
                return;
            }

            var size = terrain.terrainData.size;
            foreach (var layer in _stack.Layers)
            {
                if (layer == null || !layer.Enabled)
                {
                    continue;
                }

                var open = _open.Contains(layer);
                if (layer.UsesPath)
                {
                    DrawPath(terrain, size, layer, open);
                }
                else if (layer.AreaApplies && open)
                {
                    DrawArea(terrain, size, layer);
                }
            }
        }

        private void DrawPath(Terrain terrain, Vector3 size, TerrainShapeLayer layer, bool open)
        {
            if (layer.Points.Count < 2)
            {
                return;
            }

            var color = layer.Kind == TerrainLayerKind.River ? new Color(0.25f, 0.65f, 1f) : new Color(1f, 0.65f, 0.2f);
            var line = new Vector3[layer.Points.Count];
            for (var i = 0; i < line.Length; i++)
            {
                line[i] = ToWorld(terrain, layer.Points[i]);
            }

            Handles.color = open ? color : new Color(color.r, color.g, color.b, 0.45f);
            Handles.DrawAAPolyLine(open ? 4f : 2f, line);
            if (!open)
            {
                return;
            }

            for (var i = 0; i < line.Length; i++)
            {
                EditorGUI.BeginChangeCheck();
                var moved = Handles.PositionHandle(line[i], Quaternion.identity);
                if (EditorGUI.EndChangeCheck())
                {
                    var index = i;
                    var local = ClampToTerrain(TerrainEditing.ToTerrainMeters(terrain, moved), size);
                    Edit(() => layer.Points[index] = local);
                }

                Handles.Label(line[i] + Vector3.up * 1.5f, (i + 1).ToString(CultureInfo.InvariantCulture));
            }
        }

        private void DrawArea(Terrain terrain, Vector3 size, TerrainShapeLayer layer)
        {
            var center = ToWorld(terrain, layer.Center);
            Handles.color = new Color(0.4f, 1f, 0.5f);
            Handles.DrawWireDisc(center, Vector3.up, Mathf.Max(0f, layer.Radius));
            Handles.color = new Color(0.4f, 1f, 0.5f, 0.4f);
            Handles.DrawWireDisc(center, Vector3.up, Mathf.Max(0f, layer.Radius) + Mathf.Max(0f, layer.Falloff));

            EditorGUI.BeginChangeCheck();
            var moved = Handles.PositionHandle(center, Quaternion.identity);
            if (EditorGUI.EndChangeCheck())
            {
                var local = ClampToTerrain(TerrainEditing.ToTerrainMeters(terrain, moved), size);
                Edit(() => layer.Center = local, true);
            }
        }

        private static Vector3 ToWorld(Terrain terrain, Vector2 meters)
        {
            var origin = terrain.GetPosition();
            var world = new Vector3(origin.x + meters.x, 0f, origin.z + meters.y);
            world.y = terrain.SampleHeight(world) + origin.y;
            return world;
        }

        private static Vector2 ClampToTerrain(Vector2 meters, Vector3 size)
        {
            return new Vector2(Mathf.Clamp(meters.x, 0f, size.x), Mathf.Clamp(meters.y, 0f, size.z));
        }

        // ---- Small builders ----

        private static Label MakeLabel(string text, string cssClass)
        {
            var label = new Label(text);
            label.AddToClassList(cssClass);
            return label;
        }

        private static VisualElement MakeRow(VisualElement parent)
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

        private void AddFloat(VisualElement parent, string label, float value, Action<float> set, string tooltip = null)
        {
            var field = new FloatField(label) { value = value, tooltip = tooltip };
            field.RegisterValueChangedCallback(evt => Edit(() => set(evt.newValue)));
            parent.Add(field);
        }

        private void AddInt(VisualElement parent, string label, int value, Action<int> set, string tooltip = null)
        {
            var field = new IntegerField(label) { value = value, tooltip = tooltip };
            field.RegisterValueChangedCallback(evt => Edit(() => set(evt.newValue)));
            parent.Add(field);
        }

        private void AddToggle(VisualElement parent, string label, bool value, Action<bool> set, string tooltip = null, bool structural = false)
        {
            var field = new Toggle(label) { value = value, tooltip = tooltip };
            field.RegisterValueChangedCallback(evt => Edit(() => set(evt.newValue), structural));
            parent.Add(field);
        }
    }
}
