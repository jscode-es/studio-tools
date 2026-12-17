using System.Collections.Generic;
using Studio.Editor.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Studio.Editor.Modules.Workspace
{
    /// <summary>Finds and opens the scenes of the project. Everything that touches Unity is here; the logic is in the lists.</summary>
    internal static class WorkspaceScenes
    {
        internal static List<string> AllScenePaths()
        {
            var paths = new List<string>();
            foreach (var guid in AssetDatabase.FindAssets("t:SceneAsset", new[] { "Assets" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!string.IsNullOrEmpty(path))
                {
                    paths.Add(path);
                }
            }

            return paths;
        }

        /// <summary>The build index of each enabled scene of Build Settings, by path.</summary>
        internal static Dictionary<string, int> BuildIndexes()
        {
            var indexes = new Dictionary<string, int>();
            var scenes = EditorBuildSettings.scenes;
            var index = 0;
            for (var i = 0; i < scenes.Length; i++)
            {
                if (scenes[i].enabled)
                {
                    indexes[scenes[i].path] = index++;
                }
            }

            return indexes;
        }

        /// <summary>Opens a scene after offering to save the changes of the open ones. Returns false when nothing was opened.</summary>
        internal static bool Open(string path, bool additive)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                StudioLog.Warning("Scenes cannot be opened while the game is playing.");
                return false;
            }

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null)
            {
                StudioLog.Warning("The scene '" + path + "' does not exist.");
                return false;
            }

            if (!additive && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return false;
            }

            EditorSceneManager.OpenScene(path, additive ? OpenSceneMode.Additive : OpenSceneMode.Single);

            var data = WorkspaceUserData.instance;
            WorkspaceLists.PushRecent(data.RecentSceneGuids, AssetDatabase.AssetPathToGUID(path));
            data.SaveSettings();
            return true;
        }

        /// <summary>Opens an asset the way a double click would, or a scene through <see cref="Open"/>.</summary>
        internal static bool OpenAsset(string path)
        {
            if (path.EndsWith(".unity", System.StringComparison.OrdinalIgnoreCase))
            {
                return Open(path, false);
            }

            var asset = AssetDatabase.LoadAssetAtPath<Object>(path);
            if (asset == null)
            {
                return false;
            }

            Selection.activeObject = asset;
            EditorGUIUtility.PingObject(asset);
            return AssetDatabase.OpenAsset(asset);
        }

        internal static void Ping(string path)
        {
            var asset = AssetDatabase.LoadAssetAtPath<Object>(path);
            if (asset != null)
            {
                Selection.activeObject = asset;
                EditorGUIUtility.PingObject(asset);
            }
        }
    }
}
