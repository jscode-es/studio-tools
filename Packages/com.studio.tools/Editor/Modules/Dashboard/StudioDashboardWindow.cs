using System;
using Studio.Editor.Core;
using Studio.Editor.UI;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.Dashboard
{
    /// <summary>Central entry point: lists every registered module grouped by category.</summary>
    public sealed class StudioDashboardWindow : EditorWindow
    {
        private const string UxmlPath = StudioPaths.PackageRoot + "/Editor/Modules/Dashboard/StudioDashboard.uxml";

        private const string ModuleManagerMenuPath = StudioMenuPaths.Settings + "Module Manager";

        private ScrollView _list;
        private string _query = string.Empty;

        [MenuItem(StudioMenuPaths.Dashboard, false, StudioMenuPriority.Dashboard)]
        public static void Open()
        {
            var window = GetWindow<StudioDashboardWindow>();
            window.titleContent = new GUIContent("Studio Dashboard");
            window.minSize = new Vector2(360f, 300f);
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

            _list = root.Q<ScrollView>("module-list");
            var search = root.Q<ToolbarSearchField>("search-field");
            search.RegisterValueChangedCallback(evt =>
            {
                _query = evt.newValue ?? string.Empty;
                Rebuild();
            });

            // Loose coupling: the Module Manager is optional, so the menu item is invoked by path.
            root.Q<Button>("manage-button").clicked += () => EditorApplication.ExecuteMenuItem(ModuleManagerMenuPath);

            Rebuild();
        }

        private void Rebuild()
        {
            _list.Clear();
            var registry = StudioModuleRegistry.Default;

            if (registry.Errors.Count > 0)
            {
                _list.Add(new HelpBox(string.Join("\n", registry.Errors), HelpBoxMessageType.Warning));
            }

            if (registry.Modules.Count == 0)
            {
                _list.Add(new StudioEmptyState(
                    "No modules installed",
                    "Install modules from Studio > Settings > Module Manager. They appear here as soon as they are added to the project."));
                return;
            }

            var anyShown = false;
            foreach (var info in StudioCategories.All)
            {
                var modules = registry.GetByCategory(info.Category);
                var header = (Label)null;

                foreach (var module in modules)
                {
                    if (!Matches(module, _query))
                    {
                        continue;
                    }

                    if (header == null)
                    {
                        header = new Label(info.DisplayName);
                        header.AddToClassList("studio-section-title");
                        _list.Add(header);
                    }

                    _list.Add(CreateCard(module));
                    anyShown = true;
                }
            }

            if (!anyShown)
            {
                _list.Add(new StudioEmptyState("No results", $"No module matches \"{_query}\"."));
            }
        }

        private static bool Matches(IStudioModule module, string query)
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                return true;
            }

            return Contains(module.DisplayName, query) || Contains(module.Description, query);
        }

        private static bool Contains(string text, string query)
        {
            return !string.IsNullOrEmpty(text) && text.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static VisualElement CreateCard(IStudioModule module)
        {
            var card = new VisualElement();
            card.AddToClassList("studio-card");

            var text = new VisualElement();
            text.AddToClassList("studio-card__text");

            var title = new Label(module.DisplayName);
            title.AddToClassList("studio-card__title");
            text.Add(title);

            if (!string.IsNullOrEmpty(module.Description))
            {
                var description = new Label(module.Description);
                description.AddToClassList("studio-card__description");
                text.Add(description);
            }

            card.Add(text);
            card.Add(new Button(() => OpenModule(module)) { text = "Open" });
            return card;
        }

        private static void OpenModule(IStudioModule module)
        {
            try
            {
                module.Open();
            }
            catch (Exception exception)
            {
                StudioLog.Exception($"Module '{module.Id}' failed to open.", exception);
            }
        }
    }
}
