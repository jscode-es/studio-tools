using System.IO;
using UnityEditor;

namespace Studio.Editor.Modules.CharacterSetup
{
    /// <summary>Creates and finds the shared assets of Character Setup.</summary>
    public static class CharacterAssets
    {
        public const string RulesFolder = "Assets/_Project/Data";
        public const string ControllersFolder = "Assets/_Project/Art/Animations/Controllers";

        public static CharacterImportRules FindRules()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:CharacterImportRules"))
            {
                var rules = AssetDatabase.LoadAssetAtPath<CharacterImportRules>(AssetDatabase.GUIDToAssetPath(guid));
                if (rules != null)
                {
                    return rules;
                }
            }

            return null;
        }

        public static CharacterImportRules CreateRules()
        {
            EnsureFolder(RulesFolder);
            var path = AssetDatabase.GenerateUniqueAssetPath(RulesFolder + "/CharacterImportRules.asset");
            var rules = UnityEngine.ScriptableObject.CreateInstance<CharacterImportRules>();
            AssetDatabase.CreateAsset(rules, path);
            AssetDatabase.SaveAssets();
            return rules;
        }

        public static void EnsureFolder(string assetPath)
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
