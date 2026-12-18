using Studio.Editor.Core;
using Studio.Runtime.LevelDesign.Dungeons;
using UnityEditor;
using UnityEngine;

namespace Studio.Editor.Modules.LevelDesign
{
    /// <summary>Registers the Dungeon Generator in the module catalogue and adds it to the Studio and GameObject menus.</summary>
    public sealed class DungeonModule : IStudioModule
    {
        public string Id => "studio.leveldesign.dungeons";

        public string DisplayName => "Dungeon Generator";

        public string Description => "Generates rooms joined by corridors, with doors, walls, a start, an exit, enemy spawn points and props, from a seed and a kit of prefabs.";

        public StudioCategory Category => StudioCategory.LevelDesign;

        public void Open() => OpenOrCreate();

        [MenuItem(StudioMenuPaths.LevelDesign + "Dungeon Generator", false, StudioMenuPriority.LevelDesign + 1)]
        private static void OpenOrCreate()
        {
            var existing = Object.FindAnyObjectByType<DungeonBuilder>();
            if (existing != null)
            {
                Selection.activeGameObject = existing.gameObject;
                EditorGUIUtility.PingObject(existing);
                return;
            }

            Create();
        }

        [MenuItem("GameObject/Studio/Level Design/Dungeon Builder", false, 41)]
        private static void Create()
        {
            var gameObject = new GameObject("Dungeon");
            Undo.RegisterCreatedObjectUndo(gameObject, "Create Dungeon Builder");
            var builder = Undo.AddComponent<DungeonBuilder>(gameObject);

            var guids = AssetDatabase.FindAssets("t:DungeonKit");
            if (guids.Length > 0)
            {
                builder.Kit = AssetDatabase.LoadAssetAtPath<DungeonKit>(AssetDatabase.GUIDToAssetPath(guids[0]));
            }

            Selection.activeGameObject = gameObject;
        }
    }
}
