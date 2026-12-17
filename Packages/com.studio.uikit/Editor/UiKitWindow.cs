using System.Collections.Generic;
using System.Globalization;
using Studio.Editor.Core;
using Studio.Editor.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.UiKit
{
    /// <summary>
    /// Creates screens from templates and edits the project's theme. The theme is stored as a short USS file in the
    /// project, so the package itself is never modified.
    /// </summary>
    public sealed class UiKitWindow : EditorWindow
    {
        private const string UxmlPath = "Packages/com.studio.uikit/Editor/UiKit.uxml";

        private VisualElement _noticeArea;
        private VisualElement _screensPanel;
        private VisualElement _themePanel;
        private VisualElement _templateList;
        private ScrollView _tokenList;
        private Button _screensTab;
        private Button _themeTab;
        private Button _applyButton;
        private Button _revertButton;
        private Button _resetButton;
        private TextField _nameField;
        private TextField _titleField;
        private Toggle _sceneToggle;

        private readonly Dictionary<string, string> _saved = new Dictionary<string, string>();
        private readonly Dictionary<string, string> _edited = new Dictionary<string, string>();
        private readonly Dictionary<string, VisualElement> _rows = new Dictionary<string, VisualElement>();
        private bool _showTheme;

        [MenuItem(StudioMenuPaths.UIUX + "UI Kit", false, StudioMenuPriority.UIUX)]
        public static void Open()
        {
            var window = GetWindow<UiKitWindow>();
            window.titleContent = new GUIContent("UI Kit");
            window.minSize = new Vector2(520f, 400f);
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

            _noticeArea = root.Q("notice-area");
            _screensPanel = root.Q("screens-panel");
            _themePanel = root.Q("theme-panel");
            _templateList = root.Q("template-list");
            _tokenList = root.Q<ScrollView>("token-list");
            _screensTab = root.Q<Button>("screens-tab");
            _themeTab = root.Q<Button>("theme-tab");
            _applyButton = root.Q<Button>("apply-button");
            _revertButton = root.Q<Button>("revert-button");
            _resetButton = root.Q<Button>("reset-button");
            _nameField = root.Q<TextField>("screen-name");
            _titleField = root.Q<TextField>("screen-title");
            _sceneToggle = root.Q<Toggle>("add-to-scene");

            _screensTab.clicked += () => ShowTab(false);
            _themeTab.clicked += () => ShowTab(true);
            _applyButton.clicked += Apply;
            _revertButton.clicked += LoadFromProject;
            _resetButton.clicked += ResetToDefaults;
            root.Q<Button>("open-file-button").clicked += SelectOverridesFile;

            BuildTemplates();
            LoadFromProject();
            ShowTab(_showTheme);
        }

        private void ShowTab(bool theme)
        {
            _showTheme = theme;
            _screensPanel.style.display = theme ? DisplayStyle.None : DisplayStyle.Flex;
            _themePanel.style.display = theme ? DisplayStyle.Flex : DisplayStyle.None;
            _screensTab.EnableInClassList("uikit-tab--active", !theme);
            _themeTab.EnableInClassList("uikit-tab--active", theme);
        }

        // ---------------------------------------------------------------- Screens

        private void BuildTemplates()
        {
            _templateList.Clear();
            foreach (var template in UiTemplates.All)
            {
                var captured = template;
                var card = new VisualElement();
                card.AddToClassList("uikit-template");

                var text = new VisualElement();
                text.AddToClassList("uikit-template__text");
                var name = new Label(template.DisplayName);
                name.AddToClassList("uikit-template__name");
                var description = new Label(template.Description);
                description.AddToClassList("uikit-template__description");
                text.Add(name);
                text.Add(description);

                var button = new Button(() => CreateScreen(captured)) { text = "Create" };
                button.AddToClassList("uikit-template__button");

                card.Add(text);
                card.Add(button);
                _templateList.Add(card);
            }
        }

        private void CreateScreen(UiScreenTemplate template)
        {
            var name = string.IsNullOrWhiteSpace(_nameField.value) ? UiTemplates.SanitizeName(template.DisplayName) : _nameField.value;
            var result = UiScreenGenerator.Generate(template, name, _titleField.value, _sceneToggle.value);
            ShowNotice(result.Message, !result.Success);
        }

        // ------------------------------------------------------------------ Theme

        private void LoadFromProject()
        {
            _saved.Clear();
            _edited.Clear();
            foreach (var pair in UiKitProject.ReadOverrides())
            {
                _saved[pair.Key] = pair.Value;
                _edited[pair.Key] = pair.Value;
            }

            BuildTokenRows();
            RefreshChangedState();
        }

        private void BuildTokenRows()
        {
            _tokenList.Clear();
            _rows.Clear();

            string group = null;
            foreach (var token in UiThemeTokens.All)
            {
                if (token.Group != group)
                {
                    group = token.Group;
                    var title = new Label(group);
                    title.AddToClassList("uikit-group-title");
                    _tokenList.Add(title);
                }

                var captured = token;
                var value = _edited.TryGetValue(token.Name, out var current) ? current : token.DefaultValue;
                VisualElement field;
                if (token.Kind == UiTokenKind.Color)
                {
                    var colorField = new UnityEditor.UIElements.ColorField(token.Label) { showAlpha = true, value = ParseColor(value) };
                    colorField.RegisterValueChangedCallback(evt => OnTokenEdited(captured, FormatColor(evt.newValue)));
                    field = colorField;
                }
                else
                {
                    var lengthField = new IntegerField(token.Label) { value = Mathf.RoundToInt(ParseLength(value)) };
                    lengthField.RegisterValueChangedCallback(evt => OnTokenEdited(captured, FormatLength(evt.newValue)));
                    field = lengthField;
                }

                field.tooltip = UiThemeTokens.Prefix + token.Name;
                _rows[token.Name] = field;
                _tokenList.Add(field);
            }
        }

        private void OnTokenEdited(UiThemeToken token, string value)
        {
            _edited[token.Name] = value;
            RefreshChangedState();
        }

        private void RefreshChangedState()
        {
            var changed = false;
            foreach (var token in UiThemeTokens.All)
            {
                var edited = Effective(_edited, token);
                var saved = Effective(_saved, token);
                var different = !string.Equals(edited, saved, System.StringComparison.OrdinalIgnoreCase);
                changed |= different;
                if (_rows.TryGetValue(token.Name, out var row))
                {
                    row.EnableInClassList("uikit-token--changed", different);
                }
            }

            _applyButton.SetEnabled(changed);
            _revertButton.SetEnabled(changed);
        }

        private static string Effective(Dictionary<string, string> values, UiThemeToken token)
        {
            return values.TryGetValue(token.Name, out var value) && UiThemeStyle.IsValidValue(token.Kind, value)
                ? value
                : token.DefaultValue;
        }

        private void Apply()
        {
            UiKitProject.WriteOverrides(_edited);
            _saved.Clear();
            foreach (var pair in UiKitProject.ReadOverrides())
            {
                _saved[pair.Key] = pair.Value;
            }

            RefreshChangedState();
            ShowNotice($"Saved to '{UiKitProject.OverridesPath}'. Open UI Documents pick the change up on their own.", false);
        }

        private void ResetToDefaults()
        {
            if (!EditorUtility.DisplayDialog(
                    "Reset the theme",
                    "Every colour and size goes back to the Studio defaults. Anything you wrote in the overrides file outside the Studio block is kept.",
                    "Reset",
                    "Cancel"))
            {
                return;
            }

            _edited.Clear();
            UiKitProject.WriteOverrides(_edited);
            LoadFromProject();
            ShowNotice("The theme is back to the Studio defaults.", false);
        }

        private void SelectOverridesFile()
        {
            UiKitProject.EnsureOverridesFile();
            var asset = AssetDatabase.LoadAssetAtPath<Object>(UiKitProject.OverridesPath);
            if (asset != null)
            {
                Selection.activeObject = asset;
                EditorGUIUtility.PingObject(asset);
            }
        }

        // ---------------------------------------------------------------- Helpers

        private static Color ParseColor(string value)
        {
            return ColorUtility.TryParseHtmlString(value, out var color) ? color : Color.magenta;
        }

        private static string FormatColor(Color color)
        {
            return "#" + (color.a >= 0.999f ? ColorUtility.ToHtmlStringRGB(color) : ColorUtility.ToHtmlStringRGBA(color));
        }

        private static float ParseLength(string value)
        {
            var number = value.EndsWith("px", System.StringComparison.Ordinal) ? value.Substring(0, value.Length - 2) : value;
            return float.TryParse(number, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) ? parsed : 0f;
        }

        private static string FormatLength(int value)
        {
            return Mathf.Max(0, value).ToString(CultureInfo.InvariantCulture) + "px";
        }

        private void ShowNotice(string message, bool isError)
        {
            _noticeArea.Clear();
            _noticeArea.Add(new HelpBox(message, isError ? HelpBoxMessageType.Error : HelpBoxMessageType.Info));
        }
    }
}
