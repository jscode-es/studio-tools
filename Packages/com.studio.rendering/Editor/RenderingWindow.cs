using System;
using System.Collections.Generic;
using System.Globalization;
using Studio.Editor.Core;
using Studio.Editor.UI;
using Studio.Runtime.LightingRendering;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.LightingRendering
{
    /// <summary>
    /// Lighting presets, the background bake manager and the render validator in one window. It works on the native
    /// RenderSettings and Lightmapping APIs.
    /// </summary>
    public sealed class RenderingWindow : EditorWindow
    {
        private const string StylePath = "Packages/com.studio.rendering/Editor/RenderingWindow.uss";
        private const int MaxRows = 120;
        private const double RefreshSeconds = 0.2d;

        private enum Tab
        {
            Presets,
            Bake,
            Validator
        }

        private Tab _tab;
        private VisualElement _tabBar;
        private VisualElement _content;

        private string _newPresetName = "Day";
        private string _presetMessage = string.Empty;

        private VisualElement _bakeList;
        private ProgressBar _bakeBar;
        private Label _bakeStatus;
        private Button _bakeStart;
        private Button _bakeCancel;
        private double _lastBakeRefresh;
        private bool _showQueue = true;

        private RenderReport _report;
        private BudgetedLoop<Action> _scanLoop;
        private string _scanStatus = string.Empty;
        private bool _problemsOnly = true;
        private bool _includeProjectMaterials;

        [MenuItem(StudioMenuPaths.LightingRendering + "Lighting and Rendering", false, StudioMenuPriority.LightingRendering)]
        public static void Open()
        {
            var window = GetWindow<RenderingWindow>();
            window.titleContent = new GUIContent("Lighting and Rendering");
            window.minSize = new Vector2(420f, 480f);
            window.Show();
        }

        private void OnEnable()
        {
            SceneBakeRunner.Changed += OnBakeChanged;
        }

        private void OnDisable()
        {
            SceneBakeRunner.Changed -= OnBakeChanged;
            if (_scanLoop != null)
            {
                _scanLoop.Cancel();
            }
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

            page.Add(MakeLabel("Lighting and Rendering", "studio-title"));
            page.Add(MakeLabel("Save and switch lighting looks, bake several scenes in the background and find render problems before a build.", "studio-subtitle"));

            _tabBar = new VisualElement();
            _tabBar.AddToClassList("srend-tabs");
            page.Add(_tabBar);
            _content = new VisualElement();
            page.Add(_content);

            ShowTab(_tab);
        }

        private void ShowTab(Tab tab)
        {
            _tab = tab;
            _tabBar.Clear();
            AddTab(Tab.Presets, "Lighting presets");
            AddTab(Tab.Bake, "Bake");
            AddTab(Tab.Validator, "Render validator");
            _content.Clear();
            _bakeList = null;
            switch (tab)
            {
                case Tab.Presets:
                    BuildPresets();
                    break;
                case Tab.Bake:
                    BuildBake();
                    break;
                default:
                    BuildValidator();
                    break;
            }
        }

        private void AddTab(Tab tab, string title)
        {
            var button = new Button(() => ShowTab(tab)) { text = title };
            button.EnableInClassList("srend-tab--active", tab == _tab);
            _tabBar.Add(button);
        }

        // ---- Presets ----

        private void BuildPresets()
        {
            _content.Add(MakeLabel("A preset is an asset with the skybox, ambient light, fog and main light of a look (day, night, interior). Apply one to the open scene, or add a Lighting Preset Controller to switch and blend between them while the game runs.", "srend-notice"));

            var save = new VisualElement();
            save.AddToClassList("srend-row");
            var nameField = new TextField("Name") { value = _newPresetName };
            nameField.AddToClassList("srend-grow");
            nameField.RegisterValueChangedCallback(evt => _newPresetName = evt.newValue);
            save.Add(nameField);
            save.Add(new Button(() =>
            {
                var preset = LightingPresetTools.CreateFromScene(_newPresetName, out var message);
                _presetMessage = message;
                if (preset != null)
                {
                    Selection.activeObject = preset;
                    EditorGUIUtility.PingObject(preset);
                }

                ShowTab(Tab.Presets);
            })
            { text = "Save current scene as preset" });
            _content.Add(save);

            var controllerRow = new VisualElement();
            controllerRow.AddToClassList("srend-row");
            var controller = LightingPresetTools.FindController();
            controllerRow.Add(MakeLabel(controller == null ? "This scene has no Lighting Preset Controller." : "Controller: " + controller.name, "srend-grow"));
            if (controller == null)
            {
                controllerRow.Add(new Button(() =>
                {
                    LightingPresetTools.AddController();
                    _presetMessage = "Added the controller. Drag your presets into its list.";
                    ShowTab(Tab.Presets);
                })
                { text = "Add controller to the scene" });
            }
            else
            {
                controllerRow.Add(new Button(() => Selection.activeObject = controller.gameObject) { text = "Select" });
            }

            _content.Add(controllerRow);

            var revert = new Button(() =>
            {
                _presetMessage = LightingPresetTools.Revert();
                ShowTab(Tab.Presets);
            })
            { text = "Revert last apply" };
            revert.SetEnabled(LightingPresetTools.CanRevert);
            _content.Add(revert);

            _content.Add(MakeLabel(_presetMessage, "srend-message"));
            _content.Add(MakeLabel("Presets in the project", "srend-section-title"));

            var presets = LightingPresetTools.FindPresets();
            if (presets.Count == 0)
            {
                _content.Add(MakeLabel("No presets yet. Set the scene up the way you want and save it above.", "srend-notice"));
                return;
            }

            for (var i = 0; i < presets.Count; i++)
            {
                _content.Add(BuildPresetRow(presets[i]));
            }
        }

        private VisualElement BuildPresetRow(LightingPreset preset)
        {
            var item = new VisualElement();
            item.AddToClassList("srend-item");
            item.Add(MakeLabel(preset.name, "srend-item__main"));
            if (!string.IsNullOrEmpty(preset.Description))
            {
                item.Add(MakeLabel(preset.Description, "srend-item__side"));
            }

            item.Add(new Button(() =>
            {
                _presetMessage = LightingPresetTools.ApplyToScene(preset);
                ShowTab(Tab.Presets);
            })
            { text = "Apply" });
            item.Add(new Button(() =>
            {
                Selection.activeObject = preset;
                EditorGUIUtility.PingObject(preset);
            })
            { text = "Select" });
            return item;
        }

        // ---- Bake ----

        private void BuildBake()
        {
            _content.Add(MakeLabel("Bakes lightmaps, light probes and reflection probes scene by scene, saving each one. The editor stays usable while it works. Each scene needs a Lighting Settings asset with Auto Generate turned off.", "srend-notice"));

            var settings = RenderingSettings.instance;
            var bar = new VisualElement();
            bar.AddToClassList("srend-row");
            bar.Add(new Button(() =>
            {
                AddOpenScenes();
                _showQueue = true;
                ShowTab(Tab.Bake);
            })
            { text = "Add open scenes" });
            bar.Add(new Button(() =>
            {
                AddBuildScenes();
                _showQueue = true;
                ShowTab(Tab.Bake);
            })
            { text = "Add scenes in Build Settings" });
            bar.Add(new Button(() =>
            {
                settings.ClearBakeScenes();
                _showQueue = true;
                ShowTab(Tab.Bake);
            })
            { text = "Clear" });
            _content.Add(bar);

            _bakeList = new VisualElement();
            _content.Add(_bakeList);

            var run = new VisualElement();
            run.AddToClassList("srend-row");
            _bakeStart = new Button(StartBake) { text = "Start bake" };
            _bakeCancel = new Button(SceneBakeRunner.Cancel) { text = "Cancel" };
            run.Add(_bakeStart);
            run.Add(_bakeCancel);
            _content.Add(run);

            _bakeBar = new ProgressBar { lowValue = 0f, highValue = 100f };
            _content.Add(_bakeBar);
            _bakeStatus = MakeLabel(string.Empty, "srend-message");
            _content.Add(_bakeStatus);

            RefreshBake();
        }

        private void StartBake()
        {
            var paths = RenderingSettings.instance.BakeScenePaths();
            _showQueue = false;
            if (!SceneBakeRunner.TryStart(paths, out var message))
            {
                _bakeStatus.text = message;
            }
        }

        private static void AddOpenScenes()
        {
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var path = SceneManager.GetSceneAt(i).path;
                if (!string.IsNullOrEmpty(path))
                {
                    RenderingSettings.instance.AddBakeScene(AssetDatabase.LoadAssetAtPath<SceneAsset>(path));
                }
            }
        }

        private static void AddBuildScenes()
        {
            var scenes = EditorBuildSettings.scenes;
            for (var i = 0; i < scenes.Length; i++)
            {
                if (scenes[i].enabled)
                {
                    RenderingSettings.instance.AddBakeScene(AssetDatabase.LoadAssetAtPath<SceneAsset>(scenes[i].path));
                }
            }
        }

        private void OnBakeChanged()
        {
            if (_tab != Tab.Bake || _bakeList == null)
            {
                return;
            }

            var now = EditorApplication.timeSinceStartup;
            if (SceneBakeRunner.IsRunning && now - _lastBakeRefresh < RefreshSeconds)
            {
                return;
            }

            _lastBakeRefresh = now;
            RefreshBake();
        }

        private void RefreshBake()
        {
            if (_bakeList == null)
            {
                return;
            }

            _bakeList.Clear();
            var running = SceneBakeRunner.IsRunning;
            var plan = SceneBakeRunner.Plan;
            if (running || (plan != null && plan.Items.Count > 0 && !_showQueue))
            {
                BuildPlanRows(plan);
            }
            else
            {
                BuildQueueRows();
            }

            _bakeStart.SetEnabled(!running);
            _bakeCancel.SetEnabled(running);

            if (plan != null && (running || plan.Items.Count > 0))
            {
                var progress = plan.Progress(SceneBakeRunner.CurrentSceneProgress);
                _bakeBar.value = progress * 100f;
                _bakeBar.title = (progress * 100f).ToString("0", CultureInfo.InvariantCulture) + "%";
                if (running)
                {
                    var current = plan.Current;
                    _bakeStatus.text = current == null ? "Finishing..." : "Baking " + current.Name + "...";
                }
                else if (plan.IsFinished)
                {
                    _bakeStatus.text = plan.Summary();
                }
            }
            else
            {
                _bakeBar.value = 0f;
                _bakeBar.title = string.Empty;
            }
        }

        private void BuildQueueRows()
        {
            var settings = RenderingSettings.instance;
            var scenes = settings.BakeScenes;
            if (scenes.Count == 0)
            {
                _bakeList.Add(MakeLabel("The queue is empty. Add the open scenes or the scenes of the Build Settings.", "srend-notice"));
                return;
            }

            for (var i = 0; i < scenes.Count; i++)
            {
                var index = i;
                var item = new VisualElement();
                item.AddToClassList("srend-item");
                item.Add(MakeLabel(scenes[i] == null ? "(missing scene)" : scenes[i].name, "srend-item__main"));
                item.Add(new Button(() =>
                {
                    settings.RemoveBakeScene(index);
                    ShowTab(Tab.Bake);
                })
                { text = "Remove" });
                _bakeList.Add(item);
            }
        }

        private void BuildPlanRows(BakePlan plan)
        {
            for (var i = 0; i < plan.Items.Count; i++)
            {
                var entry = plan.Items[i];
                var item = new VisualElement();
                item.AddToClassList("srend-item");
                var main = MakeLabel(entry.Name, "srend-item__main");
                main.AddToClassList(entry.State == BakeItemState.Failed ? "srend-error" : entry.State == BakeItemState.Done ? "srend-done" : "srend-info");
                item.Add(main);
                var text = entry.State.ToString();
                if (!string.IsNullOrEmpty(entry.Message))
                {
                    text += ": " + entry.Message;
                }

                item.Add(MakeLabel(text, "srend-item__side"));
                _bakeList.Add(item);
            }

            if (!SceneBakeRunner.IsRunning)
            {
                _bakeList.Add(new Button(() =>
                {
                    _showQueue = true;
                    ShowTab(Tab.Bake);
                })
                { text = "Back to the queue" });
            }
        }

        // ---- Validator ----

        private void BuildValidator()
        {
            _content.Add(MakeLabel("Checks the open scenes for materials with a broken shader (pink), Built-in shaders under URP, empty material slots, too many realtime lights, static meshes without lightmap UVs and scenes that need a bake.", "srend-notice"));

            var bar = new VisualElement();
            bar.AddToClassList("srend-row");
            var status = MakeLabel(_scanStatus, "srend-notice");
            var list = new VisualElement();
            var scan = new Button(() => StartScan(status, list)) { text = "Check open scenes" };
            bar.Add(scan);
            var project = new Toggle("Also check every project material") { value = _includeProjectMaterials };
            project.RegisterValueChangedCallback(evt => _includeProjectMaterials = evt.newValue);
            bar.Add(project);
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

        private void StartScan(Label status, VisualElement list)
        {
            if (_scanLoop != null && _scanLoop.IsRunning)
            {
                return;
            }

            status.text = "Checking...";
            _scanLoop = RenderScan.Start(
                _includeProjectMaterials,
                RenderingSettings.instance.ToRules(),
                progress => status.text = "Checking... " + (progress * 100f).ToString("0", CultureInfo.InvariantCulture) + "%",
                report =>
                {
                    _report = report;
                    _scanStatus = report.Summary();
                    status.text = _scanStatus;
                    FillReport(list);
                });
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
                if (_problemsOnly && finding.Severity == RenderSeverity.Info)
                {
                    continue;
                }

                if (shown >= MaxRows)
                {
                    list.Add(MakeLabel("Showing the first " + MaxRows + " rows. Fix some problems and check again.", "srend-notice"));
                    return;
                }

                shown++;
                list.Add(BuildFinding(finding));
            }

            if (shown == 0)
            {
                list.Add(MakeLabel("No problems found.", "srend-notice"));
            }
        }

        private static VisualElement BuildFinding(RenderFinding finding)
        {
            var item = new VisualElement();
            item.AddToClassList("srend-item");
            var main = MakeLabel(finding.Message, "srend-item__main");
            main.AddToClassList(finding.Severity == RenderSeverity.Error ? "srend-error" : finding.Severity == RenderSeverity.Warning ? "srend-warning" : "srend-info");
            item.Add(main);
            item.Add(MakeLabel(finding.Location, "srend-item__side"));
            if (!string.IsNullOrEmpty(finding.AssetPath))
            {
                var path = finding.AssetPath;
                item.tooltip = path;
                item.RegisterCallback<ClickEvent>(evt =>
                {
                    var asset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path);
                    if (asset != null)
                    {
                        Selection.activeObject = asset;
                        EditorGUIUtility.PingObject(asset);
                    }
                });
            }

            return item;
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
