using System;
using System.Collections.Generic;
using UnityEditor;

namespace Studio.Editor.Modules.ProjectSetup
{
    public sealed class ProjectStructureApplyResult
    {
        public ProjectStructureApplyResult(IReadOnlyList<string> created, IReadOnlyList<string> errors)
        {
            Created = created;
            Errors = errors;
        }

        /// <summary>Paths, relative to Assets, of the folders that were created.</summary>
        public IReadOnlyList<string> Created { get; }

        public IReadOnlyList<string> Errors { get; }
    }

    /// <summary>Creates the missing folders of a report. It never deletes, moves or overwrites anything.</summary>
    public static class ProjectStructureApplier
    {
        /// <param name="report">Report produced by <see cref="ProjectStructurePlanner"/>.</param>
        /// <param name="createFolder">Creates a folder given its parent asset path and its name. Defaults to the AssetDatabase.</param>
        public static ProjectStructureApplyResult CreateMissing(
            ProjectStructureReport report,
            Func<string, string, bool> createFolder = null)
        {
            if (report == null)
            {
                throw new ArgumentNullException(nameof(report));
            }

            createFolder = createFolder ?? CreateWithAssetDatabase;

            var available = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var created = new List<string>();
            var errors = new List<string>();

            foreach (var item in report.Items)
            {
                if (item.State == FolderState.Present)
                {
                    available.Add(item.Path);
                    continue;
                }

                if (item.State != FolderState.Missing)
                {
                    continue;
                }

                if (item.ParentPath != null && !available.Contains(item.ParentPath))
                {
                    errors.Add($"'{item.Path}' was skipped because its parent folder is not available.");
                    continue;
                }

                var parentAssetPath = item.ParentPath == null ? "Assets" : "Assets/" + item.ParentPath;
                if (createFolder(parentAssetPath, item.Name))
                {
                    available.Add(item.Path);
                    created.Add(item.Path);
                }
                else
                {
                    errors.Add($"The folder 'Assets/{item.Path}' could not be created.");
                }
            }

            return new ProjectStructureApplyResult(created, errors);
        }

        private static bool CreateWithAssetDatabase(string parentAssetPath, string name)
        {
            return !string.IsNullOrEmpty(AssetDatabase.CreateFolder(parentAssetPath, name));
        }
    }
}
