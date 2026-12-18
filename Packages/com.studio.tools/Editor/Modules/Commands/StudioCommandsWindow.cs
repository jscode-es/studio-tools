using System.Collections.Generic;
using Studio.Editor.Core;
using Studio.Editor.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.Commands
{
    /// <summary>
    /// The Studio commands in one place: pick one, type its arguments, run it and read the answer. They are the same
    /// commands a build script runs with <c>-executeMethod Studio.Editor.Core.StudioBatch.Run</c> and an AI agent runs through the Unity CLI.
    /// </summary>
    public sealed class StudioCommandsWindow : EditorWindow
    {
        private const string StylePath = StudioPaths.PackageRoot + "/Editor/Modules/Commands/StudioCommands.uss";

        private List<IStudioCommand> _commands = new List<IStudioCommand>();
        private IStudioCommand _selected;
        private string _filter = string.Empty;
        private string _arguments = string.Empty;
        private bool _confirm;
        private bool _dryRun;
        private string _lastJson = string.Empty;

        private VisualElement _list;
        private VisualElement _detail;

        [MenuItem(StudioBuiltInSearchSource.CommandsMenuPath, false, StudioMenuPriority.QADebug + 1)]
        public static void Open()
        {
            var window = GetWindow<StudioCommandsWindow>();
            window.titleContent = new GUIContent("Studio Commands");
            window.minSize = new Vector2(380f, 360f);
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

            var bar = new StudioToolbar();
            bar.AddButton("Refresh", Reload);
            bar.AddSearch(query =>
            {
                _filter = query;
                RebuildList();
            }, _filter);
            root.Add(bar);

            var page = new ScrollView();
            page.AddToClassList("studio-root");
            root.Add(page);

            page.Add(MakeLabel("Commands", "studio-title"));
            page.Add(MakeLabel("Studio operations that run without opening a window. A script calls them with -executeMethod Studio.Editor.Core.StudioBatch.Run, and an AI agent through the Unity CLI when the Unity Pipeline package is installed.", "studio-subtitle"));

            _list = new VisualElement();
            _list.AddToClassList("scw-list");
            page.Add(_list);

            _detail = new VisualElement();
            page.Add(_detail);

            Reload();
        }

        private void Reload()
        {
            _commands = StudioCommands.Discover();
            if (_selected != null)
            {
                _selected = StudioCommands.Find(_commands, _selected.Id);
            }

            RebuildList();
            RebuildDetail();
        }

        private void RebuildList()
        {
            if (_list == null)
            {
                return;
            }

            _list.Clear();
            if (_commands.Count == 0)
            {
                _list.Add(new StudioEmptyState("No commands", "Packages add commands by implementing IStudioCommand."));
                return;
            }

            var shown = 0;
            foreach (var command in _commands)
            {
                if (!StudioTextFilter.Matches(_filter, command.Id, command.Description))
                {
                    continue;
                }

                var captured = command;
                var item = new Button(() => Select(captured));
                item.AddToClassList("scw-item");
                item.EnableInClassList("scw-item--selected", ReferenceEquals(_selected, command));
                item.Add(new Label(command.Id));
                var effect = new Label(command.Effect.ToString());
                effect.AddToClassList("scw-item-effect");
                item.Add(effect);
                item.tooltip = command.Description;
                _list.Add(item);
                shown++;
            }

            if (shown == 0)
            {
                _list.Add(new StudioEmptyState("Nothing matches", "Try other words."));
            }
        }

        private void Select(IStudioCommand command)
        {
            _selected = command;
            _arguments = string.Empty;
            _confirm = false;
            _dryRun = false;
            _lastJson = string.Empty;
            RebuildList();
            RebuildDetail();
        }

        private void RebuildDetail()
        {
            if (_detail == null)
            {
                return;
            }

            _detail.Clear();
            if (_selected == null)
            {
                _detail.Add(MakeLabel("Pick a command to see its arguments and run it.", "scw-help"));
                return;
            }

            _detail.Add(MakeLabel(StudioCommands.Describe(_selected), "scw-help"));

            var arguments = new TextField("Arguments") { value = _arguments, tooltip = "name=value pairs, for example check=studio.scenes. Quote values that have spaces." };
            arguments.RegisterValueChangedCallback(evt => _arguments = evt.newValue);
            _detail.Add(arguments);

            if (_selected.Effect == StudioCommandEffect.Destructive)
            {
                var confirm = new Toggle("Confirm") { value = _confirm, tooltip = "Accept the effect of this command." };
                confirm.RegisterValueChangedCallback(evt => _confirm = evt.newValue);
                _detail.Add(confirm);
            }

            var dryRun = new Toggle("Dry run") { value = _dryRun, tooltip = "Only say what the command would do." };
            dryRun.RegisterValueChangedCallback(evt => _dryRun = evt.newValue);
            _detail.Add(dryRun);

            var buttons = new VisualElement { style = { flexDirection = FlexDirection.Row } };
            buttons.Add(new Button(RunSelected) { text = "Run" });
            buttons.Add(new Button(CopyJson) { text = "Copy JSON" });
            _detail.Add(buttons);
        }

        private void RunSelected()
        {
            if (_selected == null)
            {
                return;
            }

            var line = _arguments;
            if (_confirm)
            {
                line += " --" + StudioCommandRequest.ConfirmName;
            }

            if (_dryRun)
            {
                line += " --" + StudioCommandRequest.DryRunName;
            }

            var result = StudioCommands.Run(_commands, _selected.Id, line);
            _lastJson = result.ToJson();

            // The answer goes below the buttons and stays there until another command runs.
            var existing = _detail.Q<VisualElement>("scw-answer");
            existing?.RemoveFromHierarchy();

            var answer = new VisualElement { name = "scw-answer" };
            var status = MakeLabel(result.Status + ": " + result.Message, "scw-status");
            status.EnableInClassList("scw-status--ok", result.Success);
            status.EnableInClassList("scw-status--bad", !result.Success);
            answer.Add(status);

            var output = new TextField { multiline = true, isReadOnly = true, value = _lastJson };
            output.AddToClassList("scw-output");
            answer.Add(output);
            _detail.Add(answer);
        }

        private void CopyJson()
        {
            if (_lastJson.Length > 0)
            {
                GUIUtility.systemCopyBuffer = _lastJson;
                ShowNotification(new GUIContent("Copied"));
            }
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
