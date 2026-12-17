using Studio.Runtime.Sound;
using UnityEditor;
using UnityEngine;

namespace Studio.Editor.Modules.SoundEvents
{
    /// <summary>Finds and creates the optional <see cref="StudioAudioSettings"/> asset of the project.</summary>
    internal static class AudioSettingsAsset
    {
        internal const string ResourcesFolder = "Assets/_Project/Resources";

        internal const string AssetPath = ResourcesFolder + "/" + StudioAudioSettings.ResourceName + ".asset";

        internal static StudioAudioSettings Find()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:" + nameof(StudioAudioSettings)))
            {
                var asset = AssetDatabase.LoadAssetAtPath<StudioAudioSettings>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null)
                {
                    return asset;
                }
            }

            return null;
        }

        internal static bool IsInResourcesFolder(string assetPath)
        {
            return assetPath != null && assetPath.Replace('\\', '/').Contains("/Resources/");
        }

        internal static StudioAudioSettings FindOrCreate()
        {
            var existing = Find();
            if (existing != null)
            {
                return existing;
            }

            EnsureFolder("Assets", "_Project");
            EnsureFolder("Assets/_Project", "Resources");

            var asset = ScriptableObject.CreateInstance<StudioAudioSettings>();
            AssetDatabase.CreateAsset(asset, AssetPath);
            AssetDatabase.SaveAssets();
            return asset;
        }

        private static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + name))
            {
                AssetDatabase.CreateFolder(parent, name);
            }
        }
    }
}
