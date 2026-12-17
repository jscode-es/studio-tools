using System;
using System.Collections.Generic;
using UnityEditor;

namespace Studio.Editor.Modules.ProjectSetup
{
    /// <summary>The structure Project Setup works with, and where it comes from.</summary>
    public sealed class ResolvedProjectStructure
    {
        public ResolvedProjectStructure(
            ProjectStructureDefinition definition,
            string description,
            StudioProjectStructureAsset asset,
            IReadOnlyList<string> warnings)
        {
            Definition = definition;
            Description = description;
            Asset = asset;
            Warnings = warnings;
        }

        public ProjectStructureDefinition Definition { get; }

        /// <summary>Human readable origin, for example "Studio standard structure".</summary>
        public string Description { get; }

        /// <summary>The project's override asset, or null when the standard structure is used.</summary>
        public StudioProjectStructureAsset Asset { get; }

        public IReadOnlyList<string> Warnings { get; }
    }

    /// <summary>Chooses between the project's own structure asset and the studio standard.</summary>
    public static class ProjectStructureSource
    {
        public const string DefaultAssetPath = "Assets/_Project/Settings/StudioProjectStructure.asset";

        public static ResolvedProjectStructure Resolve()
        {
            var warnings = new List<string>();
            var guids = AssetDatabase.FindAssets("t:" + nameof(StudioProjectStructureAsset));

            var paths = new List<string>(guids.Length);
            foreach (var guid in guids)
            {
                paths.Add(AssetDatabase.GUIDToAssetPath(guid));
            }

            paths.Sort(StringComparer.Ordinal);

            if (paths.Count > 0)
            {
                var asset = AssetDatabase.LoadAssetAtPath<StudioProjectStructureAsset>(paths[0]);
                if (asset != null)
                {
                    if (paths.Count > 1)
                    {
                        warnings.Add($"{paths.Count} structure assets were found. Using '{paths[0]}' and ignoring the rest.");
                    }

                    var definition = ProjectStructureDefinition.Create(asset.Folders, out var errors);
                    warnings.AddRange(errors);
                    return new ResolvedProjectStructure(definition, $"Custom structure: {paths[0]}", asset, warnings);
                }

                warnings.Add($"'{paths[0]}' could not be loaded. Using the standard structure.");
            }

            return new ResolvedProjectStructure(
                ProjectStructureStandard.CreateDefinition(),
                "Studio standard structure",
                null,
                warnings);
        }
    }
}
