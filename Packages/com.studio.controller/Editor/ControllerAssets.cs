using System.IO;
using Studio.Runtime.Controller;
using UnityEditor;
using UnityEngine;

namespace Studio.Editor.Modules.PlayerControl
{
    /// <summary>Creates and finds the profile assets of the project.</summary>
    public static class ControllerAssets
    {
        public const string FolderPath = "Assets/_Project/Controller";

        /// <summary>Saves a new profile with the recommended values for a kind and returns it.</summary>
        public static ControllerProfile CreateProfile(PlayerKind kind)
        {
            EnsureFolder(FolderPath);
            var path = AssetDatabase.GenerateUniqueAssetPath($"{FolderPath}/{kind}Profile.asset");
            var profile = ControllerProfile.CreateDefault(kind);
            AssetDatabase.CreateAsset(profile, path);
            AssetDatabase.SaveAssets();
            return profile;
        }

        /// <summary>The first profile of a kind in the project, or null when there is none.</summary>
        public static ControllerProfile FindProfile(PlayerKind kind)
        {
            foreach (var guid in AssetDatabase.FindAssets("t:ControllerProfile"))
            {
                var profile = AssetDatabase.LoadAssetAtPath<ControllerProfile>(AssetDatabase.GUIDToAssetPath(guid));
                if (profile != null && profile.Kind == kind)
                {
                    return profile;
                }
            }

            return null;
        }

        private static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath))
            {
                return;
            }

            var parent = Path.GetDirectoryName(assetPath)?.Replace('\\', '/');
            if (string.IsNullOrEmpty(parent))
            {
                return;
            }

            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(assetPath));
        }
    }
}
