using System;
using System.Collections.Generic;

namespace Studio.Editor.Modules.AssetValidator
{
    /// <summary>Immutable copy of the validator settings, so the rules can run (and be tested) without Unity.</summary>
    public sealed class AssetValidatorRules
    {
        public const int MinTextureSize = 32;
        public const int MaxTextureSizeLimit = 16384;

        private readonly Dictionary<AssetKind, string> _prefixes;
        private readonly HashSet<string> _allowedRoots;
        private readonly List<string> _ignoredFolders;
        private readonly List<ImportTemplate> _importTemplates;

        public AssetValidatorRules(
            IEnumerable<KeyValuePair<AssetKind, string>> namingPrefixes,
            bool requireSafeNames,
            int maxTextureSize,
            bool flagUncompressedTextures,
            bool flagReadWriteEnabled,
            IEnumerable<string> allowedRootFolders,
            IEnumerable<string> ignoredFolders,
            IEnumerable<ImportTemplate> importTemplates = null)
        {
            _prefixes = new Dictionary<AssetKind, string>();
            foreach (var pair in namingPrefixes ?? new KeyValuePair<AssetKind, string>[0])
            {
                if (pair.Key != AssetKind.Other && !string.IsNullOrEmpty(pair.Value))
                {
                    _prefixes[pair.Key] = pair.Value;
                }
            }

            RequireSafeNames = requireSafeNames;
            MaxTextureSize = maxTextureSize;
            FlagUncompressedTextures = flagUncompressedTextures;
            FlagReadWriteEnabled = flagReadWriteEnabled;

            _allowedRoots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var folder in allowedRootFolders ?? new string[0])
            {
                var name = NormalizeFolder(folder);
                if (name.Length > 0)
                {
                    _allowedRoots.Add(name.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase) ? name.Substring(7) : name);
                }
            }

            _importTemplates = new List<ImportTemplate>();
            foreach (var template in importTemplates ?? new ImportTemplate[0])
            {
                if (template != null)
                {
                    _importTemplates.Add(template);
                }
            }

            _ignoredFolders = new List<string>();
            foreach (var folder in ignoredFolders ?? new string[0])
            {
                var name = NormalizeFolder(folder);
                if (name.Length == 0)
                {
                    continue;
                }

                _ignoredFolders.Add(name.Equals("Assets", StringComparison.OrdinalIgnoreCase) || name.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase) ? name : "Assets/" + name);
            }
        }

        public bool RequireSafeNames { get; }

        /// <summary>Largest import Max Size accepted for textures. Zero or less disables the check.</summary>
        public int MaxTextureSize { get; }

        public bool FlagUncompressedTextures { get; }

        public bool FlagReadWriteEnabled { get; }

        /// <summary>Defaults used when a project has no settings of its own.</summary>
        public static AssetValidatorRules Default => new AssetValidatorRules(
            new[]
            {
                new KeyValuePair<AssetKind, string>(AssetKind.Texture, "T_"),
                new KeyValuePair<AssetKind, string>(AssetKind.Material, "M_"),
                new KeyValuePair<AssetKind, string>(AssetKind.Model, "SM_"),
            },
            true,
            4096,
            true,
            true,
            new[] { "_Project", "ThirdParty", "Plugins", "StreamingAssets", "Editor Default Resources", "Gizmos" },
            new[] { "Assets/ThirdParty" });

        public IReadOnlyList<ImportTemplate> ImportTemplates => _importTemplates;

        /// <summary>The import template that covers the asset (the most specific folder), or null.</summary>
        public ImportTemplate FindTemplate(string assetPath, AssetKind kind) => ImportTemplateRules.Find(_importTemplates, assetPath, kind);

        public bool TryGetPrefix(AssetKind kind, out string prefix) => _prefixes.TryGetValue(kind, out prefix);

        public bool IsAllowedRoot(string rootEntryName) => _allowedRoots.Contains(rootEntryName);

        /// <summary>True when the asset is inside a folder excluded from naming and import checks.</summary>
        public bool IsIgnored(string assetPath)
        {
            foreach (var folder in _ignoredFolders)
            {
                if (assetPath.Equals(folder, StringComparison.OrdinalIgnoreCase)
                    || assetPath.StartsWith(folder + "/", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static string NormalizeFolder(string folder)
        {
            return string.IsNullOrWhiteSpace(folder) ? string.Empty : folder.Trim().Replace('\\', '/').Trim('/');
        }
    }
}
