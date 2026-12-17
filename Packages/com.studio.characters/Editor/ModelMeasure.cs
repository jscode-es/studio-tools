using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Studio.Editor.Modules.CharacterSetup
{
    /// <summary>Measures a model in a private preview scene, so the open scene is not touched.</summary>
    public static class ModelMeasure
    {
        /// <summary>The height of a model in metres, or 0 when it has nothing to draw.</summary>
        public static float Height(GameObject modelAsset)
        {
            if (modelAsset == null)
            {
                return 0f;
            }

            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var instance = PrefabUtility.InstantiatePrefab(modelAsset, scene) as GameObject;
                if (instance == null)
                {
                    return 0f;
                }

                return HeightOf(instance);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        /// <summary>The height of an object already in a scene, from the bounds of its renderers.</summary>
        public static float HeightOf(GameObject instance)
        {
            var renderers = instance.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                return 0f;
            }

            var bounds = renderers[0].bounds;
            for (var i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            return bounds.size.y;
        }
    }
}
