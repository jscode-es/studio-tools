using System.Collections.Generic;
using Studio.Runtime.GameFeel;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Studio.Editor.Modules.GameFeelTools
{
    /// <summary>The editor actions of the module: put a shaker on a camera and create the example presets.</summary>
    public static class GameFeelSetup
    {
        public const string PresetFolder = "Assets/_Project/GameFeel";

        /// <summary>The example presets: name, shake, hit-stop seconds and hit-stop speed.</summary>
        public static readonly (string name, float shake, float stop, float scale)[] Examples =
        {
            ("Light Hit", 0.2f, 0.04f, 0f),
            ("Heavy Hit", 0.5f, 0.09f, 0f),
            ("Explosion", 0.85f, 0f, 0f),
            ("Slow Motion", 0f, 0.6f, 0.25f)
        };

        /// <summary>The camera to set up: the selected one, or the main camera of the open scene.</summary>
        public static Camera FindTargetCamera()
        {
            var selected = Selection.activeGameObject;
            if (selected != null)
            {
                var camera = selected.GetComponent<Camera>();
                if (camera == null)
                {
                    camera = selected.GetComponentInChildren<Camera>();
                }

                if (camera != null)
                {
                    return camera;
                }
            }

            return Camera.main;
        }

        /// <summary>Adds a Camera Shaker to the camera. Returns a sentence that says what happened.</summary>
        public static string AddShaker(Camera camera)
        {
            if (camera == null)
            {
                return "There is no camera to set up. Select a camera in the scene, or tag one as MainCamera.";
            }

            if (!camera.gameObject.scene.IsValid() || EditorUtility.IsPersistent(camera.gameObject))
            {
                return "Select a camera inside an open scene. Prefab assets cannot be set up from here.";
            }

            if (camera.GetComponent<CameraShaker>() != null)
            {
                return "'" + camera.name + "' already has a Camera Shaker.";
            }

            Undo.AddComponent<CameraShaker>(camera.gameObject);
            EditorSceneManager.MarkSceneDirty(camera.gameObject.scene);
            return "Added a Camera Shaker to '" + camera.name + "'. Call GameFeel.Shake(0.5f) from code, or use a Game Feel Trigger.";
        }

        /// <summary>Creates the example presets that do not exist yet. Returns the ones it created.</summary>
        public static List<GameFeelPreset> CreateExamples()
        {
            EnsureFolder(PresetFolder);
            var created = new List<GameFeelPreset>();
            for (var i = 0; i < Examples.Length; i++)
            {
                var example = Examples[i];
                var path = PresetFolder + "/" + example.name + ".asset";
                if (AssetDatabase.LoadAssetAtPath<GameFeelPreset>(path) != null)
                {
                    continue;
                }

                var preset = ScriptableObject.CreateInstance<GameFeelPreset>();
                preset.Configure(example.shake, example.stop, example.scale);
                AssetDatabase.CreateAsset(preset, path);
                created.Add(preset);
            }

            AssetDatabase.SaveAssets();
            return created;
        }

        public static List<GameFeelPreset> FindPresets()
        {
            var list = new List<GameFeelPreset>();
            var guids = AssetDatabase.FindAssets("t:GameFeelPreset");
            for (var i = 0; i < guids.Length; i++)
            {
                var preset = AssetDatabase.LoadAssetAtPath<GameFeelPreset>(AssetDatabase.GUIDToAssetPath(guids[i]));
                if (preset != null)
                {
                    list.Add(preset);
                }
            }

            return list;
        }

        private static void EnsureFolder(string assetPath)
        {
            var parts = assetPath.Split('/');
            var current = parts[0];
            for (var i = 1; i < parts.Length; i++)
            {
                var next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }

                current = next;
            }
        }
    }
}
