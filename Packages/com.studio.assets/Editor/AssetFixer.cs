using System;
using System.Collections.Generic;

namespace Studio.Editor.Modules.AssetValidator
{
    /// <summary>The changes a fix can make. Implemented over the AssetDatabase and by fakes in tests.</summary>
    public interface IAssetFixOperations
    {
        /// <summary>Renames an asset. Returns an empty string on success, otherwise the error message.</summary>
        string Rename(string assetPath, string newName);

        bool SetTextureMaxSize(string assetPath, int size);

        bool SetTextureCompressed(string assetPath);

        /// <summary>Sets several import settings of one asset and imports it once. All or nothing is not promised: false means at least one could not be applied.</summary>
        bool SetImportSettings(string assetPath, IReadOnlyList<KeyValuePair<ImportSetting, int>> settings);
    }

    public sealed class AssetFixResult
    {
        public AssetFixResult(int applied, IReadOnlyList<string> errors)
        {
            Applied = applied;
            Errors = errors;
        }

        public int Applied { get; }

        public IReadOnlyList<string> Errors { get; }
    }

    /// <summary>Applies the automatic fixes of a set of issues.</summary>
    public static class AssetFixer
    {
        /// <summary>
        /// Import-setting fixes run first and renames last, because a rename changes the path the other fixes use.
        /// Each asset is renamed at most once.
        /// </summary>
        public static AssetFixResult Apply(IEnumerable<AssetIssue> issues, IAssetFixOperations operations)
        {
            if (issues == null)
            {
                throw new ArgumentNullException(nameof(issues));
            }

            if (operations == null)
            {
                throw new ArgumentNullException(nameof(operations));
            }

            var applied = 0;
            var errors = new List<string>();
            var done = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var renames = new List<AssetIssue>();
            var importBatches = new List<KeyValuePair<string, List<KeyValuePair<ImportSetting, int>>>>();

            foreach (var issue in issues)
            {
                if (issue == null || !issue.IsFixable)
                {
                    continue;
                }

                if (issue.Fix.Kind == AssetFixKind.Rename)
                {
                    renames.Add(issue);
                    continue;
                }

                if (issue.Fix.Kind == AssetFixKind.SetImportSetting)
                {
                    if (done.Add(issue.AssetPath + "|import|" + issue.Fix.Setting))
                    {
                        AddToBatch(importBatches, issue.AssetPath, new KeyValuePair<ImportSetting, int>(issue.Fix.Setting, issue.Fix.Value));
                    }

                    continue;
                }

                if (!done.Add(issue.AssetPath + "|" + issue.Fix.Kind))
                {
                    continue;
                }

                var succeeded = issue.Fix.Kind == AssetFixKind.SetTextureMaxSize
                    ? operations.SetTextureMaxSize(issue.AssetPath, issue.Fix.Value)
                    : operations.SetTextureCompressed(issue.AssetPath);

                if (succeeded)
                {
                    applied++;
                }
                else
                {
                    errors.Add($"'{issue.AssetPath}': could not apply '{issue.Fix.Description}'.");
                }
            }

            foreach (var batch in importBatches)
            {
                if (operations.SetImportSettings(batch.Key, batch.Value))
                {
                    applied += batch.Value.Count;
                }
                else
                {
                    errors.Add($"'{batch.Key}': could not apply every required import setting.");
                }
            }

            foreach (var issue in renames)
            {
                if (!done.Add(issue.AssetPath + "|rename"))
                {
                    continue;
                }

                var error = operations.Rename(issue.AssetPath, issue.Fix.NewName);
                if (string.IsNullOrEmpty(error))
                {
                    applied++;
                }
                else
                {
                    errors.Add($"'{issue.AssetPath}': {error}");
                }
            }

            return new AssetFixResult(applied, errors);
        }

        private static void AddToBatch(List<KeyValuePair<string, List<KeyValuePair<ImportSetting, int>>>> batches, string assetPath, KeyValuePair<ImportSetting, int> setting)
        {
            foreach (var batch in batches)
            {
                if (string.Equals(batch.Key, assetPath, StringComparison.OrdinalIgnoreCase))
                {
                    batch.Value.Add(setting);
                    return;
                }
            }

            batches.Add(new KeyValuePair<string, List<KeyValuePair<ImportSetting, int>>>(
                assetPath,
                new List<KeyValuePair<ImportSetting, int>> { setting }));
        }
    }
}
