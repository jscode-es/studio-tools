using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;

namespace Studio.Editor.Modules.ProjectSetup
{
    /// <summary>The asset operations a cleanup needs. Implemented over the AssetDatabase and by fakes in tests.</summary>
    public interface IAssetOperations
    {
        /// <summary>Creates the folder and its parents when missing. Returns false if something is in the way.</summary>
        bool EnsureFolder(string assetPath);

        /// <summary>Moves an asset. Returns an empty string on success, otherwise the error message.</summary>
        string Move(string source, string target);

        bool MoveToTrash(string assetPath);

        bool IsFolderEmpty(string folderPath);
    }

    public sealed class TemplateCleanupResult
    {
        public TemplateCleanupResult(int moved, int trashed, IReadOnlyList<string> errors)
        {
            Moved = moved;
            Trashed = trashed;
            Errors = errors;
        }

        public int Moved { get; }

        public int Trashed { get; }

        public IReadOnlyList<string> Errors { get; }
    }

    /// <summary>Applies a <see cref="TemplateCleanupPlan"/>. It only moves assets and sends items to the Trash; it never deletes for good.</summary>
    public static class TemplateCleanupApplier
    {
        public static TemplateCleanupResult Apply(TemplateCleanupPlan plan, IAssetOperations operations)
        {
            if (plan == null)
            {
                throw new ArgumentNullException(nameof(plan));
            }

            if (operations == null)
            {
                throw new ArgumentNullException(nameof(operations));
            }

            var moved = 0;
            var trashed = 0;
            var errors = new List<string>();

            foreach (var action in plan.Actions)
            {
                if (action.Kind == CleanupActionKind.Move)
                {
                    var targetFolder = action.Target.Substring(0, action.Target.LastIndexOf('/'));
                    if (!operations.EnsureFolder(targetFolder))
                    {
                        errors.Add($"The folder '{targetFolder}' could not be created, so '{action.Source}' was not moved.");
                        continue;
                    }

                    var error = operations.Move(action.Source, action.Target);
                    if (string.IsNullOrEmpty(error))
                    {
                        moved++;
                    }
                    else
                    {
                        errors.Add($"'{action.Source}' could not be moved: {error}");
                    }

                    continue;
                }

                if (action.OnlyIfEmpty && !operations.IsFolderEmpty(action.Source))
                {
                    continue;
                }

                if (operations.MoveToTrash(action.Source))
                {
                    trashed++;
                }
                else
                {
                    errors.Add($"'{action.Source}' could not be moved to the Trash.");
                }
            }

            return new TemplateCleanupResult(moved, trashed, errors);
        }
    }

    internal sealed class UnityAssetCatalog : IAssetCatalog
    {
        public bool Exists(string assetPath)
        {
            var absolute = ToAbsolute(assetPath);
            return File.Exists(absolute) || Directory.Exists(absolute);
        }

        public IReadOnlyList<string> GetChildren(string folderPath)
        {
            var result = new List<string>();
            var absolute = ToAbsolute(folderPath);
            if (!Directory.Exists(absolute))
            {
                return result;
            }

            foreach (var entry in Directory.GetFileSystemEntries(absolute))
            {
                var name = Path.GetFileName(entry);

                // Unity ignores meta files, hidden entries and names ending with '~'.
                if (name.EndsWith(".meta", StringComparison.OrdinalIgnoreCase)
                    || name.StartsWith(".", StringComparison.Ordinal)
                    || name.EndsWith("~", StringComparison.Ordinal))
                {
                    continue;
                }

                result.Add(folderPath + "/" + name);
            }

            result.Sort(StringComparer.Ordinal);
            return result;
        }

        private static string ToAbsolute(string assetPath)
        {
            var projectRoot = Directory.GetParent(UnityEngine.Application.dataPath).FullName;
            return Path.Combine(projectRoot, assetPath);
        }
    }

    internal sealed class UnityAssetOperations : IAssetOperations
    {
        private readonly UnityAssetCatalog _catalog = new UnityAssetCatalog();

        public bool EnsureFolder(string assetPath)
        {
            const string prefix = "Assets/";
            var relative = assetPath.StartsWith(prefix, StringComparison.Ordinal)
                ? assetPath.Substring(prefix.Length)
                : assetPath;
            return UnityProjectFolders.Ensure(relative);
        }

        public string Move(string source, string target) => AssetDatabase.MoveAsset(source, target);

        public bool MoveToTrash(string assetPath) => AssetDatabase.MoveAssetToTrash(assetPath);

        public bool IsFolderEmpty(string folderPath) => _catalog.GetChildren(folderPath).Count == 0;
    }
}
