using Studio.Runtime.SceneLoading;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace Studio.Editor.Modules.SceneLoading
{
    /// <summary>
    /// Makes Play start the Bootstrap scene, whatever scene is open, and remembers which one it was so the Bootstrap scene can
    /// load it. It uses Unity's own "play mode start scene", so it needs nothing in the scenes themselves.
    /// </summary>
    [InitializeOnLoad]
    internal static class BootstrapPlayMode
    {
        private const string OwnsStartSceneKey = "Studio.SceneLoading.OwnsPlayStart";

        static BootstrapPlayMode()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            EditorApplication.delayCall += Apply;
        }

        /// <summary>Sets or clears the play mode start scene according to the settings. Call it after changing them.</summary>
        public static void Apply()
        {
            var settings = SceneProject.FindSettings();
            SceneAsset bootstrap = null;
            if (settings != null && ScenesEditorSettings.instance.PlayFromBootstrap && !string.IsNullOrEmpty(settings.BootstrapScene))
            {
                bootstrap = AssetDatabase.LoadAssetAtPath<SceneAsset>(settings.BootstrapScene);
            }

            if (bootstrap != null)
            {
                if (EditorSceneManager.playModeStartScene != bootstrap)
                {
                    EditorSceneManager.playModeStartScene = bootstrap;
                }

                SessionState.SetBool(OwnsStartSceneKey, true);
            }
            else if (SessionState.GetBool(OwnsStartSceneKey, false))
            {
                EditorSceneManager.playModeStartScene = null;
                SessionState.SetBool(OwnsStartSceneKey, false);
            }
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange change)
        {
            if (change != PlayModeStateChange.ExitingEditMode)
            {
                return;
            }

            if (SessionState.GetBool(OwnsStartSceneKey, false))
            {
                SessionState.SetString(StudioScenes.EditorStartKey, SceneManager.GetActiveScene().path);
            }
            else
            {
                SessionState.EraseString(StudioScenes.EditorStartKey);
            }
        }
    }
}
