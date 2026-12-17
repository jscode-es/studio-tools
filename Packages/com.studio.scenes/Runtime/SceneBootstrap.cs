using System.Collections;
using UnityEngine;

namespace Studio.Runtime.SceneLoading
{
    /// <summary>
    /// Put this in the Bootstrap scene. When the game starts it loads the first group; in the editor it loads the scene Play
    /// was pressed from instead, so every scene can be tested with the services of the Bootstrap scene around it.
    /// </summary>
    [AddComponentMenu("Studio/Scenes/Scene Bootstrap")]
    public sealed class SceneBootstrap : MonoBehaviour
    {
        [Tooltip("The group to load when the game starts. Empty: the start group of the Scene Loader settings.")]
        [SerializeField]
        private SceneGroup _firstGroup;

        [Tooltip("In the editor, load the scene Play was pressed from instead of the first group.")]
        [SerializeField]
        private bool _loadEditorStartScene = true;

        private IEnumerator Start()
        {
            // One frame, so every other Awake and Start of the Bootstrap scene (transition screens, audio) has run.
            yield return null;

            var ownScene = gameObject.scene.path;
            var requested = ReadEditorStartScene();
            if (_loadEditorStartScene && !string.IsNullOrEmpty(requested) && requested != ownScene)
            {
                var settings = StudioScenes.Settings;
                var group = settings == null ? null : settings.FindGroupWithMain(requested);
                if (group != null)
                {
                    StudioScenes.Load(group);
                }
                else
                {
                    StudioScenes.LoadScene(requested);
                }

                yield break;
            }

            var first = _firstGroup != null ? _firstGroup : (StudioScenes.Settings == null ? null : StudioScenes.Settings.StartGroup);
            if (first == null)
            {
                Debug.LogWarning("[Studio Scenes] The Bootstrap scene has no group to load. Set a first group on the Scene Bootstrap or a start group in the Scene Loader settings.", this);
                yield break;
            }

            StudioScenes.Load(first);
        }

        private static string ReadEditorStartScene()
        {
#if UNITY_EDITOR
            var path = UnityEditor.SessionState.GetString(StudioScenes.EditorStartKey, string.Empty);
            UnityEditor.SessionState.EraseString(StudioScenes.EditorStartKey);
            return path;
#else
            return string.Empty;
#endif
        }
    }
}
