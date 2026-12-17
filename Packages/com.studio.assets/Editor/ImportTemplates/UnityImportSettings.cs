using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Studio.Editor.Modules.AssetValidator
{
    /// <summary>
    /// Reads and writes the import settings that import templates can require. The lists below hold the Unity values
    /// in the same order as <see cref="ImportSettingInfo.Choices"/>, so a number in a template is an index into them.
    /// </summary>
    public static class UnityImportSettings
    {
        private static readonly TextureImporterType[] s_textureTypes =
        {
            TextureImporterType.Default,
            TextureImporterType.NormalMap,
            TextureImporterType.Sprite,
            TextureImporterType.SingleChannel,
        };

        private static readonly TextureImporterCompression[] s_textureCompression =
        {
            TextureImporterCompression.Uncompressed,
            TextureImporterCompression.CompressedLQ,
            TextureImporterCompression.Compressed,
            TextureImporterCompression.CompressedHQ,
        };

        private static readonly FilterMode[] s_filterModes =
        {
            FilterMode.Point,
            FilterMode.Bilinear,
            FilterMode.Trilinear,
        };

        private static readonly ModelImporterMeshCompression[] s_meshCompression =
        {
            ModelImporterMeshCompression.Off,
            ModelImporterMeshCompression.Low,
            ModelImporterMeshCompression.Medium,
            ModelImporterMeshCompression.High,
        };

        private static readonly AudioClipLoadType[] s_loadTypes =
        {
            AudioClipLoadType.DecompressOnLoad,
            AudioClipLoadType.CompressedInMemory,
            AudioClipLoadType.Streaming,
        };

        private static readonly AudioCompressionFormat[] s_audioFormats =
        {
            AudioCompressionFormat.PCM,
            AudioCompressionFormat.Vorbis,
            AudioCompressionFormat.ADPCM,
        };

        /// <summary>How many Unity values each choice list holds. A test compares it with the names, so the two lists cannot drift apart.</summary>
        public static int UnityValueCount(ImportSetting setting)
        {
            switch (setting)
            {
                case ImportSetting.TextureType: return s_textureTypes.Length;
                case ImportSetting.TextureCompression: return s_textureCompression.Length;
                case ImportSetting.TextureFilter: return s_filterModes.Length;
                case ImportSetting.ModelMeshCompression: return s_meshCompression.Length;
                case ImportSetting.AudioLoadType: return s_loadTypes.Length;
                case ImportSetting.AudioCompressionFormat: return s_audioFormats.Length;
                default: return -1;
            }
        }

        /// <summary>The settings of the asset, or null when it has no importer of a supported kind. A value Unity has but the templates do not name is left out.</summary>
        public static ImportSnapshot Read(string assetPath, AssetKind kind)
        {
            var importer = AssetImporter.GetAtPath(assetPath);
            if (importer == null)
            {
                return null;
            }

            var snapshot = new ImportSnapshot();
            switch (kind)
            {
                case AssetKind.Texture when importer is TextureImporter texture:
                    SetIndex(snapshot, ImportSetting.TextureType, s_textureTypes, texture.textureType);
                    snapshot.Set(ImportSetting.TextureMipmaps, texture.mipmapEnabled);
                    snapshot.Set(ImportSetting.TextureSrgb, texture.sRGBTexture);
                    snapshot.Set(ImportSetting.TextureReadable, texture.isReadable);
                    snapshot.Set(ImportSetting.TextureMaxSize, texture.maxTextureSize);
                    SetIndex(snapshot, ImportSetting.TextureCompression, s_textureCompression, texture.textureCompression);
                    SetIndex(snapshot, ImportSetting.TextureFilter, s_filterModes, texture.filterMode);
                    return snapshot;

                case AssetKind.Model when importer is ModelImporter model:
                    snapshot.Set(ImportSetting.ModelReadable, model.isReadable);
                    SetIndex(snapshot, ImportSetting.ModelMeshCompression, s_meshCompression, model.meshCompression);
                    snapshot.Set(ImportSetting.ModelAddCollider, model.addCollider);
                    snapshot.Set(ImportSetting.ModelImportCameras, model.importCameras);
                    snapshot.Set(ImportSetting.ModelImportLights, model.importLights);
                    return snapshot;

                case AssetKind.Audio when importer is AudioImporter audio:
                    snapshot.Set(ImportSetting.AudioForceToMono, audio.forceToMono);
                    var sample = audio.defaultSampleSettings;
                    SetIndex(snapshot, ImportSetting.AudioLoadType, s_loadTypes, sample.loadType);
                    SetIndex(snapshot, ImportSetting.AudioCompressionFormat, s_audioFormats, sample.compressionFormat);
                    return snapshot;

                default:
                    return null;
            }
        }

        /// <summary>Applies the settings and imports the asset once. False when the asset has no matching importer or a value is not valid.</summary>
        public static bool Apply(string assetPath, IReadOnlyList<KeyValuePair<ImportSetting, int>> settings)
        {
            var importer = AssetImporter.GetAtPath(assetPath);
            if (importer == null)
            {
                return false;
            }

            var allApplied = true;
            var changed = false;
            var audioSample = importer is AudioImporter audioImporter ? audioImporter.defaultSampleSettings : default;

            foreach (var pair in settings)
            {
                if (!ImportSettingInfo.IsValid(pair.Key, pair.Value))
                {
                    allApplied = false;
                    continue;
                }

                var applied = false;
                if (importer is TextureImporter texture && ImportSettingInfo.KindOf(pair.Key) == AssetKind.Texture)
                {
                    applied = ApplyTexture(texture, pair.Key, pair.Value);
                }
                else if (importer is ModelImporter model && ImportSettingInfo.KindOf(pair.Key) == AssetKind.Model)
                {
                    applied = ApplyModel(model, pair.Key, pair.Value);
                }
                else if (importer is AudioImporter audio && ImportSettingInfo.KindOf(pair.Key) == AssetKind.Audio)
                {
                    applied = ApplyAudio(audio, ref audioSample, pair.Key, pair.Value);
                }

                changed |= applied;
                allApplied &= applied;
            }

            if (changed)
            {
                if (importer is AudioImporter target)
                {
                    target.defaultSampleSettings = audioSample;
                }

                importer.SaveAndReimport();
            }

            return allApplied;
        }

        private static bool ApplyTexture(TextureImporter importer, ImportSetting setting, int value)
        {
            switch (setting)
            {
                case ImportSetting.TextureType: importer.textureType = s_textureTypes[value]; return true;
                case ImportSetting.TextureMipmaps: importer.mipmapEnabled = value != 0; return true;
                case ImportSetting.TextureSrgb: importer.sRGBTexture = value != 0; return true;
                case ImportSetting.TextureReadable: importer.isReadable = value != 0; return true;
                case ImportSetting.TextureMaxSize: importer.maxTextureSize = value; return true;
                case ImportSetting.TextureCompression: importer.textureCompression = s_textureCompression[value]; return true;
                case ImportSetting.TextureFilter: importer.filterMode = s_filterModes[value]; return true;
                default: return false;
            }
        }

        private static bool ApplyModel(ModelImporter importer, ImportSetting setting, int value)
        {
            switch (setting)
            {
                case ImportSetting.ModelReadable: importer.isReadable = value != 0; return true;
                case ImportSetting.ModelMeshCompression: importer.meshCompression = s_meshCompression[value]; return true;
                case ImportSetting.ModelAddCollider: importer.addCollider = value != 0; return true;
                case ImportSetting.ModelImportCameras: importer.importCameras = value != 0; return true;
                case ImportSetting.ModelImportLights: importer.importLights = value != 0; return true;
                default: return false;
            }
        }

        private static bool ApplyAudio(AudioImporter importer, ref AudioImporterSampleSettings sample, ImportSetting setting, int value)
        {
            switch (setting)
            {
                case ImportSetting.AudioForceToMono: importer.forceToMono = value != 0; return true;
                case ImportSetting.AudioLoadType: sample.loadType = s_loadTypes[value]; return true;
                case ImportSetting.AudioCompressionFormat: sample.compressionFormat = s_audioFormats[value]; return true;
                default: return false;
            }
        }

        private static void SetIndex<T>(ImportSnapshot snapshot, ImportSetting setting, T[] values, T current)
        {
            var index = Array.IndexOf(values, current);
            if (index >= 0)
            {
                snapshot.Set(setting, index);
            }
        }
    }
}
