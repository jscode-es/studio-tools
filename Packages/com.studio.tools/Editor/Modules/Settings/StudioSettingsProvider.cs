using System;
using Studio.Editor.Core;
using Studio.Editor.UI;
using UnityEditor;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.Settings
{
    /// <summary>Registers the <b>Project Settings &gt; Studio</b> page and hosts the sections contributed by modules.</summary>
    public static class StudioSettingsProvider
    {
        public const string SettingsPath = StudioPaths.SettingsPagePath;

        [SettingsProvider]
        public static SettingsProvider CreateProvider()
        {
            return new SettingsProvider(SettingsPath, SettingsScope.Project)
            {
                label = "Studio",
                activateHandler = (searchContext, root) => BuildPage(root),
                keywords = new[] { "Studio", "Tools", "Modules" },
            };
        }

        private static void BuildPage(VisualElement root)
        {
            StudioTheme.Apply(root);
            root.AddToClassList("studio-root");

            var title = new Label("Studio");
            title.AddToClassList("studio-title");
            root.Add(title);

            var subtitle = new Label($"Settings shared by Studio and its modules. Version {StudioPackage.Version}.");
            subtitle.AddToClassList("studio-subtitle");
            root.Add(subtitle);

            var sections = StudioSettingsSections.Discover();
            if (sections.Count == 0)
            {
                root.Add(new StudioEmptyState(
                    "No settings yet",
                    "Modules that have settings add their own section here when they are installed."));
                return;
            }

            var host = new VisualElement();
            var noResults = new StudioEmptyState("No results", "No settings section matches the search.");
            noResults.style.display = DisplayStyle.None;

            var toolbar = new StudioToolbar();
            toolbar.AddSearch(query =>
            {
                var shown = StudioSections.Filter(host, query);
                noResults.style.display = shown == 0 ? DisplayStyle.Flex : DisplayStyle.None;
            });
            root.Insert(root.IndexOf(subtitle) + 1, toolbar);

            foreach (var section in sections)
            {
                var foldout = new Foldout { text = section.Title, value = true };
                foldout.Add(CreateContent(section));
                host.Add(foldout);
            }

            root.Add(host);
            root.Add(noResults);
        }

        private static VisualElement CreateContent(IStudioSettingsSection section)
        {
            try
            {
                var content = section.CreateContent();
                if (content != null)
                {
                    return content;
                }
            }
            catch (Exception exception)
            {
                StudioLog.Exception($"Settings section '{section.Id}' failed to build.", exception);
            }

            return new HelpBox($"The settings of '{section.Title}' could not be shown. See the Console.", HelpBoxMessageType.Error);
        }
    }
}
