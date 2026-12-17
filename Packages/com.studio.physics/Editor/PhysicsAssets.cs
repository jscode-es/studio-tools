using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Studio.Editor.Modules.PhysicsTools
{
    /// <summary>Creates and assigns the physics assets: layer presets and physics materials.</summary>
    public static class PhysicsAssets
    {
        /// <summary>Folder for the studio's physics assets: <c>Assets/_Project/Settings/Physics</c> when the project uses <c>_Project</c>, else <c>Assets/Physics</c>.</summary>
        public static string EnsureFolder()
        {
            var parent = AssetDatabase.IsValidFolder("Assets/_Project") ? "Assets/_Project" : "Assets";
            var root = parent;
            if (parent == "Assets/_Project")
            {
                root = parent + "/Settings";
                if (!AssetDatabase.IsValidFolder(root))
                {
                    AssetDatabase.CreateFolder(parent, "Settings");
                }
            }

            var folder = root + "/Physics";
            if (!AssetDatabase.IsValidFolder(folder))
            {
                AssetDatabase.CreateFolder(root, "Physics");
            }

            return folder;
        }

        public static PhysicsLayerPreset CreateLayerPreset(string name, LayerPresetData data, string description)
        {
            var preset = ScriptableObject.CreateInstance<PhysicsLayerPreset>();
            preset.name = name;
            preset.Set(data, description);
            var path = AssetDatabase.GenerateUniqueAssetPath(EnsureFolder() + "/" + name + ".asset");
            AssetDatabase.CreateAsset(preset, path);
            AssetDatabase.SaveAssets();
            return preset;
        }

        /// <summary>The physics material for a preset: the existing asset when there is one, or a new one.</summary>
        public static PhysicsMaterial GetOrCreateMaterial(PhysicsMaterialPreset preset, out bool created)
        {
            var path = EnsureFolder() + "/" + preset.Name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
            if (existing != null)
            {
                created = false;
                return existing;
            }

            var material = new PhysicsMaterial(preset.Name)
            {
                dynamicFriction = preset.DynamicFriction,
                staticFriction = preset.StaticFriction,
                bounciness = preset.Bounciness,
                frictionCombine = preset.FrictionCombine,
                bounceCombine = preset.BounceCombine,
            };
            AssetDatabase.CreateAsset(material, path);
            AssetDatabase.SaveAssets();
            created = true;
            return material;
        }

        /// <summary>Gives the colliders of the selected objects (and their children) the material, with Undo. Returns how many changed.</summary>
        public static int AssignToSelection(PhysicsMaterial material)
        {
            var colliders = new List<Collider>();
            var selected = Selection.gameObjects;
            for (var i = 0; i < selected.Length; i++)
            {
                if (EditorUtility.IsPersistent(selected[i]))
                {
                    continue;
                }

                colliders.AddRange(selected[i].GetComponentsInChildren<Collider>(true));
            }

            if (colliders.Count == 0)
            {
                return 0;
            }

            var targets = colliders.ToArray();
            Undo.RecordObjects(targets, "Assign physics material");
            for (var i = 0; i < targets.Length; i++)
            {
                targets[i].sharedMaterial = material;
                EditorUtility.SetDirty(targets[i]);
            }

            return targets.Length;
        }
    }
}
