using Studio.Runtime.Save;
using UnityEditor;

namespace Studio.Editor.Modules.SaveSystem
{
    /// <summary>Finds and creates the Save System settings asset in the project.</summary>
    internal static class SaveSettingsAsset
    {
        internal const string ResourcesFolder = "Assets/_Project/Resources";

        internal const string AssetPath = ResourcesFolder + "/" + SaveSettings.ResourceName + ".asset";

        /// <summary>The settings asset, or null when the project has none.</summary>
        internal static SaveSettings Find()
        {
            var guids = AssetDatabase.FindAssets("t:" + nameof(SaveSettings));
            foreach (var guid in guids)
            {
                var asset = AssetDatabase.LoadAssetAtPath<SaveSettings>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null)
                {
                    return asset;
                }
            }

            return null;
        }

        /// <summary>True when the asset sits in a Resources folder, which is where the game loads it from.</summary>
        internal static bool IsInResourcesFolder(string assetPath)
        {
            return assetPath != null && assetPath.Replace('\\', '/').Contains("/Resources/");
        }

        /// <summary>Returns the existing asset, or creates it in <see cref="ResourcesFolder"/>.</summary>
        internal static SaveSettings FindOrCreate()
        {
            var existing = Find();
            if (existing != null)
            {
                return existing;
            }

            EnsureFolder("Assets", "_Project");
            EnsureFolder("Assets/_Project", "Resources");

            var asset = UnityEngine.ScriptableObject.CreateInstance<SaveSettings>();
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
