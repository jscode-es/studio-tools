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

        /// <summary>The menu item of the Commands window, invoked by path for the same reason.</summary>
        public const string CommandsMenuPath = StudioMenuPaths.QADebug + "Commands";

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

            foreach (var command in StudioCommands.Discover())
            {
                yield return new StudioSearchEntry(StudioSearchKind.Command, command.Id, "Command: " + command.Id, command.Description, "run automation cli mcp script");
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
                case StudioSearchKind.Command:
                    return RunOrOpen(entry.Id);
                default:
                    return false;
            }
        }

        /// <summary>A command that only reads and needs no arguments runs at once and logs its answer; any other opens the Commands window.</summary>
        private static bool RunOrOpen(string id)
        {
            var commands = StudioCommands.Discover();
            var command = StudioCommands.Find(commands, id);
            if (command == null)
            {
                return false;
            }

            var needsArguments = false;
            for (var i = 0; command.Arguments != null && i < command.Arguments.Count; i++)
            {
                needsArguments |= command.Arguments[i].Required;
            }

            if (command.Effect != StudioCommandEffect.ReadOnly || needsArguments)
            {
                return EditorApplication.ExecuteMenuItem(CommandsMenuPath);
            }

            var result = StudioCommands.Run(commands, id, string.Empty);
            StudioLog.Info(id + ": " + result.Message);
            return true;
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
