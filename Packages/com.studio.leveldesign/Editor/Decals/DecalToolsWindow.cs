using System.Collections.Generic;
using Studio.Editor.Core;
using Studio.Editor.UI;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.LevelDesign
{
    /// <summary>
    /// Decals for URP: checks that the Decal Renderer Feature is on, turns decal materials into prefabs the Prefab
    /// Painter can paint (lying flat on any surface), and places a single decal in the Scene view.
    /// </summary>
    public sealed class DecalToolsWindow : EditorWindow
    {
        private const string StylePath = "Packages/com.studio.leveldesign/Editor/Decals/DecalTools.uss";

        private readonly DecalOptions _options = new DecalOptions();
        private Material _material;
        private PrefabPalette _palette;

        private VisualElement _status;
        private VisualElement _notice;

        [MenuItem(StudioMenuPaths.LevelDesign + "Decals", false, StudioMenuPriority.LevelDesign + 2)]
        public static void Open()
        {
            var window = GetWindow<DecalToolsWindow>();
            window.titleContent = new GUIContent("Decals");
            window.minSize = new Vector2(360f, 420f);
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

            page.Add(MakeText("Decals", "studio-title"));
            page.Add(MakeText("Dirt, cracks, blood or signs projected onto any surface. Needs the Universal Render Pipeline.", "studio-subtitle"));

            _status = new VisualElement();
            page.Add(_status);
            var statusRow = MakeRow(page);
            AddButton(statusRow, "Enable decals", EnableDecals);
            AddButton(statusRow, "Refresh", RefreshStatus);

            _notice = new VisualElement();
            page.Add(_notice);

            BuildSettings(page);
            BuildPrefabs(page);
            BuildPlace(page);
            RefreshStatus();
        }

        private void OnSelectionChange()
        {
            if (_status != null)
            {
                RefreshStatus();
            }
        }

        private void OnFocus()
        {
            if (_status != null)
            {
                RefreshStatus();
            }
        }

        // ---- Sections ----

        private void BuildSettings(VisualElement page)
        {
            var section = Section(page, "Size and fade", "How big a decal is and when it disappears. The depth is how far the projection reaches: deeper covers bumps and steps.", true);
            AddFloat(section, "Width (m)", _options.Width, value => _options.Width = value);
            AddFloat(section, "Height (m)", _options.Height, value => _options.Height = value);
            AddFloat(section, "Depth (m)", _options.Depth, value => _options.Depth = value);
            AddFloat(section, "Draw distance (m)", _options.DrawDistance, value => _options.DrawDistance = value);
            AddFloat(section, "Fade start (0-1)", _options.FadeScale, value => _options.FadeScale = value);
            AddFloat(section, "Angle fade start", _options.StartAngleFade, value => _options.StartAngleFade = value);
            AddFloat(section, "Angle fade end", _options.EndAngleFade, value => _options.EndAngleFade = value);
        }

        private void BuildPrefabs(VisualElement page)
        {
            var section = Section(page, "Decal prefabs for the Prefab Painter", "Select decal materials in the Project window and make a prefab of each. Add them to a palette and paint them with the brush: they lie flat on whatever is under it.", false);
            var folder = new TextField("Folder") { value = _options.Folder };
            folder.RegisterValueChangedCallback(evt => _options.Folder = evt.newValue);
            section.Add(folder);

            var palette = new ObjectField("Palette") { objectType = typeof(PrefabPalette), allowSceneObjects = false, value = _palette, tooltip = "Optional. The prefabs are added to this palette and its Align to Normal is set to 1." };
            palette.RegisterValueChangedCallback(evt => _palette = evt.newValue as PrefabPalette);
            section.Add(palette);

            AddButton(MakeRow(section), "Create prefabs from selected materials", CreatePrefabs, true);
        }

        private void BuildPlace(VisualElement page)
        {
            var section = Section(page, "Place one decal", "Puts a decal on the surface in the middle of the Scene view, lying flat, with a random turn.", false);
            var material = new ObjectField("Material") { objectType = typeof(Material), allowSceneObjects = false, value = _material };
            material.RegisterValueChangedCallback(evt =>
            {
                _material = evt.newValue as Material;
                RefreshStatus();
            });
            section.Add(material);
            AddButton(MakeRow(section), "Place in the Scene view", PlaceDecal, true);
        }

        // ---- Actions ----

        private List<Material> SelectedMaterials()
        {
            var result = new List<Material>();
            foreach (var selected in Selection.GetFiltered<Material>(SelectionMode.Assets))
            {
                result.Add(selected);
            }

            if (_material != null && !result.Contains(_material))
            {
                result.Add(_material);
            }

            return result;
        }

        private void RefreshStatus()
        {
            _status.Clear();
            var report = new StudioInspectorReport();
            DecalChecks.Evaluate(report, DecalSetup.GatherFacts(SelectedMaterials()));
            foreach (var message in report.Sorted())
            {
                _status.Add(new HelpBox(message.Text, StudioInspector.ToHelpBoxType(message.Severity)));
            }
        }

        private void EnableDecals()
        {
            Run(() =>
            {
                var added = DecalSetup.EnableDecals();
                SetNotice(added > 0 ? "Added the Decal Renderer Feature to " + added + " renderer(s). Undo with Ctrl+Z." : "Nothing to enable: every renderer already has it, or the project does not use URP.", HelpBoxMessageType.Info);
                RefreshStatus();
            });
        }

        private void CreatePrefabs()
        {
            Run(() =>
            {
                var materials = new List<Material>();
                foreach (var selected in Selection.GetFiltered<Material>(SelectionMode.Assets))
                {
                    materials.Add(selected);
                }

                if (materials.Count == 0)
                {
                    SetNotice("Select one or more decal materials in the Project window first.", HelpBoxMessageType.Warning);
                    return;
                }

                var prefabs = DecalSetup.CreatePrefabs(materials, _options);
                var message = "Created " + prefabs.Count + " decal prefab(s) in " + _options.Clamped().Folder + ".";
                if (_palette != null)
                {
                    message += " " + DecalSetup.AddToPalette(_palette, prefabs) + " added to the palette.";
                }

                SetNotice(message, HelpBoxMessageType.Info);
            });
        }

        private void PlaceDecal()
        {
            Run(() =>
            {
                if (_material == null)
                {
                    SetNotice("Pick a decal material first.", HelpBoxMessageType.Warning);
                    return;
                }

                if (DecalSetup.PlaceInSceneView(_material, _options) == null)
                {
                    SetNotice("Open a Scene view first.", HelpBoxMessageType.Warning);
                    return;
                }

                SetNotice("Placed a decal. Move or rotate it, or change its size in the Inspector.", HelpBoxMessageType.Info);
            });
        }

        private void Run(System.Action action)
        {
            try
            {
                action();
            }
            catch (System.Exception exception)
            {
                SetNotice("The operation failed: " + exception.Message, HelpBoxMessageType.Error);
                Debug.LogException(exception);
            }
        }

        private void SetNotice(string message, HelpBoxMessageType type)
        {
            _notice.Clear();
            _notice.Add(new HelpBox(message, type));
        }

        // ---- Small builders ----

        private static Label MakeText(string text, string cssClass)
        {
            var label = new Label(text);
            label.AddToClassList(cssClass);
            return label;
        }

        private static Foldout Section(VisualElement parent, string title, string hint, bool open)
        {
            var foldout = new Foldout { text = title, value = open };
            foldout.AddToClassList("decal-section");
            foldout.Add(MakeText(hint, "decal-hint"));
            parent.Add(foldout);
            return foldout;
        }

        private static VisualElement MakeRow(VisualElement parent)
        {
            var row = new VisualElement();
            row.AddToClassList("decal-row");
            parent.Add(row);
            return row;
        }

        private static void AddButton(VisualElement parent, string text, System.Action action, bool primary = false)
        {
            var button = new Button(action) { text = text };
            if (primary)
            {
                button.AddToClassList("decal-primary");
            }

            parent.Add(button);
        }

        private static void AddFloat(VisualElement parent, string label, float value, System.Action<float> set)
        {
            var field = new FloatField(label) { value = value };
            field.RegisterValueChangedCallback(evt => set(evt.newValue));
            parent.Add(field);
        }
    }
}
