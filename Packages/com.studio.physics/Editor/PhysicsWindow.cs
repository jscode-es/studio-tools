using System;
using System.Collections.Generic;
using System.Globalization;
using Studio.Editor.Core;
using Studio.Editor.UI;
using Studio.Runtime.PhysicsTools;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.PhysicsTools
{
    /// <summary>
    /// Layer and collision matrix presets, the physics validator, physics material presets and the collider debugger in one
    /// window. It works on native Unity physics.
    /// </summary>
    public sealed class PhysicsWindow : EditorWindow
    {
        private const string StylePath = "Packages/com.studio.physics/Editor/PhysicsWindow.uss";
        private const int MaxRows = 120;
        private const int MaxPairLines = 40;

        private enum Tab
        {
            Layers,
            Validator,
            Materials,
            Debugger
        }

        private Tab _tab;
        private VisualElement _tabBar;
        private VisualElement _content;

        private string _layerMessage = string.Empty;
        private string _materialMessage = string.Empty;

        private PhysicsReport _report;
        private BudgetedLoop<Action> _scanLoop;
        private string _scanStatus = string.Empty;
        private bool _problemsOnly = true;

        [MenuItem(StudioMenuPaths.Physics + "Physics", false, StudioMenuPriority.Physics)]
        public static void Open()
        {
            var window = GetWindow<PhysicsWindow>();
            window.titleContent = new GUIContent("Physics");
            window.minSize = new Vector2(420f, 480f);
            window.Show();
        }

        private void OnDisable()
        {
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

            page.Add(MakeLabel("Physics", "studio-title"));
            page.Add(MakeLabel("Share the layers and collision matrix between projects, find physics set-ups that cannot work, give surfaces a feel and see the colliders.", "studio-subtitle"));

            _tabBar = new VisualElement();
            _tabBar.AddToClassList("sphys-tabs");
            page.Add(_tabBar);
            _content = new VisualElement();
            page.Add(_content);

            ShowTab(_tab);
        }

        private void ShowTab(Tab tab)
        {
            _tab = tab;
            _tabBar.Clear();
            AddTab(Tab.Layers, "Layers and collisions");
            AddTab(Tab.Validator, "Validator");
            AddTab(Tab.Materials, "Materials");
            AddTab(Tab.Debugger, "Debugger");
            _content.Clear();
            switch (tab)
            {
                case Tab.Layers:
                    BuildLayers();
                    break;
                case Tab.Validator:
                    BuildValidator();
                    break;
                case Tab.Materials:
                    BuildMaterials();
                    break;
                default:
                    BuildDebugger();
                    break;
            }
        }

        private void AddTab(Tab tab, string title)
        {
            var button = new Button(() => ShowTab(tab)) { text = title };
            button.EnableInClassList("sphys-tab--active", tab == _tab);
            _tabBar.Add(button);
        }

        // ---- Layers ----

        private void BuildLayers()
        {
            _content.Add(MakeLabel("A layer preset keeps the names of the layers (8 to 31) and the whole collision matrix. Applying it changes the project settings, so you see exactly what will change first. Unity has no Undo for project settings: Revert puts back what the project had before the last apply.", "sphys-notice"));

            var settings = PhysicsSettings.instance;
            var field = new ObjectField("Layer preset") { objectType = typeof(PhysicsLayerPreset), allowSceneObjects = false, value = settings.LayerPreset };
            field.RegisterValueChangedCallback(evt =>
            {
                settings.SetLayerPreset(evt.newValue as PhysicsLayerPreset);
                _layerMessage = string.Empty;
                ShowTab(Tab.Layers);
            });
            _content.Add(field);

            var bar = new VisualElement();
            bar.AddToClassList("sphys-row");
            bar.Add(new Button(() =>
            {
                var preset = PhysicsAssets.CreateLayerPreset("StarterLayers", StarterLayers.Create(), "A general-purpose starting point: Player, Enemy, NPC, Environment, Prop, Projectile, Pickup and Trigger.");
                settings.SetLayerPreset(preset);
                Selection.activeObject = preset;
                _layerMessage = "Created a starter preset. Edit it to taste, then apply it.";
                ShowTab(Tab.Layers);
            })
            { text = "Create starter preset" });
            bar.Add(new Button(() =>
            {
                var preset = PhysicsAssets.CreateLayerPreset("ProjectLayers", PhysicsProjectSettings.Capture(), "Layers and collision matrix captured from a project.");
                settings.SetLayerPreset(preset);
                Selection.activeObject = preset;
                _layerMessage = "Saved the project's layers and collision matrix as a preset.";
                ShowTab(Tab.Layers);
            })
            { text = "Save this project as a preset" });
            bar.Add(new Button(() => SettingsService.OpenProjectSettings("Project/Physics")) { text = "Open Physics settings" });
            _content.Add(bar);

            var preview = settings.LayerPreset != null ? PhysicsProjectSettings.Plan(settings.LayerPreset.ToData()) : null;
            _content.Add(MakeLabel("Preview", "sphys-section-title"));
            if (preview == null)
            {
                _content.Add(MakeLabel("Choose a layer preset to see what applying it would change.", "sphys-notice"));
            }
            else
            {
                AddPlanPreview(preview);
            }

            var apply = new Button(() => ApplyPreset(preview)) { text = "Apply to the project..." };
            apply.SetEnabled(preview != null && preview.CanApply);
            var revert = new Button(() =>
            {
                var problems = PhysicsProjectSettings.Revert();
                _layerMessage = problems.Count == 0 ? "Reverted to the layers and collision matrix the project had before." : string.Join(" ", problems);
                ShowTab(Tab.Layers);
            })
            { text = "Revert last apply" };
            revert.SetEnabled(PhysicsProjectSettings.CanRevert);
            var actions = new VisualElement();
            actions.AddToClassList("sphys-row");
            actions.Add(apply);
            actions.Add(revert);
            _content.Add(actions);

            _content.Add(MakeLabel(_layerMessage, "sphys-message"));
        }

        private void AddPlanPreview(LayerPlan plan)
        {
            if (!plan.HasChanges && plan.Errors.Count == 0)
            {
                _content.Add(MakeLabel("The project already matches the preset. Nothing to change.", "sphys-notice"));
                return;
            }

            if (plan.HasChanges)
            {
                var text = plan.Describe(index => LayerLabel(index), MaxPairLines);
                _content.Add(MakeLabel(text, "sphys-plan"));
            }

            for (var i = 0; i < plan.Errors.Count; i++)
            {
                _content.Add(MakeLabel(plan.Errors[i], "sphys-message sphys-error"));
            }

            for (var i = 0; i < plan.Warnings.Count; i++)
            {
                _content.Add(MakeLabel(plan.Warnings[i], "sphys-message sphys-warning"));
            }
        }

        private void ApplyPreset(LayerPlan plan)
        {
            if (plan == null || !plan.CanApply)
            {
                return;
            }

            var message = plan.Layers.Count + " layer name(s) and " + plan.Matrix.Count + " collision pair(s) will change in the project settings. "
                          + "Existing objects, prefabs and scripts that use these layers are affected. Continue?";
            if (!EditorUtility.DisplayDialog("Apply the layer preset", message, "Apply", "Cancel"))
            {
                return;
            }

            var problems = PhysicsProjectSettings.Apply(plan);
            _layerMessage = problems.Count == 0
                ? "Applied. Use File > Save Project to keep it, and Revert if you change your mind."
                : "Applied, but: " + string.Join(" ", problems);
            ShowTab(Tab.Layers);
        }

        private static string LayerLabel(int index)
        {
            var name = LayerMask.LayerToName(index);
            return string.IsNullOrEmpty(name) ? "Layer " + index : name;
        }

        // ---- Validator ----

        private void BuildValidator()
        {
            _content.Add(MakeLabel("Checks the open scenes for concave Mesh Colliders that Unity cannot simulate, Rigidbodies without colliders, negative or non-uniform scales, colliders moved by animations, Batching Static Rigidbodies, triggers that can never fire and extreme masses.", "sphys-notice"));

            var bar = new VisualElement();
            bar.AddToClassList("sphys-row");
            var status = MakeLabel(_scanStatus, "sphys-notice");
            var list = new VisualElement();
            bar.Add(new Button(() => StartScan(status, list)) { text = "Check open scenes" });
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
            _scanLoop = PhysicsScan.Start(
                PhysicsSettings.instance.ToRules(),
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
                if (_problemsOnly && finding.Severity == PhysicsSeverity.Info)
                {
                    continue;
                }

                if (shown >= MaxRows)
                {
                    list.Add(MakeLabel("Showing the first " + MaxRows + " rows. Fix some problems and check again.", "sphys-notice"));
                    return;
                }

                shown++;
                list.Add(BuildFinding(finding));
            }

            if (shown == 0)
            {
                list.Add(MakeLabel("No problems found.", "sphys-notice"));
            }
        }

        private static VisualElement BuildFinding(PhysicsFinding finding)
        {
            var item = new VisualElement();
            item.AddToClassList("sphys-item");
            var main = MakeLabel(finding.Message, "sphys-item__main");
            main.AddToClassList(finding.Severity == PhysicsSeverity.Error ? "sphys-error" : finding.Severity == PhysicsSeverity.Warning ? "sphys-warning" : "sphys-info");
            item.Add(main);
            item.Add(MakeLabel(finding.Location, "sphys-item__side"));
            var path = finding.Location;
            item.RegisterCallback<ClickEvent>(evt =>
            {
                var target = GameObject.Find(path);
                if (target != null)
                {
                    Selection.activeGameObject = target;
                    EditorGUIUtility.PingObject(target);
                }
            });
            return item;
        }

        // ---- Materials ----

        private void BuildMaterials()
        {
            _content.Add(MakeLabel("Physics materials set friction and bounciness. Create the ones you need as assets, or select objects in the scene and assign one to all their colliders (this can be undone). The numbers are starting points to tune.", "sphys-notice"));
            _content.Add(MakeLabel(_materialMessage, "sphys-message"));

            var presets = PhysicsMaterialPresets.All;
            for (var i = 0; i < presets.Count; i++)
            {
                _content.Add(BuildMaterialRow(presets[i]));
            }
        }

        private VisualElement BuildMaterialRow(PhysicsMaterialPreset preset)
        {
            var item = new VisualElement();
            item.AddToClassList("sphys-item");
            item.Add(MakeLabel(preset.Name, "sphys-item__main"));
            item.Add(MakeLabel(preset.Description, "sphys-item__side"));
            item.Add(new Button(() =>
            {
                var material = PhysicsAssets.GetOrCreateMaterial(preset, out var created);
                Selection.activeObject = material;
                EditorGUIUtility.PingObject(material);
                _materialMessage = created ? "Created '" + preset.Name + "'." : "'" + preset.Name + "' already exists.";
                ShowTab(Tab.Materials);
            })
            { text = "Create asset" });
            item.Add(new Button(() =>
            {
                var material = PhysicsAssets.GetOrCreateMaterial(preset, out _);
                var count = PhysicsAssets.AssignToSelection(material);
                _materialMessage = count == 0
                    ? "Select objects with colliders in the scene first."
                    : "Gave '" + preset.Name + "' to " + count + " collider(s). Ctrl+Z undoes it.";
                ShowTab(Tab.Materials);
            })
            { text = "Assign to selection" });
            return item;
        }

        // ---- Debugger ----

        private void BuildDebugger()
        {
            _content.Add(MakeLabel("The Physics Debugger draws the colliders of the scene in the Scene view (and in the Game view with Gizmos on), also while you edit. In Play mode it also shows contact points and the triggers that something is inside. It is an editor tool: it does nothing in a build.", "sphys-notice"));

            var debugger = UnityEngine.Object.FindAnyObjectByType<PhysicsDebugger>();
            var bar = new VisualElement();
            bar.AddToClassList("sphys-row");
            if (debugger == null)
            {
                bar.Add(new Button(() =>
                {
                    var host = new GameObject("Physics Debugger");
                    Undo.RegisterCreatedObjectUndo(host, "Add Physics Debugger");
                    Undo.AddComponent<PhysicsDebugger>(host);
                    Selection.activeGameObject = host;
                    ShowTab(Tab.Debugger);
                })
                { text = "Add Physics Debugger to the scene" });
            }
            else
            {
                bar.Add(new Button(() => Selection.activeGameObject = debugger.gameObject) { text = "Select the debugger (layer filter and options)" });
            }

            _content.Add(bar);

            _content.Add(MakeLabel("Colors", "sphys-section-title"));
            AddLegend(new Color(0.3f, 0.85f, 0.4f), "Static collider");
            AddLegend(new Color(0.3f, 0.7f, 1f), "Dynamic Rigidbody (awake)");
            AddLegend(new Color(0.55f, 0.6f, 0.7f), "Dynamic Rigidbody (asleep)");
            AddLegend(new Color(1f, 0.85f, 0.25f), "Kinematic Rigidbody or Character Controller");
            AddLegend(new Color(0.75f, 0.4f, 0.95f), "Trigger");
            AddLegend(new Color(1f, 0.25f, 0.9f), "Trigger with something inside");
            AddLegend(new Color(1f, 0.35f, 0.25f), "Contact point and normal (Play mode)");

            _content.Add(MakeLabel("Raycasts", "sphys-section-title"));
            _content.Add(MakeLabel("Unity gives no way to see the queries other code makes. Call PhysicsDebug.Raycast, SphereCast or Linecast (same arguments as the Physics ones) from the code you want to inspect, and they are drawn: green when they miss, red when they hit. In a build they are plain Physics calls.", "sphys-notice"));
        }

        private void AddLegend(Color color, string text)
        {
            var row = new VisualElement();
            row.AddToClassList("sphys-legend");
            var swatch = new VisualElement();
            swatch.AddToClassList("sphys-swatch");
            swatch.style.backgroundColor = color;
            row.Add(swatch);
            row.Add(new Label(text));
            _content.Add(row);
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
