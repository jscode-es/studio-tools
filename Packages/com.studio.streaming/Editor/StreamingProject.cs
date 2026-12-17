using System.Collections.Generic;
using System.IO;
using Studio.Runtime.Streaming;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Studio.Editor.Modules.Streaming
{
    /// <summary>Reads the project (assets, Build Settings, open scenes) into the plain data the rules work on.</summary>
    internal static class StreamingProject
    {
        public static string Root => AssetDatabase.IsValidFolder("Assets/_Project") ? "Assets/_Project" : "Assets";

        public static string WorldsFolder => Root + "/Settings/Streaming";

        public static string ScenesFolder => Root + "/Scenes/Streaming";

        public static StreamingWorld FindWorld()
        {
            var guid = StreamingEditorSettings.instance.WorldGuid;
            if (!string.IsNullOrEmpty(guid))
            {
                var world = AssetDatabase.LoadAssetAtPath<StreamingWorld>(AssetDatabase.GUIDToAssetPath(guid));
                if (world != null)
                {
                    return world;
                }
            }

            var all = AssetDatabase.FindAssets("t:StreamingWorld");
            return all.Length == 0 ? null : AssetDatabase.LoadAssetAtPath<StreamingWorld>(AssetDatabase.GUIDToAssetPath(all[0]));
        }

        public static void SelectWorld(StreamingWorld world)
        {
            var guid = world == null ? string.Empty : AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(world));
            StreamingEditorSettings.instance.SetWorldGuid(guid);
        }

        public static StreamingWorld CreateWorld(string name)
        {
            EnsureFolder(WorldsFolder);
            var path = AssetDatabase.GenerateUniqueAssetPath(WorldsFolder + "/" + name + ".asset");
            var world = ScriptableObject.CreateInstance<StreamingWorld>();
            AssetDatabase.CreateAsset(world, path);
            AssetDatabase.SaveAssets();
            SelectWorld(world);
            return world;
        }

        public static HashSet<string> EnabledBuildScenes()
        {
            var set = new HashSet<string>();
            var scenes = EditorBuildSettings.scenes;
            for (var i = 0; i < scenes.Length; i++)
            {
                if (scenes[i].enabled)
                {
                    set.Add(scenes[i].path);
                }
            }

            return set;
        }

        /// <summary>Makes sure every cell scene that exists is in the Build Settings and enabled. Returns how many changed.</summary>
        public static int EnableCellScenesInBuild(StreamingWorld world)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            var changed = 0;
            for (var i = 0; i < world.Cells.Count; i++)
            {
                for (var s = 0; s < world.Cells[i].Scenes.Count; s++)
                {
                    var path = world.Cells[i].Scenes[s].Scene;
                    if (string.IsNullOrEmpty(path) || AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null)
                    {
                        continue;
                    }

                    var index = scenes.FindIndex(entry => entry.path == path);
                    if (index < 0)
                    {
                        scenes.Add(new EditorBuildSettingsScene(path, true));
                        changed++;
                    }
                    else if (!scenes[index].enabled)
                    {
                        scenes[index] = new EditorBuildSettingsScene(path, true);
                        changed++;
                    }
                }
            }

            if (changed > 0)
            {
                EditorBuildSettings.scenes = scenes.ToArray();
            }

            return changed;
        }

        public static StreamingSnapshot Collect(StreamingWorld world, bool includeOpenContents)
        {
            var layers = new List<LayerInfo>();
            for (var i = 0; i < world.Layers.Count; i++)
            {
                layers.Add(new LayerInfo(world.Layers[i].Name, world.Layers[i].LoadRadius, world.Layers[i].UnloadRadius));
            }

            var cells = new List<CellSceneInfo>();
            var files = new Dictionary<string, SceneFileInfo>();
            var build = EnabledBuildScenes();
            for (var i = 0; i < world.Cells.Count; i++)
            {
                var entry = world.Cells[i];
                for (var s = 0; s < entry.Scenes.Count; s++)
                {
                    var scene = entry.Scenes[s];
                    cells.Add(new CellSceneInfo(entry.X, entry.Z, scene.Layer, scene.Scene));
                    if (!string.IsNullOrEmpty(scene.Scene) && !files.ContainsKey(scene.Scene))
                    {
                        files.Add(scene.Scene, ReadFile(scene.Scene, build));
                    }
                }
            }

            var contents = includeOpenContents ? CollectOpenContents(world, cells) : null;
            return new StreamingSnapshot(world.CellSize, world.MaxConcurrentLoads, layers, cells, files, contents);
        }

        private static SceneFileInfo ReadFile(string path, HashSet<string> build)
        {
            var exists = AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null;
            long bytes = 0;
            if (exists)
            {
                var info = new FileInfo(path);
                bytes = info.Exists ? info.Length : 0;
            }

            return new SceneFileInfo(exists, build.Contains(path), bytes);
        }

        /// <summary>Inspects the cell scenes that are open in the Editor. Closed scenes are not opened for this.</summary>
        private static List<CellContent> CollectOpenContents(StreamingWorld world, List<CellSceneInfo> cells)
        {
            var contents = new List<CellContent>();
            for (var i = 0; i < cells.Count; i++)
            {
                var cell = cells[i];
                if (string.IsNullOrEmpty(cell.ScenePath))
                {
                    continue;
                }

                var scene = SceneManager.GetSceneByPath(cell.ScenePath);
                if (!scene.IsValid() || !scene.isLoaded)
                {
                    continue;
                }

                StreamingGrid.Bounds(new CellCoord(cell.X, cell.Z), world.CellSize, world.Origin.x, world.Origin.y, out var minX, out var minZ, out var maxX, out var maxZ);
                var roots = scene.GetRootGameObjects();
                var crossing = new List<CrossingItem>();
                for (var r = 0; r < roots.Length; r++)
                {
                    if (!TryGetBounds(roots[r], out var bounds))
                    {
                        continue;
                    }

                    var overshoot = Mathf.Max(
                        Mathf.Max(minX - bounds.min.x, bounds.max.x - maxX),
                        Mathf.Max(minZ - bounds.min.z, bounds.max.z - maxZ));
                    if (overshoot > 0f)
                    {
                        crossing.Add(new CrossingItem(roots[r].name, overshoot));
                    }
                }

                contents.Add(new CellContent(cell.X, cell.Z, cell.Layer, cell.ScenePath, roots.Length, crossing));
            }

            return contents;
        }

        /// <summary>The world-space bounds of an object and its children: renderers, terrains, then colliders.</summary>
        public static bool TryGetBounds(GameObject root, out Bounds bounds)
        {
            bounds = new Bounds(root.transform.position, Vector3.zero);
            var found = false;

            var renderers = root.GetComponentsInChildren<Renderer>(true);
            for (var i = 0; i < renderers.Length; i++)
            {
                Encapsulate(ref bounds, ref found, renderers[i].bounds);
            }

            var terrains = root.GetComponentsInChildren<Terrain>(true);
            for (var i = 0; i < terrains.Length; i++)
            {
                if (terrains[i].terrainData == null)
                {
                    continue;
                }

                var size = terrains[i].terrainData.size;
                Encapsulate(ref bounds, ref found, new Bounds(terrains[i].transform.position + size * 0.5f, size));
            }

            if (!found)
            {
                var colliders = root.GetComponentsInChildren<Collider>(true);
                for (var i = 0; i < colliders.Length; i++)
                {
                    Encapsulate(ref bounds, ref found, colliders[i].bounds);
                }
            }

            return found;
        }

        private static void Encapsulate(ref Bounds bounds, ref bool found, Bounds other)
        {
            if (!found)
            {
                bounds = other;
                found = true;
            }
            else
            {
                bounds.Encapsulate(other);
            }
        }

        public static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath))
            {
                return;
            }

            var parent = Path.GetDirectoryName(assetPath)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent))
            {
                EnsureFolder(parent);
                AssetDatabase.CreateFolder(parent, Path.GetFileName(assetPath));
            }
        }
    }
}
