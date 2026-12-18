using Studio.Editor.Core;
using Studio.Editor.UI;
using Studio.Runtime.GameFeel;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.GameFeelTools
{
    /// <summary>
    /// Camera shake and hit-stop in one window: put a shaker on the camera, create example presets, and try them while
    /// the game runs, with sliders for the strength.
    /// </summary>
    public sealed class GameFeelWindow : EditorWindow
    {
        private const string StylePath = "Packages/com.studio.gamefeel/Editor/GameFeelWindow.uss";

        private float _trauma = 0.5f;
        private float _stopSeconds = 0.08f;
        private float _stopScale;
        private Label _notice;
        private Label _cameraLabel;
        private VisualElement _presets;
        private VisualElement _testButtons;

        [MenuItem(StudioMenuPaths.Gameplay + "Game Feel", false, StudioMenuPriority.Gameplay + 4)]
        public static void Open()
        {
            var window = GetWindow<GameFeelWindow>();
            window.titleContent = new GUIContent("Game Feel");
            window.minSize = new Vector2(380f, 420f);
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

            page.Add(MakeLabel("Game Feel", "studio-title"));
            page.Add(MakeLabel("The camera shakes and the game stops for a moment when something hits. Small things, big difference.", "studio-subtitle"));

            _notice = MakeLabel(string.Empty, "sgf-note");
            page.Add(_notice);

            page.Add(BuildCameraSection());
            page.Add(BuildPresetSection());
            page.Add(BuildTestSection());

            RefreshAll();
        }

        private void OnEnable()
        {
            Selection.selectionChanged += RefreshAll;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        private void OnDisable()
        {
            Selection.selectionChanged -= RefreshAll;
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        }

        private void OnPlayModeChanged(PlayModeStateChange change)
        {
            RefreshAll();
        }

        private VisualElement BuildCameraSection()
        {
            var section = Section("1. The camera");
            _cameraLabel = MakeLabel(string.Empty, "sgf-note");
            section.Add(_cameraLabel);
            section.Add(new Button(() =>
            {
                _notice.text = GameFeelSetup.AddShaker(GameFeelSetup.FindTargetCamera());
                RefreshAll();
            })
            {
                text = "Add a Camera Shaker to the selected (or main) camera"
            });
            return section;
        }

        private VisualElement BuildPresetSection()
        {
            var section = Section("2. Presets");
            section.Add(MakeLabel("A preset is a shake and a hit-stop saved as an asset, so every hit of one kind feels the same. Use it with a Game Feel Trigger or GameFeel.Play(preset).", "sgf-note"));
            section.Add(new Button(() =>
            {
                var created = GameFeelSetup.CreateExamples();
                _notice.text = created.Count == 0
                    ? "The example presets already exist in " + GameFeelSetup.PresetFolder + "."
                    : "Created " + created.Count + " preset(s) in " + GameFeelSetup.PresetFolder + ".";
                RefreshAll();
            })
            {
                text = "Create example presets"
            });

            _presets = new VisualElement();
            section.Add(_presets);
            return section;
        }

        private VisualElement BuildTestSection()
        {
            var section = Section("3. Try it (Play Mode)");
            _testButtons = new VisualElement();
            section.Add(_testButtons);

            var trauma = new Slider("Trauma", 0f, 1f) { value = _trauma, showInputField = true };
            trauma.RegisterValueChangedCallback(evt => _trauma = evt.newValue);
            _testButtons.Add(trauma);
            _testButtons.Add(new Button(() => GameFeel.Shake(_trauma)) { text = "Shake" });

            var seconds = new Slider("Hit-stop seconds", 0f, 0.5f) { value = _stopSeconds, showInputField = true };
            seconds.RegisterValueChangedCallback(evt => _stopSeconds = evt.newValue);
            _testButtons.Add(seconds);
            var scale = new Slider("Speed during it", 0f, 1f) { value = _stopScale, showInputField = true };
            scale.RegisterValueChangedCallback(evt => _stopScale = evt.newValue);
            _testButtons.Add(scale);
            _testButtons.Add(new Button(() => GameFeel.HitStop(_stopSeconds, _stopScale)) { text = "Hit-stop" });
            return section;
        }

        private void RefreshAll()
        {
            if (_cameraLabel == null)
            {
                return;
            }

            var camera = GameFeelSetup.FindTargetCamera();
            var count = Object.FindObjectsByType<CameraShaker>(FindObjectsInactive.Include).Length;
            _cameraLabel.text = (camera != null ? "Camera: " + camera.name + ". " : "No camera selected and no MainCamera in the scene. ")
                                + count + " Camera Shaker(s) in the open scenes.";

            _testButtons.SetEnabled(Application.isPlaying);
            RefreshPresets();
        }

        private void RefreshPresets()
        {
            _presets.Clear();
            var presets = GameFeelSetup.FindPresets();
            if (presets.Count == 0)
            {
                _presets.Add(new StudioEmptyState("No presets yet", "Create the examples, or use Assets > Create > Studio > Game Feel > Preset."));
                return;
            }

            for (var i = 0; i < presets.Count; i++)
            {
                var preset = presets[i];
                var row = new VisualElement();
                row.AddToClassList("sgf-row");

                var select = new Button(() => Selection.activeObject = preset) { text = preset.name };
                select.AddToClassList("sgf-grow");
                row.Add(select);

                var play = new Button(() => GameFeel.Play(preset)) { text = "Play" };
                play.SetEnabled(Application.isPlaying);
                row.Add(play);
                _presets.Add(row);
            }
        }

        private static VisualElement Section(string title)
        {
            var foldout = new Foldout { text = title, value = true };
            return foldout;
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
