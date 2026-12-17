using System;
using System.Collections.Generic;
using UnityEditor;

namespace Studio.Editor.Core
{
    /// <summary>
    /// What the core knows by itself: the registered modules, the settings sections, the documentation of the installed
    /// packages and the pre-build checks.
    /// </summary>
    public sealed class StudioBuiltInSearchSource : IStudioSearchSource
    {
        /// <summary>The menu item of the Health window, invoked by path so the core does not reference that module.</summary>
        public const string HealthMenuPath = StudioMenuPaths.QADebug + "Health";

        public IEnumerable<StudioSearchEntry> GetEntries()
        {
            var modules = StudioModuleRegistry.Default.Modules;
            for (var i = 0; i < modules.Count; i++)
            {
                var module = modules[i];
                yield return new StudioSearchEntry(StudioSearchKind.Module, module.Id, module.DisplayName, module.Description, StudioCategories.Get(module.Category).DisplayName);
            }

            foreach (var section in StudioSettingsSections.Discover())
            {
                yield return new StudioSearchEntry(StudioSearchKind.Setting, section.Id, section.Title + " settings", "Project Settings > Studio > " + section.Title, "settings preferences options");
            }

            foreach (var source in DocPackages.FromInstalledPackages())
            {
                yield return new StudioSearchEntry(StudioSearchKind.Documentation, source.Name, (string.IsNullOrEmpty(source.DisplayName) ? source.Name : source.DisplayName) + " documentation", "Studio > Help > Documentation", "docs help manual readme");
            }

            foreach (var check in StudioPreflightChecks.Discover())
            {
                yield return new StudioSearchEntry(StudioSearchKind.Check, check.Id, "Check: " + check.Title, "Pre-build check, shown in the Health panel", "health validate preflight build");
            }
        }

        public bool Execute(StudioSearchEntry entry)
        {
            switch (entry.Kind)
            {
                case StudioSearchKind.Module:
                    var module = StudioModuleRegistry.Default.Find(entry.Id);
                    if (module == null)
                    {
                        return false;
                    }

                    module.Open();
                    return true;
                case StudioSearchKind.Setting:
                    SettingsService.OpenProjectSettings(StudioPaths.SettingsPagePath);
                    return true;
                case StudioSearchKind.Documentation:
                    StudioDocumentationRequest.Open(entry.Id);
                    return true;
                case StudioSearchKind.Check:
                    return EditorApplication.ExecuteMenuItem(HealthMenuPath);
                default:
                    return false;
            }
        }
    }

    /// <summary>All the search sources: the built-in one plus every <see cref="IStudioSearchSource"/> in the project.</summary>
    public static class StudioSearchSources
    {
        public static List<IStudioSearchSource> Discover()
        {
            var sources = new List<IStudioSearchSource> { new StudioBuiltInSearchSource() };
            var found = StudioTypeDiscovery.CreateInstances<IStudioSearchSource>(message => StudioLog.Warning("Search source " + message));
            for (var i = 0; i < found.Count; i++)
            {
                if (!(found[i] is StudioBuiltInSearchSource))
                {
                    sources.Add(found[i]);
                }
            }

            return sources;
        }
    }
}
