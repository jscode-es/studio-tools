using Studio.Editor.Core;
using Studio.Editor.UI;
using Studio.Runtime.Controller;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.PlayerControl
{
    /// <summary>Creates a ready-to-play player of any kind in the open scene.</summary>
    public sealed class ControllerWindow : EditorWindow
    {
        private const string StylePath = "Packages/com.studio.controller/Editor/ControllerWindow.uss";

        private PlayerKind _kind = PlayerKind.ThirdPerson;
        private ControllerProfile _profile;
        private GameObject _visual;
        private bool _useCinemachine;

        private EnumField _kindField;
        private ObjectField _profileField;
        private Label _kindInfo;
        private Button _createButton;
        private VisualElement _noticeArea;
        private Toggle _cinemachineToggle;

        [MenuItem(StudioMenuPaths.Gameplay + "Character Controller", false, StudioMenuPriority.Gameplay)]
        public static void Open()
        {
            var window = GetWindow<ControllerWindow>();
            window.titleContent = new GUIContent("Character Controller");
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

            page.Add(MakeLabel("Character Controller", "studio-title"));
            page.Add(MakeLabel("Create a player that already walks, jumps and has its camera, in one click.", "studio-subtitle"));

            _kindField = new EnumField("Kind of player", _kind);
            _kindField.RegisterValueChangedCallback(evt =>
            {
                _kind = (PlayerKind)evt.newValue;
                if (_profile != null && _profile.Kind != _kind)
                {
                    _profile = null;
                    _profileField.SetValueWithoutNotify(null);
                }

                Refresh();
            });
            page.Add(_kindField);

            _kindInfo = MakeLabel(string.Empty, "controller-info");
            page.Add(_kindInfo);

            _profileField = new ObjectField("Profile")
            {
                objectType = typeof(ControllerProfile),
                allowSceneObjects = false,
                tooltip = "Movement, body and camera values. Leave empty to use (or create) the project's default profile for this kind.",
            };
            _profileField.RegisterValueChangedCallback(evt =>
            {
                _profile = evt.newValue as ControllerProfile;
                if (_profile != null)
                {
                    _kind = _profile.Kind;
                    _kindField.SetValueWithoutNotify(_kind);
                }

                Refresh();
            });
            page.Add(_profileField);

            var profileRow = new VisualElement();
            profileRow.AddToClassList("controller-row");
            profileRow.Add(new Button(CreateProfileOnly) { text = "New profile for this kind" });
            profileRow.Add(new Button(SelectProfile) { text = "Show in Project" });
            page.Add(profileRow);

            var visualField = new ObjectField("Model (optional)")
            {
                objectType = typeof(GameObject),
                allowSceneObjects = false,
                tooltip = "A prefab or model that becomes the body of the player. Leave empty for a capsule (none in first person).",
            };
            visualField.RegisterValueChangedCallback(evt => _visual = evt.newValue as GameObject);
            page.Add(visualField);

            _cinemachineToggle = new Toggle("Use Cinemachine") { value = _useCinemachine };
            _cinemachineToggle.RegisterValueChangedCallback(evt => _useCinemachine = evt.newValue);
            page.Add(_cinemachineToggle);

            _noticeArea = new VisualElement();
            page.Add(_noticeArea);

            _createButton = new Button(CreatePlayer) { text = "Create player in the scene" };
            _createButton.AddToClassList("controller-primary");
            page.Add(_createButton);

            page.Add(new HelpBox(
                "The player reads the Input System (keyboard, mouse and gamepad). In Project Settings > Player > Active Input Handling, choose Input System Package (New) or Both.",
                HelpBoxMessageType.Info));

            Refresh();
        }

        private void Refresh()
        {
            if (_kindInfo == null)
            {
                return;
            }

            _kindInfo.text = Describe(_kind);
            if (_cinemachineToggle != null)
            {
                var available = CinemachineBridge.IsAvailable;
                _cinemachineToggle.SetEnabled(available);
                _cinemachineToggle.tooltip = available
                    ? "Cinemachine places the camera instead of Studio's own camera."
                    : "Install Cinemachine 3.1 or newer from the Package Manager to use it. Studio's own camera is used until then.";
                if (!available)
                {
                    _useCinemachine = false;
                    _cinemachineToggle.SetValueWithoutNotify(false);
                }
            }

            if (_createButton != null)
            {
                _createButton.SetEnabled(!Application.isPlaying);
            }
        }

        private static string Describe(PlayerKind kind)
        {
            switch (kind)
            {
                case PlayerKind.FirstPerson:
                    return "The camera is the player's eyes and the body turns with it. Mouse or right stick to look.";
                case PlayerKind.TopDown:
                    return "A camera high above at a fixed angle. The body turns towards where it walks.";
                case PlayerKind.Isometric:
                    return "A fixed diagonal orthographic camera. Movement follows the camera's diagonal.";
                case PlayerKind.SideScroller:
                    return "Movement along one axis with the camera at the side (2.5D).";
                default:
                    return "The camera orbits behind the player with shoulder offset and wall collision.";
            }
        }

        private ControllerProfile ResolveProfile()
        {
            if (_profile != null)
            {
                return _profile;
            }

            var existing = ControllerAssets.FindProfile(_kind);
            return existing != null ? existing : ControllerAssets.CreateProfile(_kind);
        }

        private void CreateProfileOnly()
        {
            var profile = ControllerAssets.CreateProfile(_kind);
            _profile = profile;
            _profileField.SetValueWithoutNotify(profile);
            EditorGUIUtility.PingObject(profile);
            SetNotice($"Created '{profile.name}' in {ControllerAssets.FolderPath}.", HelpBoxMessageType.Info);
        }

        private void SelectProfile()
        {
            if (_profile == null)
            {
                SetNotice("No profile selected yet.", HelpBoxMessageType.Info);
                return;
            }

            Selection.activeObject = _profile;
            EditorGUIUtility.PingObject(_profile);
        }

        private void CreatePlayer()
        {
            ClearNotice();
            if (Application.isPlaying)
            {
                SetNotice("Leave Play mode first: a player created now would disappear when it ends.", HelpBoxMessageType.Warning);
                return;
            }

            var profile = ResolveProfile();
            if (_profile == null)
            {
                _profile = profile;
                _profileField.SetValueWithoutNotify(profile);
            }

            var position = SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView.pivot : Vector3.zero;
            var controller = PlayerFactory.Create(profile, _visual, position, _useCinemachine, out var error);
            if (controller == null)
            {
                SetNotice(error, HelpBoxMessageType.Error);
                return;
            }

            var message = $"Created a {profile.Kind} player at the centre of the Scene view. Press Play to try it.";
            if (!string.IsNullOrEmpty(PlayerFactory.LastWarning))
            {
                SetNotice(message + "\n" + PlayerFactory.LastWarning, HelpBoxMessageType.Warning);
                return;
            }

            SetNotice(message, HelpBoxMessageType.Info);
        }

        private static Label MakeLabel(string text, string cssClass)
        {
            var label = new Label(text);
            label.AddToClassList(cssClass);
            return label;
        }

        private void SetNotice(string message, HelpBoxMessageType type)
        {
            _noticeArea.Clear();
            _noticeArea.Add(new HelpBox(message, type));
        }

        private void ClearNotice()
        {
            _noticeArea.Clear();
        }
    }
}
