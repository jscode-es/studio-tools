using System.Collections.Generic;
using Studio.Editor.Core;
using Studio.Editor.UI;
using Studio.Runtime.Diagnostics;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.DebugConsole
{
    /// <summary>
    /// Explains when the console is available, edits its settings and lists the commands the project defines.
    /// The console itself runs inside the game.
    /// </summary>
    public sealed class DebugConsoleWindow : EditorWindow
    {
        private const string UxmlPath = "Packages/com.studio.debug/Editor/DebugConsole.uxml";

        private VisualElement _statusArea;
        private VisualElement _settingsArea;
        private VisualElement _problemsArea;
        private VisualElement _commandsList;
        private string _query = string.Empty;
        private List<CommandInfo> _commands = new List<CommandInfo>();
        private List<string> _problems = new List<string>();

        [MenuItem(StudioMenuPaths.QADebug + "Debug Console", false, StudioMenuPriority.QADebug)]
        public static void Open()
        {
            var window = GetWindow<DebugConsoleWindow>();
            window.titleContent = new GUIContent("Debug Console");
            window.minSize = new Vector2(420f, 360f);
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

            _statusArea = root.Q<VisualElement>("status-area");
            _settingsArea = root.Q<VisualElement>("settings-area");
            _problemsArea = root.Q<VisualElement>("problems-area");
            _commandsList = root.Q<VisualElement>("commands-list");
            var searchField = root.Q<ToolbarSearchField>("search-field");
            var refreshButton = root.Q<Button>("refresh-button");

            if (_statusArea == null || _settingsArea == null || _problemsArea == null
                || _commandsList == null || searchField == null || refreshButton == null)
            {
                // Happens when the UXML and the code are out of sync, for example while scripts are recompiling.
                _commandsList = null;
                root.Clear();
                root.Add(new HelpBox("The window layout does not match its code. Close and reopen the window.", HelpBoxMessageType.Error));
                return;
            }

            searchField.RegisterValueChangedCallback(evt =>
            {
                _query = evt.newValue ?? string.Empty;
                RefreshCommandList();
            });
            refreshButton.clicked += () =>
            {
                LoadCommands();
                RefreshCommandList();
            };

            _settingsArea.Add(DebugConsoleSettingsPanel.Create());
            RefreshStatus();
            LoadCommands();
            RefreshCommandList();
        }

        private void RefreshStatus()
        {
            _statusArea.Clear();

            var settings = DebugConsoleSettingsAsset.Find();
            var key = settings != null ? settings.ToggleKey.ToString() : KeyCode.BackQuote.ToString();
            var enabled = settings == null || settings.Enabled;

            AddLine(_statusArea, enabled ? "Active in Play Mode and development builds" : "Turned off in the settings", true);
            AddLine(_statusArea, $"Press {key} in the Game view to open it. On mobile, the Debug button opens it.", false);
            AddLine(_statusArea, "Release builds do not include the console: its assembly is only compiled in the Editor and in development builds.", false);
        }

        private void LoadCommands()
        {
            var registry = new CommandRegistry();
            var problems = new List<string>();
            CommandDiscovery.Discover(CommandDiscovery.GetGameTypes(), registry, problems.Add);
            _commands = registry.GetAll();
            _problems = problems;
        }

        private void RefreshCommandList()
        {
            if (_commandsList == null)
            {
                return;
            }

            _problemsArea.Clear();
            foreach (var problem in _problems)
            {
                _problemsArea.Add(new HelpBox(problem, HelpBoxMessageType.Warning));
            }

            _commandsList.Clear();
            var shown = 0;
            foreach (var command in _commands)
            {
                if (_query.Length > 0
                    && command.Name.IndexOf(_query, System.StringComparison.OrdinalIgnoreCase) < 0
                    && command.Description.IndexOf(_query, System.StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                shown++;
                var row = new VisualElement();
                row.AddToClassList("debug-console-command");

                var usage = new Label(command.Usage);
                usage.AddToClassList("debug-console-command__usage");
                row.Add(usage);

                if (command.Description.Length > 0)
                {
                    var description = new Label(command.Description);
                    description.AddToClassList("debug-console-command__text");
                    row.Add(description);
                }

                var source = new Label(command.Source);
                source.AddToClassList("debug-console-command__source");
                row.Add(source);

                _commandsList.Add(row);
            }

            if (shown == 0)
            {
                _commandsList.Add(new Label(_commands.Count == 0
                    ? "No commands found. Mark a static method with [StudioCommand] to add one."
                    : "No command matches the search."));
            }
        }

        private static void AddLine(VisualElement parent, string text, bool title)
        {
            var label = new Label(text);
            label.AddToClassList(title ? "debug-console-status__title" : "debug-console-status__text");
            parent.Add(label);
        }
    }
}
