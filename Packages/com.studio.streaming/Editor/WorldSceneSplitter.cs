using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Studio.Runtime.Streaming;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Studio.Editor.Modules.Streaming
{
    /// <summary>What splitting a scene would do, worked out without changing anything.</summary>
    internal sealed class ScenePreview
    {
        public string SourcePath = string.Empty;
        public List<GameObject> Roots = new List<GameObject>();
        public List<SplitItem> Items = new List<SplitItem>();
        public SplitPlan Plan;
        public List<string> Skipped = new List<string>();
        public List<string> Warnings = new List<string>();
    }

    /// <summary>
    /// Splits the objects of a scene into one scene per cell and layer. The source scene is never changed on disk: its
    /// objects are moved into the new scenes, and the source is opened again from disk afterwards.
    /// </summary>
    internal static class WorldSceneSplitter
    {
        public static ScenePreview Preview(Scene scene, StreamingWorld world, float tolerance)
        {
            var preview = new ScenePreview { SourcePath = scene.path };
            var roots = scene.GetRootGameObjects();
            for (var i = 0; i < roots.Length; i++)
            {
                var root = roots[i];
                if (ShouldStay(root, out var reason))
                {
                    preview.Skipped.Add(root.name + " (" + reason + ")");
                    continue;
                }

                if (!StreamingProject.TryGetBounds(root, out var bounds))
                {
                    bounds = new Bounds(root.transform.position, Vector3.zero);
                }

                var layer = 0;
                var tag = root.GetComponent<StreamingLayerTag>();
                if (tag != null && tag.LayerName.Length > 0)
                {
                    layer = world.LayerIndex(tag.LayerName);
                    if (layer < 0)
                    {
                        preview.Warnings.Add("'" + root.name + "' asks for the layer '" + tag.LayerName + "', which the world does not have. It goes to the first layer.");
                        layer = 0;
                    }
                }

                preview.Roots.Add(root);
                preview.Items.Add(new SplitItem(root.name, layer, bounds.min.x, bounds.min.z, bounds.max.x, bounds.max.z));
            }

            if (world.Layers.Count == 0 || preview.Items.Count == 0)
            {
                preview.Plan = new SplitPlan(new List<SplitCell>(), new List<SplitCrossing>());
                return preview;
            }

            preview.Plan = WorldSplitPlanner.Build(preview.Items, world.CellSize, world.Origin.x, world.Origin.y, tolerance);
            for (var i = 0; i < preview.Plan.Crossing.Count; i++)
            {
                var crossing = preview.Plan.Crossing[i];
                preview.Warnings.Add("'" + preview.Items[crossing.ItemIndex].Name + "' sticks out of its cell by "
                                     + crossing.Overshoot.ToString("F1", CultureInfo.InvariantCulture) + " m.");
            }

            FindReferencesAcrossCells(preview, world);
            return preview;
        }

        private static bool ShouldStay(GameObject root, out string reason)
        {
            reason = string.Empty;
            if (root.name.StartsWith("_", System.StringComparison.Ordinal))
            {
                reason = "name starts with _";
                return true;
            }

            if (root.GetComponentInChildren<Camera>(true) != null)
            {
                reason = "has a camera";
                return true;
            }

            if (root.GetComponentInChildren<AudioListener>(true) != null)
            {
                reason = "has an audio listener";
                return true;
            }

            var lights = root.GetComponentsInChildren<Light>(true);
            for (var i = 0; i < lights.Length; i++)
            {
                if (lights[i].type == LightType.Directional)
                {
                    reason = "has a directional light";
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// A reference from one cell to an object in another cell cannot survive: Unity does not keep references between
        /// scenes, so the field would be empty after the split. This looks for them in the serialized fields.
        /// </summary>
        private static void FindReferencesAcrossCells(ScenePreview preview, StreamingWorld world)
        {
            var cellOfRoot = new Dictionary<GameObject, string>();
            for (var c = 0; c < preview.Plan.Cells.Count; c++)
            {
                var cell = preview.Plan.Cells[c];
                for (var i = 0; i < cell.ItemIndexes.Count; i++)
                {
                    cellOfRoot[preview.Roots[cell.ItemIndexes[i]]] = cell.Cell + "/" + cell.Layer;
                }
            }

            var reported = new HashSet<string>();
            foreach (var pair in cellOfRoot)
            {
                var components = pair.Key.GetComponentsInChildren<Component>(true);
                for (var i = 0; i < components.Length; i++)
                {
                    if (components[i] == null)
                    {
                        continue;
                    }

                    var serialized = new SerializedObject(components[i]);
                    var property = serialized.GetIterator();
                    var enter = true;
                    while (property.NextVisible(enter))
                    {
                        enter = true;
                        if (property.propertyType != SerializedPropertyType.ObjectReference || property.objectReferenceValue == null)
                        {
                            continue;
                        }

                        var target = RootOf(property.objectReferenceValue);
                        if (target == null || target == pair.Key || !cellOfRoot.TryGetValue(target, out var otherCell) || otherCell == pair.Value)
                        {
                            continue;
                        }

                        var text = "'" + pair.Key.name + "' (" + components[i].GetType().Name + "." + property.name + ") points to '"
                                   + target.name + "', which goes to another cell. That reference is lost.";
                        if (reported.Add(text))
                        {
                            preview.Warnings.Add(text);
                        }
                    }
                }
            }
        }

        private static GameObject RootOf(Object reference)
        {
            if (EditorUtility.IsPersistent(reference))
            {
                return null;
            }

            var component = reference as Component;
            var go = component != null ? component.gameObject : reference as GameObject;
            return go == null ? null : go.transform.root.gameObject;
        }

        /// <summary>Creates the cell scenes, registers them in the world and reopens the source scene. Returns a message.</summary>
        public static string Apply(ScenePreview preview, StreamingWorld world, string folder, bool addToBuild)
        {
            if (string.IsNullOrEmpty(preview.SourcePath))
            {
                return "Save the scene first: the split needs a scene file to come back to.";
            }

            StreamingProject.EnsureFolder(folder);
            var worldName = world.name;
            var created = new List<CellEntry>();
            var createdPaths = new List<string>();

            try
            {
                for (var c = 0; c < preview.Plan.Cells.Count; c++)
                {
                    var cell = preview.Plan.Cells[c];
                    EditorUtility.DisplayProgressBar("Splitting the scene", cell.Cell.ToString(), (float)c / preview.Plan.Cells.Count);

                    var layerName = cell.Layer < world.Layers.Count ? world.Layers[cell.Layer].Name : "Layer" + cell.Layer;
                    var path = AssetDatabase.GenerateUniqueAssetPath(folder + "/" + WorldSplitPlanner.SceneFileName(worldName, cell.Cell, layerName));
                    var cellScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                    for (var i = 0; i < cell.ItemIndexes.Count; i++)
                    {
                        SceneManager.MoveGameObjectToScene(preview.Roots[cell.ItemIndexes[i]], cellScene);
                    }

                    var saved = EditorSceneManager.SaveScene(cellScene, path);
                    EditorSceneManager.CloseScene(cellScene, true);
                    if (!saved)
                    {
                        return "Could not save " + path + ". Nothing was registered; the source scene is untouched on disk.";
                    }

                    var entry = created.Find(e => e.X == cell.Cell.X && e.Z == cell.Cell.Z);
                    if (entry == null)
                    {
                        entry = new CellEntry { X = cell.Cell.X, Z = cell.Cell.Z };
                        created.Add(entry);
                    }

                    entry.Scenes.Add(new CellLayerScene { Layer = cell.Layer, Scene = path });
                    createdPaths.Add(path);
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                // The objects were moved out of the source scene in memory only. Opening it again restores them.
                EditorSceneManager.OpenScene(preview.SourcePath, OpenSceneMode.Single);
            }

            Register(world, created);
            if (addToBuild)
            {
                AddToBuild(createdPaths);
            }

            AssetDatabase.SaveAssets();
            return "Created " + createdPaths.Count + " cell scene(s) in " + folder + " and added them to '" + world.name
                   + "'. The source scene was not changed; delete it when you are happy with the result.";
        }

        private static void Register(StreamingWorld world, List<CellEntry> created)
        {
            var merged = new List<CellEntry>();
            for (var i = 0; i < world.Cells.Count; i++)
            {
                var copy = new CellEntry { X = world.Cells[i].X, Z = world.Cells[i].Z };
                for (var s = 0; s < world.Cells[i].Scenes.Count; s++)
                {
                    copy.Scenes.Add(new CellLayerScene { Layer = world.Cells[i].Scenes[s].Layer, Scene = world.Cells[i].Scenes[s].Scene });
                }

                merged.Add(copy);
            }

            for (var i = 0; i < created.Count; i++)
            {
                var entry = merged.Find(e => e.X == created[i].X && e.Z == created[i].Z);
                if (entry == null)
                {
                    merged.Add(created[i]);
                    continue;
                }

                for (var s = 0; s < created[i].Scenes.Count; s++)
                {
                    var scene = created[i].Scenes[s];
                    entry.Scenes.RemoveAll(existing => existing.Layer == scene.Layer);
                    entry.Scenes.Add(scene);
                }
            }

            Undo.RecordObject(world, "Split Scene Into Cells");
            world.Configure(world.CellSize, world.Origin, world.Layers, merged);
            EditorUtility.SetDirty(world);
        }

        private static void AddToBuild(List<string> paths)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            for (var i = 0; i < paths.Count; i++)
            {
                var index = scenes.FindIndex(s => s.path == paths[i]);
                if (index >= 0)
                {
                    scenes[index] = new EditorBuildSettingsScene(paths[i], true);
                }
                else
                {
                    scenes.Add(new EditorBuildSettingsScene(paths[i], true));
                }
            }

            EditorBuildSettings.scenes = scenes.ToArray();
        }

        public static string DefaultFolder(StreamingWorld world)
        {
            return StreamingProject.ScenesFolder + "/" + world.name;
        }

        public static bool IsInProject(string path)
        {
            return !string.IsNullOrEmpty(path) && File.Exists(path);
        }
    }
}
