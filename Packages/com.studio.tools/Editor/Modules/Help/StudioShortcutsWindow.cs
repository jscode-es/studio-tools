using System.Collections.Generic;
using Studio.Editor.Core;
using Studio.Editor.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.Help
{
    /// <summary>Lists the keyboard and mouse shortcuts that every installed Studio tool declares.</summary>
    public sealed class StudioShortcutsWindow : EditorWindow
    {
        private const string MenuPath = StudioMenuPaths.Help + "Shortcuts";

        private List<StudioShortcut> _all = new List<StudioShortcut>();
        private ScrollView _list;
        private string _query = string.Empty;

        [MenuItem(MenuPath, false, StudioMenuPriority.Help + 2)]
        public static void Open()
        {
            var window = GetWindow<StudioShortcutsWindow>();
            window.titleContent = new GUIContent("Studio Shortcuts");
            window.minSize = new Vector2(320f, 240f);
            window.Show();
        }

        private void CreateGUI()
        {
            var root = rootVisualElement;
            StudioTheme.Apply(root);
            root.AddToClassList("studio-root");

            var title = new Label("Shortcuts");
            title.AddToClassList("studio-title");
            root.Add(title);

            var subtitle = new Label("Every shortcut declared by the Studio tools installed in this project.");
            subtitle.AddToClassList("studio-subtitle");
            root.Add(subtitle);

            var toolbar = new StudioToolbar();
            toolbar.AddSearch(query =>
            {
                _query = query;
                Rebuild();
            }, _query);
            toolbar.AddSpacer();
            toolbar.AddButton("Refresh", Reload, "Read the shortcuts of the installed tools again.");
            root.Add(toolbar);

            _list = new ScrollView();
            _list.style.flexGrow = 1f;
            root.Add(_list);

            Reload();
        }

        private void Reload()
        {
            _all = StudioShortcuts.Discover();
            Rebuild();
        }

        private void Rebuild()
        {
            if (_list == null)
            {
                return;
            }

            _list.Clear();
            if (_all.Count == 0)
            {
                _list.Add(new StudioEmptyState(
                    "No shortcuts yet",
                    "Tools that have keyboard or mouse shortcuts list them here once they are installed."));
                return;
            }

            var shown = StudioShortcuts.Filter(_all, _query);
            if (shown.Count == 0)
            {
                _list.Add(new StudioEmptyState("No results", "No shortcut matches \"" + _query + "\"."));
                return;
            }

            string currentTool = null;
            foreach (var shortcut in shown)
            {
                if (!string.Equals(currentTool, shortcut.Tool, System.StringComparison.OrdinalIgnoreCase))
                {
                    currentTool = shortcut.Tool;
                    var header = new Label(shortcut.Tool);
                    header.AddToClassList("studio-section-title");
                    _list.Add(header);
                }

                _list.Add(CreateRow(shortcut));
            }
        }

        private static VisualElement CreateRow(StudioShortcut shortcut)
        {
            var row = new VisualElement();
            row.AddToClassList("studio-row");

            var keys = new Label(shortcut.Keys);
            keys.AddToClassList("studio-keys");
            row.Add(keys);

            var description = new Label(shortcut.Description);
            description.style.flexShrink = 1f;
            description.style.whiteSpace = WhiteSpace.Normal;
            row.Add(description);
            return row;
        }
    }
}
