using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Studio.Editor.Modules.AssetValidator
{
    /// <summary>
    /// Per-project settings of the Asset Validator, stored in <c>ProjectSettings/StudioAssetValidator.asset</c>
    /// so they are versioned with the project and shared by the whole team.
    /// </summary>
    [FilePath("ProjectSettings/StudioAssetValidator.asset", FilePathAttribute.Location.ProjectFolder)]
    public sealed class AssetValidatorSettings : ScriptableSingleton<AssetValidatorSettings>
    {
        [Serializable]
        public struct NamingRule
        {
            public AssetKind Kind;
            public string Prefix;
        }

        [Tooltip("Required name prefix per kind of asset, for example T_ for textures.")]
        [SerializeField]
        private List<NamingRule> _namingRules = new List<NamingRule>
        {
            new NamingRule { Kind = AssetKind.Texture, Prefix = "T_" },
            new NamingRule { Kind = AssetKind.Material, Prefix = "M_" },
            new NamingRule { Kind = AssetKind.Model, Prefix = "SM_" },
        };

        [Tooltip("Names may only contain letters, digits and underscores.")]
        [SerializeField]
        private bool _requireSafeNames = true;

        [Tooltip("Largest Max Size accepted in a texture's import settings. 0 disables the check.")]
        [SerializeField]
        private int _maxTextureSize = 4096;

        [Tooltip("Flag textures whose compression is off (sprites and UI are exempt).")]
        [SerializeField]
        private bool _flagUncompressedTextures = true;

        [Tooltip("Flag textures and models with Read/Write enabled.")]
        [SerializeField]
        private bool _flagReadWriteEnabled = true;

        [Tooltip("Folders allowed directly under Assets. Anything else in the root is reported.")]
        [SerializeField]
        private List<string> _allowedRootFolders = new List<string>
        {
            "_Project", "ThirdParty", "Plugins", "StreamingAssets", "Editor Default Resources", "Gizmos",
        };

        [Tooltip("Folders skipped by the naming and import checks, for example third-party content. Broken references are still reported.")]
        [SerializeField]
        private List<string> _ignoredFolders = new List<string> { "Assets/ThirdParty" };

        /// <summary>Immutable copy of the current settings for the validator.</summary>
        [Tooltip("Import settings that every asset of one kind under a folder must have, for example sprites without mip maps. The most specific folder wins, and a setting a template requires replaces the general rule for it.")]
        [SerializeField]
        private List<ImportTemplate> _importTemplates = new List<ImportTemplate>();

        public IReadOnlyList<ImportTemplate> ImportTemplates => _importTemplates;

        /// <summary>Adds the example templates that are not there yet (same name). Returns how many were added.</summary>
        public int AddExampleTemplates()
        {
            var added = 0;
            foreach (var example in ImportTemplateRules.Examples())
            {
                if (!_importTemplates.Exists(template => template != null && template.Name == example.Name))
                {
                    _importTemplates.Add(example);
                    added++;
                }
            }

            return added;
        }

        public AssetValidatorRules ToRules()
        {
            var prefixes = new List<KeyValuePair<AssetKind, string>>();
            foreach (var rule in _namingRules)
            {
                prefixes.Add(new KeyValuePair<AssetKind, string>(rule.Kind, rule.Prefix));
            }

            return new AssetValidatorRules(
                prefixes,
                _requireSafeNames,
                _maxTextureSize,
                _flagUncompressedTextures,
                _flagReadWriteEnabled,
                _allowedRootFolders,
                _ignoredFolders,
                _importTemplates);
        }

        public void SaveSettings()
        {
            Save(true);
        }
    }
}
