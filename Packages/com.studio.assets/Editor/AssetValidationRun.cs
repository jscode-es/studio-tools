using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace Studio.Editor.Modules.AssetValidator
{
    /// <summary>Everything the validator needs to read from the project. Implemented over the AssetDatabase and by fakes in tests.</summary>
    public interface IAssetSource
    {
        /// <summary>Facts about the asset, or null when it cannot be read.</summary>
        ValidatorAsset Read(string assetPath);

        /// <summary>Text serialization of the asset, or null when it is not stored as text.</summary>
        string ReadText(string assetPath);

        bool GuidExists(string guid);

        /// <summary>True when the GUID is an asset of a Unity package (<c>Packages/com.unity.*</c>).</summary>
        bool IsUnityPackageAsset(string guid);
    }

    /// <summary>
    /// One validation of a list of assets. It is advanced in small slices with <see cref="Step"/> so the editor
    /// stays responsive on large projects.
    /// </summary>
    public sealed class AssetValidationRun
    {
        private readonly IReadOnlyList<string> _paths;
        private readonly AssetValidatorRules _rules;
        private readonly IAssetSource _source;
        private readonly List<AssetIssue> _issues = new List<AssetIssue>();
        private int _index;

        /// <param name="assetPaths">Assets to check.</param>
        /// <param name="rootEntryNames">Entries of the Assets root to check against the allowed folders, or null to skip that rule.</param>
        public AssetValidationRun(
            IReadOnlyList<string> assetPaths,
            IEnumerable<string> rootEntryNames,
            AssetValidatorRules rules,
            IAssetSource source)
        {
            _paths = assetPaths ?? throw new ArgumentNullException(nameof(assetPaths));
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
            _source = source ?? throw new ArgumentNullException(nameof(source));

            if (rootEntryNames != null)
            {
                AssetRuleSet.EvaluateRootEntries(rootEntryNames, rules, _issues);
            }
        }

        public int Total => _paths.Count;

        public int Processed => _index;

        public bool IsDone => _index >= _paths.Count;

        public float Progress => _paths.Count == 0 ? 1f : (float)_index / _paths.Count;

        public IReadOnlyList<AssetIssue> Issues => _issues;

        /// <summary>Processes assets until the time budget is used. At least one asset is processed per call.</summary>
        public void Step(double budgetMilliseconds)
        {
            var stopwatch = Stopwatch.StartNew();
            do
            {
                if (IsDone)
                {
                    break;
                }

                ProcessNext();
            }
            while (stopwatch.Elapsed.TotalMilliseconds < budgetMilliseconds);
        }

        /// <summary>Issues ordered by severity (errors first), then by path and rule.</summary>
        public List<AssetIssue> GetSortedIssues()
        {
            var sorted = new List<AssetIssue>(_issues);
            sorted.Sort((a, b) =>
            {
                var bySeverity = a.Severity.CompareTo(b.Severity);
                if (bySeverity != 0)
                {
                    return bySeverity;
                }

                var byPath = string.Compare(a.AssetPath, b.AssetPath, StringComparison.OrdinalIgnoreCase);
                return byPath != 0 ? byPath : string.CompareOrdinal(a.RuleId, b.RuleId);
            });
            return sorted;
        }

        private void ProcessNext()
        {
            var path = _paths[_index++];

            try
            {
                if (!_rules.IsIgnored(path))
                {
                    var asset = _source.Read(path);
                    if (asset != null)
                    {
                        AssetRuleSet.Evaluate(asset, _rules, _issues);
                    }
                }

                var dot = path.LastIndexOf('.');
                var extension = dot >= 0 ? path.Substring(dot) : string.Empty;
                if (ReferenceScanner.IsScannableExtension(extension))
                {
                    var text = _source.ReadText(path);
                    if (text != null)
                    {
                        AssetRuleSet.AddReferenceIssues(path, ReferenceScanner.Scan(text, _source.GuidExists, _source.IsUnityPackageAsset), _issues);
                    }
                }
            }
            catch (Exception exception)
            {
                _issues.Add(new AssetIssue(
                    path,
                    AssetRuleSet.RuleValidatorError,
                    IssueSeverity.Info,
                    "Could not be analyzed: " + exception.Message));
            }
        }
    }
}
