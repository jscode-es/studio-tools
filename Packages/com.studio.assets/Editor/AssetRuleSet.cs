using System;
using System.Collections.Generic;
using System.Text;

namespace Studio.Editor.Modules.AssetValidator
{
    /// <summary>The validation rules. Pure functions over plain data, so they are covered by unit tests.</summary>
    public static class AssetRuleSet
    {
        public const string RuleNamingPrefix = "naming.prefix";
        public const string RuleNamingCharacters = "naming.characters";
        public const string RuleTextureMaxSize = "texture.max-size";
        public const string RuleTextureUncompressed = "texture.uncompressed";
        public const string RuleTextureReadWrite = "texture.read-write";
        public const string RuleModelReadWrite = "model.read-write";
        public const string RuleRootFolder = "layout.root-folder";
        public const string RuleMissingReference = "reference.missing-asset";
        public const string RuleMissingScript = "reference.missing-script";
        public const string RuleValidatorError = "validator.error";

        /// <summary>Runs the naming and import-setting rules on one asset.</summary>
        public static void Evaluate(ValidatorAsset asset, AssetValidatorRules rules, List<AssetIssue> issues)
        {
            EvaluateNaming(asset, rules, issues);

            if (asset.Kind == AssetKind.Texture && asset.Texture != null)
            {
                EvaluateTexture(asset, rules, issues);
            }

            if (asset.Kind == AssetKind.Model && asset.Model != null && rules.FlagReadWriteEnabled && asset.Model.IsReadable
                && !ImportTemplateRules.IsRequiredByTemplate(rules, asset.Path, asset.Kind, ImportSetting.ModelReadable))
            {
                issues.Add(new AssetIssue(
                    asset.Path,
                    RuleModelReadWrite,
                    IssueSeverity.Warning,
                    "Read/Write is enabled, which keeps a second copy of the mesh in memory. Disable it unless scripts read the mesh."));
            }

            ImportTemplateRules.Evaluate(asset, rules, issues);
        }

        /// <summary>Flags the entries of the Assets root that are not one of the allowed folders.</summary>
        public static void EvaluateRootEntries(IEnumerable<string> rootEntryNames, AssetValidatorRules rules, List<AssetIssue> issues)
        {
            foreach (var name in rootEntryNames)
            {
                if (!rules.IsAllowedRoot(name))
                {
                    issues.Add(new AssetIssue(
                        "Assets/" + name,
                        RuleRootFolder,
                        IssueSeverity.Info,
                        "Lives in the Assets root, outside the project's standard folders. Move it into _Project or ThirdParty."));
                }
            }
        }

        /// <summary>Turns a reference scan into issues.</summary>
        public static void AddReferenceIssues(string assetPath, ReferenceScanResult scan, List<AssetIssue> issues)
        {
            if (scan.MissingGuids.Count > 0)
            {
                var shown = new StringBuilder();
                for (var i = 0; i < scan.MissingGuids.Count && i < 3; i++)
                {
                    shown.Append(i == 0 ? string.Empty : ", ").Append(scan.MissingGuids[i]);
                }

                var more = scan.MissingGuids.Count > 3 ? $" and {scan.MissingGuids.Count - 3} more" : string.Empty;
                issues.Add(new AssetIssue(
                    assetPath,
                    RuleMissingReference,
                    IssueSeverity.Error,
                    $"References {scan.MissingGuids.Count} asset(s) that no longer exist (GUID {shown}{more})."));
            }

            if (scan.MissingScriptCount > 0)
            {
                issues.Add(new AssetIssue(
                    assetPath,
                    RuleMissingScript,
                    IssueSeverity.Error,
                    $"Has {scan.MissingScriptCount} component(s) whose script is missing."));
            }
        }

        /// <summary>Replaces every character that is not a letter, a digit or '_' with '_' and collapses repeats.</summary>
        public static string SanitizeName(string name)
        {
            var builder = new StringBuilder(name.Length);
            foreach (var character in name)
            {
                builder.Append(IsSafeCharacter(character) ? character : '_');
            }

            var sanitized = CollapseUnderscores(builder.ToString()).Trim('_');
            return sanitized.Length == 0 ? "Asset" : sanitized;
        }

        /// <summary>The name an asset should have to satisfy the naming rules.</summary>
        public static string SuggestName(string name, AssetKind kind, AssetValidatorRules rules)
        {
            var suggested = rules.RequireSafeNames ? SanitizeName(name) : name;

            if (rules.TryGetPrefix(kind, out var prefix))
            {
                // "t_brick" becomes "T_brick" instead of "T_t_brick".
                if (suggested.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    suggested = prefix + suggested.Substring(prefix.Length);
                }
                else
                {
                    suggested = prefix + suggested;
                }
            }

            return suggested;
        }

        /// <summary>Largest valid texture Max Size that does not exceed the limit.</summary>
        public static int ClampTextureSize(int limit)
        {
            var size = AssetValidatorRules.MinTextureSize;
            while (size * 2 <= limit && size * 2 <= AssetValidatorRules.MaxTextureSizeLimit)
            {
                size *= 2;
            }

            return size;
        }

        private static void EvaluateNaming(ValidatorAsset asset, AssetValidatorRules rules, List<AssetIssue> issues)
        {
            if (asset.Kind == AssetKind.Other)
            {
                return;
            }

            var suggested = SuggestName(asset.Name, asset.Kind, rules);
            var fix = suggested != asset.Name ? AssetFix.Rename(suggested) : null;

            if (rules.RequireSafeNames && !IsSafeName(asset.Name))
            {
                issues.Add(new AssetIssue(
                    asset.Path,
                    RuleNamingCharacters,
                    IssueSeverity.Warning,
                    "The name has characters other than letters, digits and '_'.",
                    fix));
            }

            if (rules.TryGetPrefix(asset.Kind, out var prefix) && !asset.Name.StartsWith(prefix, StringComparison.Ordinal))
            {
                issues.Add(new AssetIssue(
                    asset.Path,
                    RuleNamingPrefix,
                    IssueSeverity.Warning,
                    $"{asset.Kind} assets should start with '{prefix}'.",
                    fix));
            }
        }

        private static void EvaluateTexture(ValidatorAsset asset, AssetValidatorRules rules, List<AssetIssue> issues)
        {
            var texture = asset.Texture;

            if (rules.MaxTextureSize > 0 && texture.MaxSize > rules.MaxTextureSize
                && !ImportTemplateRules.IsRequiredByTemplate(rules, asset.Path, asset.Kind, ImportSetting.TextureMaxSize))
            {
                issues.Add(new AssetIssue(
                    asset.Path,
                    RuleTextureMaxSize,
                    IssueSeverity.Warning,
                    $"Max Size is {texture.MaxSize}, above the limit of {rules.MaxTextureSize}.",
                    AssetFix.TextureMaxSize(ClampTextureSize(rules.MaxTextureSize))));
            }

            if (rules.FlagUncompressedTextures && texture.CompressionOff && !texture.CompressionExempt
                && !ImportTemplateRules.IsRequiredByTemplate(rules, asset.Path, asset.Kind, ImportSetting.TextureCompression))
            {
                issues.Add(new AssetIssue(
                    asset.Path,
                    RuleTextureUncompressed,
                    IssueSeverity.Warning,
                    "Compression is off, so the texture takes much more memory than needed.",
                    AssetFix.TextureCompressed()));
            }

            if (rules.FlagReadWriteEnabled && texture.IsReadable
                && !ImportTemplateRules.IsRequiredByTemplate(rules, asset.Path, asset.Kind, ImportSetting.TextureReadable))
            {
                issues.Add(new AssetIssue(
                    asset.Path,
                    RuleTextureReadWrite,
                    IssueSeverity.Warning,
                    "Read/Write is enabled, which keeps a second copy of the texture in memory. Disable it unless scripts read the pixels."));
            }
        }

        private static bool IsSafeName(string name)
        {
            foreach (var character in name)
            {
                if (!IsSafeCharacter(character))
                {
                    return false;
                }
            }

            return name.Length > 0;
        }

        private static bool IsSafeCharacter(char character)
        {
            return (character >= 'a' && character <= 'z')
                   || (character >= 'A' && character <= 'Z')
                   || (character >= '0' && character <= '9')
                   || character == '_';
        }

        private static string CollapseUnderscores(string text)
        {
            var builder = new StringBuilder(text.Length);
            var previousWasUnderscore = false;
            foreach (var character in text)
            {
                if (character == '_')
                {
                    if (previousWasUnderscore)
                    {
                        continue;
                    }

                    previousWasUnderscore = true;
                }
                else
                {
                    previousWasUnderscore = false;
                }

                builder.Append(character);
            }

            return builder.ToString();
        }
    }
}
