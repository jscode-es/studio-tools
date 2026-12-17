using System.Collections.Generic;
using System.IO;
using UnityEditor;

namespace Studio.Editor.Modules.AssetValidator
{
    /// <summary>Reads the open Unity project for the validator.</summary>
    internal sealed class UnityAssetSource : IAssetSource
    {
        private const long MaxTextFileBytes = 100L * 1024 * 1024;

        private readonly string _projectRoot = Directory.GetParent(UnityEngine.Application.dataPath).FullName;

        public ValidatorAsset Read(string assetPath)
        {
            var extension = Path.GetExtension(assetPath).ToLowerInvariant();
            var kind = AssetKinds.FromExtension(extension);
            var asset = new ValidatorAsset(assetPath, Path.GetFileNameWithoutExtension(assetPath), extension, kind);

            if (kind == AssetKind.Texture)
            {
                var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer != null)
                {
                    var exempt = importer.textureType == TextureImporterType.Sprite
                                 || importer.textureType == TextureImporterType.GUI
                                 || importer.textureType == TextureImporterType.Cursor;
                    asset.Texture = new TextureData(
                        importer.maxTextureSize,
                        importer.textureCompression == TextureImporterCompression.Uncompressed,
                        exempt,
                        importer.isReadable);
                }
            }
            else if (kind == AssetKind.Model)
            {
                var importer = AssetImporter.GetAtPath(assetPath) as ModelImporter;
                if (importer != null)
                {
                    asset.Model = new ModelData(importer.isReadable);
                }
            }

            if (kind == AssetKind.Texture || kind == AssetKind.Model || kind == AssetKind.Audio)
            {
                asset.Import = UnityImportSettings.Read(assetPath, kind);
            }

            return asset;
        }

        public string ReadText(string assetPath)
        {
            var file = new FileInfo(Path.Combine(_projectRoot, assetPath));
            if (!file.Exists || file.Length > MaxTextFileBytes)
            {
                return null;
            }

            var text = File.ReadAllText(file.FullName);
            return text.StartsWith("%YAML", System.StringComparison.Ordinal) ? text : null;
        }

        public bool GuidExists(string guid)
        {
            return !string.IsNullOrEmpty(AssetDatabase.GUIDToAssetPath(guid));
        }

        public bool IsUnityPackageAsset(string guid)
        {
            return AssetDatabase.GUIDToAssetPath(guid).StartsWith("Packages/com.unity.", System.StringComparison.Ordinal);
        }
    }

    /// <summary>Applies fixes through the AssetDatabase and the asset importers.</summary>
    internal sealed class UnityAssetFixOperations : IAssetFixOperations
    {
        public string Rename(string assetPath, string newName)
        {
            return AssetDatabase.RenameAsset(assetPath, newName);
        }

        public bool SetTextureMaxSize(string assetPath, int size)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                return false;
            }

            importer.maxTextureSize = size;
            importer.SaveAndReimport();
            return true;
        }

        public bool SetImportSettings(string assetPath, IReadOnlyList<KeyValuePair<ImportSetting, int>> settings)
        {
            return UnityImportSettings.Apply(assetPath, settings);
        }

        public bool SetTextureCompressed(string assetPath)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                return false;
            }

            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.SaveAndReimport();
            return true;
        }
    }
}
