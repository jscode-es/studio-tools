using Studio.Runtime.LevelDesign.Dungeons;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Studio.Editor.Modules.LevelDesign
{
    /// <summary>Builds and clears dungeons in the editor. Each one is a single Undo step and the objects keep their prefab links.</summary>
    public static class DungeonBuildService
    {
        public static DungeonLayout Generate(DungeonBuilder builder)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return builder.Build();
            }

            Undo.IncrementCurrentGroup();
            var group = Undo.GetCurrentGroup();

            var existing = builder.FindContainer();
            if (existing != null)
            {
                Undo.DestroyObjectImmediate(existing.gameObject);
            }

            var layout = builder.Build(SpawnInEditor, false);
            var container = builder.FindContainer();
            if (container != null)
            {
                Undo.RegisterCreatedObjectUndo(container.gameObject, "Studio Dungeon: Generate");
            }

            Undo.SetCurrentGroupName("Studio Dungeon: Generate");
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(builder.gameObject.scene);
            return layout;
        }

        public static void Clear(DungeonBuilder builder)
        {
            var container = builder.FindContainer();
            if (container == null)
            {
                return;
            }

            Undo.DestroyObjectImmediate(container.gameObject);
            EditorSceneManager.MarkSceneDirty(builder.gameObject.scene);
        }

        public static void NewSeed(DungeonBuilder builder)
        {
            Undo.RecordObject(builder, "Studio Dungeon: New seed");
            builder.Seed = Random.Range(1, int.MaxValue);
            EditorUtility.SetDirty(builder);
        }

        /// <summary>Instantiates a prefab asset as a prefab instance, and anything else as a plain copy.</summary>
        private static GameObject SpawnInEditor(GameObject prefab, Transform parent)
        {
            if (PrefabUtility.IsPartOfPrefabAsset(prefab))
            {
                var linked = PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject;
                if (linked != null)
                {
                    return linked;
                }
            }

            return Object.Instantiate(prefab, parent);
        }

        /// <summary>The facts the Inspector checks need, for the dungeon the current settings and seed would make.</summary>
        public static DungeonFacts GatherFacts(DungeonBuilder builder)
        {
            var kit = builder.Kit;
            var layout = builder.GetPreview();
            var floors = layout.FloorCount * (kit != null && kit.Ceiling != null ? 2 : 1);
            var requested = builder.Settings.Clamped().RoomCount;
            return new DungeonFacts(
                kit != null,
                kit != null && kit.IsUsable,
                kit != null && kit.Door != null,
                requested,
                layout.Rooms.Count,
                floors + layout.Edges.Count + layout.Markers.Count);
        }

        /// <summary>A short line for the Inspector: how many rooms and how big in metres.</summary>
        public static string Describe(DungeonBuilder builder)
        {
            var layout = builder.GetPreview();
            var size = builder.CellSize;
            return string.Format(
                System.Globalization.CultureInfo.InvariantCulture,
                "{0} rooms, {1} floor cells, {2} x {3} m, {4} doors",
                layout.Rooms.Count,
                layout.FloorCount,
                layout.Width * size,
                layout.Height * size,
                CountDoors(layout));
        }

        private static int CountDoors(DungeonLayout layout)
        {
            var doors = 0;
            foreach (var edge in layout.Edges)
            {
                if (edge.Kind == DungeonEdgeKind.Door)
                {
                    doors++;
                }
            }

            return doors;
        }
    }
}
