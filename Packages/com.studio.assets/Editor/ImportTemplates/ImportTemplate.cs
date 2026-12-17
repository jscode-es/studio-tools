using System;
using System.Collections.Generic;
using UnityEngine;

namespace Studio.Editor.Modules.AssetValidator
{
    /// <summary>One import setting a template requires, and the value it must have.</summary>
    [Serializable]
    public struct ImportExpectation
    {
        public ImportSetting Setting;

        public int Value;
    }

    /// <summary>
    /// The import settings that every asset of one kind under a folder must have, for example "textures under
    /// _Project/UI/Sprites are Sprites without mip maps". Saved with the Asset Validator settings.
    /// </summary>
    [Serializable]
    public sealed class ImportTemplate
    {
        [Tooltip("A name for the template, shown in the messages.")]
        public string Name = "New template";

        [Tooltip("The folder the template applies to, including its subfolders, for example Assets/_Project/UI/Sprites. The most specific folder wins.")]
        public string Folder = "Assets/_Project";

        [Tooltip("The kind of asset the template applies to: Texture, Model or Audio.")]
        public AssetKind Kind = AssetKind.Texture;

        [Tooltip("The settings the assets must have. A setting that does not belong to the kind of asset is ignored.")]
        public List<ImportExpectation> Expectations = new List<ImportExpectation>();

        public static string NormalizeFolder(string folder)
        {
            if (string.IsNullOrWhiteSpace(folder))
            {
                return string.Empty;
            }

            var normalized = folder.Trim().Replace('\\', '/').Trim('/');
            if (normalized.Length == 0)
            {
                return string.Empty;
            }

            return normalized.Equals("Assets", StringComparison.OrdinalIgnoreCase) || normalized.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase)
                ? normalized
                : "Assets/" + normalized;
        }

        public bool Covers(string assetPath, AssetKind kind)
        {
            if (kind != Kind || string.IsNullOrEmpty(assetPath))
            {
                return false;
            }

            var folder = NormalizeFolder(Folder);
            return folder.Length > 0 && assetPath.StartsWith(folder + "/", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>The value this template requires for the setting, when it requires one that applies and is valid.</summary>
        public bool TryGetExpected(ImportSetting setting, out int value)
        {
            value = 0;
            if (Expectations == null || ImportSettingInfo.KindOf(setting) != Kind)
            {
                return false;
            }

            // The last entry for a setting wins, so editing the list from the bottom behaves as people expect.
            for (var i = Expectations.Count - 1; i >= 0; i--)
            {
                if (Expectations[i].Setting == setting && ImportSettingInfo.IsValid(setting, Expectations[i].Value))
                {
                    value = Expectations[i].Value;
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>The current import settings of one asset, as numbers that match <see cref="ImportSettingInfo"/>.</summary>
    public sealed class ImportSnapshot
    {
        private readonly Dictionary<ImportSetting, int> _values = new Dictionary<ImportSetting, int>();

        public ImportSnapshot Set(ImportSetting setting, int value)
        {
            _values[setting] = value;
            return this;
        }

        public ImportSnapshot Set(ImportSetting setting, bool value) => Set(setting, value ? 1 : 0);

        public bool TryGet(ImportSetting setting, out int value) => _values.TryGetValue(setting, out value);

        public int Count => _values.Count;
    }
}
