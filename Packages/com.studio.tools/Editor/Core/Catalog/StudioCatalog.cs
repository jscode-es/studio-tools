using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Studio.Editor.Core
{
    /// <summary>
    /// The list of Studio modules that can be installed, read from <c>catalog/modules.json</c>.
    /// Each module is a UPM package inside the repository, installed through a Git URL with
    /// <c>?path=</c> and pinned to a tag named <c>{packageName}-v{version}</c>.
    /// </summary>
    public sealed class StudioCatalog
    {
        public const int SupportedSchemaVersion = 1;

        private static readonly Regex s_packageNamePattern = new Regex("^[a-z0-9][a-z0-9._-]*$", RegexOptions.Compiled);

        private readonly List<StudioCatalogEntry> _entries;
        private readonly List<string> _warnings;

        private StudioCatalog(string repository, List<StudioCatalogEntry> entries, List<string> warnings)
        {
            Repository = repository;
            _entries = entries;
            _warnings = warnings;
        }

        /// <summary>HTTPS URL of the Git repository that hosts the module packages.</summary>
        public string Repository { get; }

        public IReadOnlyList<StudioCatalogEntry> Entries => _entries;

        /// <summary>Entries that were skipped because they are invalid.</summary>
        public IReadOnlyList<string> Warnings => _warnings;

        public static string GetTagName(string packageName, StudioVersion version) => $"{packageName}-v{version}";

        public static bool TryParse(string json, out StudioCatalog catalog, out string error)
        {
            catalog = null;

            if (string.IsNullOrWhiteSpace(json))
            {
                error = "The catalog is empty.";
                return false;
            }

            StudioCatalogData data;
            try
            {
                data = JsonUtility.FromJson<StudioCatalogData>(json);
            }
            catch (ArgumentException exception)
            {
                error = $"The catalog is not valid JSON: {exception.Message}";
                return false;
            }

            if (data == null)
            {
                error = "The catalog could not be read.";
                return false;
            }

            if (data.schemaVersion != SupportedSchemaVersion)
            {
                error = $"Catalog schema version {data.schemaVersion} is not supported (expected {SupportedSchemaVersion}). " +
                        "Update the Studio package.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(data.repository)
                || !data.repository.StartsWith("https://", StringComparison.Ordinal)
                || data.repository.IndexOfAny(new[] { '?', '#', ' ' }) >= 0)
            {
                error = "The catalog 'repository' must be a plain https:// URL.";
                return false;
            }

            var entries = new List<StudioCatalogEntry>();
            var warnings = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);

            if (data.modules != null)
            {
                for (var i = 0; i < data.modules.Length; i++)
                {
                    if (TryCreateEntry(data.modules[i], i, seen, out var entry, out var warning))
                    {
                        entries.Add(entry);
                    }
                    else
                    {
                        warnings.Add(warning);
                    }
                }
            }

            catalog = new StudioCatalog(data.repository, entries, warnings);
            error = null;
            return true;
        }

        public StudioCatalogEntry Find(string packageName)
        {
            for (var i = 0; i < _entries.Count; i++)
            {
                if (string.Equals(_entries[i].PackageName, packageName, StringComparison.Ordinal))
                {
                    return _entries[i];
                }
            }

            return null;
        }

        /// <summary>Git URL that Unity's Package Manager can install for the entry, pinned to its tag.</summary>
        public string GetInstallUrl(StudioCatalogEntry entry)
        {
            if (entry == null)
            {
                throw new ArgumentNullException(nameof(entry));
            }

            return GetInstallUrl(entry, entry.Version);
        }

        /// <summary>Git URL for a specific version of the entry (it must have a published tag).</summary>
        public string GetInstallUrl(StudioCatalogEntry entry, StudioVersion version)
        {
            if (entry == null)
            {
                throw new ArgumentNullException(nameof(entry));
            }

            return $"{Repository}?path=/{entry.Path}#{GetTagName(entry.PackageName, version)}";
        }

        /// <summary>
        /// Reads the output of <c>git ls-remote --tags</c> (<c>&lt;sha&gt;\trefs/tags/&lt;name&gt;</c>, annotated tags
        /// also appear once with a <c>^{}</c> suffix) and returns the tag names.
        /// </summary>
        public static HashSet<string> ParseTagList(string lsRemoteOutput)
        {
            var tags = new HashSet<string>(StringComparer.Ordinal);
            if (string.IsNullOrEmpty(lsRemoteOutput))
            {
                return tags;
            }

            const string prefix = "refs/tags/";
            var lines = lsRemoteOutput.Split('\n');
            for (var i = 0; i < lines.Length; i++)
            {
                var tab = lines[i].IndexOf('\t');
                if (tab < 0)
                {
                    continue;
                }

                var reference = lines[i].Substring(tab + 1).Trim();
                if (!reference.StartsWith(prefix, StringComparison.Ordinal))
                {
                    continue;
                }

                var name = reference.Substring(prefix.Length);
                if (name.EndsWith("^{}", StringComparison.Ordinal))
                {
                    name = name.Substring(0, name.Length - 3);
                }

                if (name.Length > 0)
                {
                    tags.Add(name);
                }
            }

            return tags;
        }

        /// <summary>
        /// Finds the newest version of a package, not newer than <paramref name="latest"/>, whose tag
        /// <c>{packageName}-v{version}</c> exists in <paramref name="publishedTags"/>. Installing a version without its
        /// tag always fails in the Package Manager, so the Module Manager only offers versions found here.
        /// </summary>
        public static bool TryGetPublishedVersion(
            string packageName,
            StudioVersion latest,
            IEnumerable<string> publishedTags,
            out StudioVersion version)
        {
            version = default;
            if (string.IsNullOrEmpty(packageName) || publishedTags == null)
            {
                return false;
            }

            var prefix = packageName + "-v";
            var found = false;
            foreach (var tag in publishedTags)
            {
                if (tag == null
                    || !tag.StartsWith(prefix, StringComparison.Ordinal)
                    || !StudioVersion.TryParse(tag.Substring(prefix.Length), out var candidate)
                    || candidate > latest)
                {
                    continue;
                }

                if (!found || candidate > version)
                {
                    version = candidate;
                    found = true;
                }
            }

            return found;
        }

        private static bool TryCreateEntry(
            StudioCatalogEntryData data,
            int index,
            HashSet<string> seen,
            out StudioCatalogEntry entry,
            out string warning)
        {
            entry = null;

            if (data == null || string.IsNullOrEmpty(data.packageName) || !s_packageNamePattern.IsMatch(data.packageName))
            {
                warning = $"Entry #{index}: 'packageName' is missing or invalid.";
                return false;
            }

            if (!seen.Add(data.packageName))
            {
                warning = $"Entry '{data.packageName}': duplicated package name.";
                return false;
            }

            if (!StudioVersion.TryParse(data.version, out var version))
            {
                warning = $"Entry '{data.packageName}': version '{data.version}' is not a valid SemVer.";
                return false;
            }

            if (!Enum.TryParse(data.category, false, out StudioCategory category)
                || !Enum.IsDefined(typeof(StudioCategory), category))
            {
                warning = $"Entry '{data.packageName}': unknown category '{data.category}'.";
                return false;
            }

            StudioVersion? minCore = null;
            if (!string.IsNullOrEmpty(data.minCoreVersion))
            {
                if (!StudioVersion.TryParse(data.minCoreVersion, out var parsedMin))
                {
                    warning = $"Entry '{data.packageName}': minCoreVersion '{data.minCoreVersion}' is not a valid SemVer.";
                    return false;
                }

                minCore = parsedMin;
            }

            var path = string.IsNullOrEmpty(data.path) ? "Packages/" + data.packageName : data.path;
            if (!IsSafeRelativePath(path))
            {
                warning = $"Entry '{data.packageName}': path '{path}' is not a safe relative path.";
                return false;
            }

            var displayName = string.IsNullOrWhiteSpace(data.displayName) ? data.packageName : data.displayName;
            entry = new StudioCatalogEntry(data.packageName, displayName, data.description ?? string.Empty, category, version, path, minCore);
            warning = null;
            return true;
        }

        private static bool IsSafeRelativePath(string path)
        {
            if (path.StartsWith("/", StringComparison.Ordinal) || path.Contains("..") || path.Contains("\\"))
            {
                return false;
            }

            return path.IndexOfAny(new[] { '?', '#', ' ' }) < 0;
        }

        // JsonUtility only maps public fields of [Serializable] types, hence the lower-case names.
        [Serializable]
        internal sealed class StudioCatalogData
        {
            public int schemaVersion;
            public string repository;
            public StudioCatalogEntryData[] modules;
        }

        [Serializable]
        internal sealed class StudioCatalogEntryData
        {
            public string packageName;
            public string displayName;
            public string description;
            public string category;
            public string version;
            public string path;
            public string minCoreVersion;
        }
    }
}
