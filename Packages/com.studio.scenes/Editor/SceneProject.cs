using System;
using System.Collections.Generic;
using Studio.Runtime.SceneLoading;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Studio.Editor.Modules.SceneLoading
{
    /// <summary>The project files the Scene Loader owns, and the reading and writing of scenes, groups and the Build Settings.</summary>
    internal static class SceneProject
    {
        private const string SettingsFileName = SceneLoaderSettings.ResourceName + ".asset";

        /// <summary><c>Assets/_Project</c> when the project uses it, else <c>Assets</c>.</summary>
        public static string Root => AssetDatabase.IsValidFolder("Assets/_Project") ? "Assets/_Project" : "Assets";

        public static string ResourcesFolder => Root + "/Resources";

        public static string GroupsFolder => Root + "/Settings/Scenes";

        public static SceneLoaderSettings FindSettings()
        {
            var guids = AssetDatabase.FindAssets("t:SceneLoaderSettings");
            return guids.Length == 0 ? null : AssetDatabase.LoadAssetAtPath<SceneLoaderSettings>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }

        public static SceneLoaderSettings EnsureSettings()
        {
            var existing = FindSettings();
            if (existing != null)
            {
                return existing;
            }

            EnsureFolder(ResourcesFolder);
            var settings = ScriptableObject.CreateInstance<SceneLoaderSettings>();
            AssetDatabase.CreateAsset(settings, ResourcesFolder + "/" + SettingsFileName);
            AssetDatabase.SaveAssets();
            return settings;
        }

        public static List<SceneGroup> FindAllGroups()
        {
            var groups = new List<SceneGroup>();
            var guids = AssetDatabase.FindAssets("t:SceneGroup");
            for (var i = 0; i < guids.Length; i++)
            {
                var group = AssetDatabase.LoadAssetAtPath<SceneGroup>(AssetDatabase.GUIDToAssetPath(guids[i]));
                if (group != null)
                {
                    groups.Add(group);
                }
            }

            groups.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            return groups;
        }

        /// <summary>Makes the settings list every group asset of the project. Returns true when the list changed.</summary>
        public static bool RegisterAllGroups(SceneLoaderSettings settings)
        {
            var all = FindAllGroups();
            var current = settings.Groups;
            var same = current.Count == all.Count;
            for (var i = 0; same && i < all.Count; i++)
            {
                same = current[i] == all[i];
            }

            if (same)
            {
                return false;
            }

            var serialized = new SerializedObject(settings);
            var property = serialized.FindProperty("_groups");
            property.arraySize = all.Count;
            for (var i = 0; i < all.Count; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = all[i];
            }

            serialized.ApplyModifiedProperties();
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            return true;
        }

        /// <summary>The asset path of every scene in the project's Assets folder.</summary>
        public static List<string> FindAllScenePaths()
        {
            var paths = new List<string>();
            var guids = AssetDatabase.FindAssets("t:SceneAsset", new[] { "Assets" });
            for (var i = 0; i < guids.Length; i++)
            {
                paths.Add(AssetDatabase.GUIDToAssetPath(guids[i]));
            }

            paths.Sort(StringComparer.Ordinal);
            return paths;
        }

        public static List<BuildEntry> ReadBuildSettings()
        {
            var entries = new List<BuildEntry>();
            var scenes = EditorBuildSettings.scenes;
            for (var i = 0; i < scenes.Length; i++)
            {
                entries.Add(new BuildEntry(scenes[i].path, scenes[i].enabled));
            }

            return entries;
        }

        public static void WriteBuildSettings(IReadOnlyList<BuildEntry> entries)
        {
            var scenes = new EditorBuildSettingsScene[entries.Count];
            for (var i = 0; i < entries.Count; i++)
            {
                scenes[i] = new EditorBuildSettingsScene(entries[i].Path, entries[i].Enabled);
            }

            EditorBuildSettings.scenes = scenes;
        }

        /// <summary>The scenes every group, the persistent scenes and the Bootstrap scene need in a build.</summary>
        public static List<string> RequiredScenes(SceneLoaderSettings settings)
        {
            var required = new List<string>(settings.AllPersistentScenes());
            for (var i = 0; i < settings.Groups.Count; i++)
            {
                if (settings.Groups[i] == null)
                {
                    continue;
                }

                var scenes = settings.Groups[i].AllScenes();
                for (var s = 0; s < scenes.Count; s++)
                {
                    if (!required.Contains(scenes[s]))
                    {
                        required.Add(scenes[s]);
                    }
                }
            }

            return required;
        }

        public static SceneSnapshot Collect(SceneLoaderSettings settings)
        {
            var snapshot = new SceneSnapshot();
            snapshot.ExistingScenes.AddRange(FindAllScenePaths());
            snapshot.Build.AddRange(ReadBuildSettings());

            if (settings != null)
            {
                snapshot.Bootstrap = settings.BootstrapScene;
                snapshot.Persistent.AddRange(settings.PersistentScenes);
                snapshot.StartGroupId = settings.StartGroup == null ? string.Empty : settings.StartGroup.Id;
                for (var i = 0; i < settings.Groups.Count; i++)
                {
                    var group = settings.Groups[i];
                    if (group == null)
                    {
                        continue;
                    }

                    var info = new GroupInfo { Name = group.name, Id = group.Id, Main = group.MainScene };
                    info.Additive.AddRange(group.AdditiveScenes);
                    snapshot.Groups.Add(info);
                }
            }

            return snapshot;
        }

        /// <summary>Opens the group's scenes in the editor: the main scene on its own, then the additive ones. Asks to save first.</summary>
        public static bool OpenGroup(SceneGroup group, out string error)
        {
            error = string.Empty;
            if (string.IsNullOrEmpty(group.MainScene))
            {
                error = "The group has no main scene.";
                return false;
            }

            var paths = group.AllScenes();
            for (var i = 0; i < paths.Count; i++)
            {
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(paths[i]) == null)
                {
                    error = "The scene '" + paths[i] + "' does not exist.";
                    return false;
                }
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                error = "Cancelled.";
                return false;
            }

            var main = EditorSceneManager.OpenScene(paths[0], OpenSceneMode.Single);
            for (var i = 1; i < paths.Count; i++)
            {
                EditorSceneManager.OpenScene(paths[i], OpenSceneMode.Additive);
            }

            EditorSceneManager.SetActiveScene(main);
            return true;
        }

        /// <summary>Creates a group asset. The first path is the main scene.</summary>
        public static SceneGroup CreateGroup(string name, IReadOnlyList<string> scenePaths)
        {
            EnsureFolder(GroupsFolder);
            var group = ScriptableObject.CreateInstance<SceneGroup>();
            var additive = new List<string>();
            for (var i = 1; i < scenePaths.Count; i++)
            {
                additive.Add(scenePaths[i]);
            }

            group.Configure(SceneValidator.IdFromName(name), scenePaths.Count > 0 ? scenePaths[0] : string.Empty, additive);
            var path = AssetDatabase.GenerateUniqueAssetPath(GroupsFolder + "/" + name + ".asset");
            AssetDatabase.CreateAsset(group, path);
            AssetDatabase.SaveAssets();
            return group;
        }

        public static void EnsureFolder(string assetPath)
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
