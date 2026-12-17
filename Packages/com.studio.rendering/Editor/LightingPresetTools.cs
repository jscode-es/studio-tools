using System;
using System.Collections.Generic;
using System.IO;
using Studio.Runtime.LightingRendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Studio.Editor.Modules.LightingRendering
{
    /// <summary>
    /// Editor side of the lighting presets: save the current scene as a preset, apply a preset to the scene and take the
    /// last application back. The sun light and the objects the optional parts change go through Undo. Unity does not
    /// expose the scene's render settings (skybox, ambient light, fog) to Undo, so those come back with <see cref="Revert"/>.
    /// </summary>
    public static class LightingPresetTools
    {
        private static LightingState s_previous;

        public static bool CanRevert => s_previous != null;

        public static List<LightingPreset> FindPresets()
        {
            var presets = new List<LightingPreset>();
            var guids = AssetDatabase.FindAssets("t:LightingPreset");
            for (var i = 0; i < guids.Length; i++)
            {
                var preset = AssetDatabase.LoadAssetAtPath<LightingPreset>(AssetDatabase.GUIDToAssetPath(guids[i]));
                if (preset != null)
                {
                    presets.Add(preset);
                }
            }

            presets.Sort((a, b) => string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase));
            return presets;
        }

        public static LightingPresetController FindController()
        {
            return UnityEngine.Object.FindAnyObjectByType<LightingPresetController>();
        }

        /// <summary>Saves the look of the open scene as a new preset asset and returns it, or null with a message.</summary>
        public static LightingPreset CreateFromScene(string presetName, out string message)
        {
            var clean = SanitizeName(presetName);
            if (string.IsNullOrEmpty(clean))
            {
                message = "Give the preset a name.";
                return null;
            }

            var controller = FindController();
            var sun = controller != null ? controller.ResolveSun() : LightingPresetController.FindSceneSun();
            var preset = ScriptableObject.CreateInstance<LightingPreset>();
            preset.name = clean;
            preset.Set(LightingState.Capture(sun), null, string.Empty);

            var folder = EnsureFolder();
            var path = AssetDatabase.GenerateUniqueAssetPath(folder + "/" + clean + ".asset");
            AssetDatabase.CreateAsset(preset, path);
            AssetDatabase.SaveAssets();
            message = "Saved '" + preset.name + "' in " + folder + (sun == null ? ". The scene has no directional light, so the sun values are defaults." : ".");
            return preset;
        }

        /// <summary>Applies a preset to the open scene. Returns a message for the window.</summary>
        public static string ApplyToScene(LightingPreset preset)
        {
            if (preset == null)
            {
                return "Choose a preset.";
            }

            var controller = FindController();
            var sun = controller != null ? controller.ResolveSun() : LightingPresetController.FindSceneSun();
            var targets = new List<UnityEngine.Object>();
            if (controller != null)
            {
                controller.CollectUndoTargets(targets);
            }
            else if (sun != null)
            {
                targets.Add(sun);
                targets.Add(sun.transform);
            }

            if (targets.Count > 0)
            {
                Undo.RecordObjects(targets.ToArray(), "Apply lighting preset");
            }

            s_previous = LightingState.Capture(sun);
            if (controller != null)
            {
                controller.Apply(preset);
            }
            else
            {
                preset.State.ApplyTo(sun);
                UpdateEnvironment();
            }

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            return "Applied '" + preset.name + "'. Ctrl+Z restores the lights; Revert restores the skybox, ambient light and fog too.";
        }

        /// <summary>Puts back the scene settings that were there before the last <see cref="ApplyToScene"/>.</summary>
        public static string Revert()
        {
            if (s_previous == null)
            {
                return "There is nothing to revert.";
            }

            var controller = FindController();
            var sun = controller != null ? controller.ResolveSun() : LightingPresetController.FindSceneSun();
            if (sun != null)
            {
                Undo.RecordObjects(new UnityEngine.Object[] { sun, sun.transform }, "Revert lighting preset");
            }

            s_previous.ApplyTo(sun);
            UpdateEnvironment();
            s_previous = null;
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            return "Reverted to the look the scene had before.";
        }

        /// <summary>Adds the Lighting Preset Controller (and the volume bridge when it exists) to the open scene.</summary>
        public static LightingPresetController AddController()
        {
            var go = new GameObject("Lighting Presets");
            Undo.RegisterCreatedObjectUndo(go, "Add Lighting Preset Controller");
            var controller = Undo.AddComponent<LightingPresetController>(go);

            var bridgeType = Type.GetType("Studio.Runtime.LightingRendering.LightingVolumeBridge, Studio.Runtime.LightingRendering.Volumes");
            if (bridgeType != null)
            {
                Undo.AddComponent(go, bridgeType);
            }

            Selection.activeGameObject = go;
            EditorSceneManager.MarkSceneDirty(go.scene);
            return controller;
        }

        private static void UpdateEnvironment()
        {
            if (RenderSettings.ambientMode == AmbientMode.Skybox)
            {
                DynamicGI.UpdateEnvironment();
            }
        }

        private static string SanitizeName(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            var invalid = Path.GetInvalidFileNameChars();
            var chars = value.Trim().ToCharArray();
            for (var i = 0; i < chars.Length; i++)
            {
                if (Array.IndexOf(invalid, chars[i]) >= 0)
                {
                    chars[i] = '_';
                }
            }

            return new string(chars);
        }

        private static string EnsureFolder()
        {
            var parent = AssetDatabase.IsValidFolder("Assets/_Project") ? "Assets/_Project" : "Assets";
            var settings = parent + "/Settings";
            if (parent == "Assets/_Project" && !AssetDatabase.IsValidFolder(settings))
            {
                AssetDatabase.CreateFolder(parent, "Settings");
            }

            var root = parent == "Assets/_Project" ? settings : parent;
            var lighting = root + "/Lighting";
            if (!AssetDatabase.IsValidFolder(lighting))
            {
                AssetDatabase.CreateFolder(root, "Lighting");
            }

            return lighting;
        }
    }
}
