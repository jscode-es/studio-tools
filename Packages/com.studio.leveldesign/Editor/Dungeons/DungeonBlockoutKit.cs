using System.IO;
using Studio.Runtime.LevelDesign;
using Studio.Runtime.LevelDesign.Dungeons;
using UnityEditor;
using UnityEngine;

namespace Studio.Editor.Modules.LevelDesign
{
    /// <summary>Makes a dungeon kit out of blockout pieces, so a dungeon can be tried before any art exists. Swap the prefabs of the kit for real ones later.</summary>
    public static class DungeonBlockoutKit
    {
        public const string Folder = "Assets/_Project/Dungeons/BlockoutKit";
        public const float CellSize = 4f;
        public const float WallHeight = 3f;
        private const float Thickness = 0.3f;
        private const float FloorThickness = 0.2f;

        public static DungeonKit Create()
        {
            EnsureFolder(Folder);

            var kit = ScriptableObject.CreateInstance<DungeonKit>();
            kit.CellSize = CellSize;
            kit.WallHeight = WallHeight;
            kit.Floor = Save("DungeonFloor", root => AddPiece(root, "Floor", BlockoutShape.Box, new Vector3(CellSize, FloorThickness, CellSize), BlockoutRole.Floor, new Vector3(0f, -FloorThickness, 0f), Color.white, false));
            kit.Ceiling = Save("DungeonCeiling", root => AddPiece(root, "Ceiling", BlockoutShape.Box, new Vector3(CellSize, FloorThickness, CellSize), BlockoutRole.Floor, Vector3.zero, Color.white, false));
            kit.Wall = Save("DungeonWall", root => AddPiece(root, "Wall", BlockoutShape.Box, new Vector3(CellSize, WallHeight, Thickness), BlockoutRole.Wall, Vector3.zero, Color.white, false));
            kit.Door = Save("DungeonDoor", root =>
            {
                var piece = AddPiece(root, "Door", BlockoutShape.WallWithOpening, new Vector3(CellSize, WallHeight, Thickness), BlockoutRole.Wall, Vector3.zero, Color.white, false);
                piece.SetOpening(1.6f, 2.4f, 0f);
            });
            kit.StartMarker = Save("DungeonStart", root => AddPiece(root, "Start", BlockoutShape.Cylinder, new Vector3(1.6f, 0.1f, 1.6f), BlockoutRole.Zone, Vector3.zero, new Color(0.3f, 0.9f, 0.4f), true));
            kit.ExitMarker = Save("DungeonExit", root => AddPiece(root, "Exit", BlockoutShape.Cylinder, new Vector3(1.6f, 0.1f, 1.6f), BlockoutRole.Zone, Vector3.zero, new Color(0.95f, 0.35f, 0.3f), true));
            kit.SpawnMarker = Save("DungeonSpawn", root => AddPiece(root, "Spawn", BlockoutShape.Cylinder, new Vector3(0.8f, 1.8f, 0.8f), BlockoutRole.Zone, Vector3.zero, new Color(0.9f, 0.6f, 0.2f), true));
            kit.Props.Add(Save("DungeonCrate", root => AddPiece(root, "Crate", BlockoutShape.Box, new Vector3(1f, 1f, 1f), BlockoutRole.Cover, Vector3.zero, Color.white, false)));
            kit.Props.Add(Save("DungeonBarrel", root => AddPiece(root, "Barrel", BlockoutShape.Cylinder, new Vector3(0.8f, 1.1f, 0.8f), BlockoutRole.Cover, Vector3.zero, Color.white, false)));

            var path = AssetDatabase.GenerateUniqueAssetPath(Folder + "/DungeonKit.asset");
            AssetDatabase.CreateAsset(kit, path);
            AssetDatabase.SaveAssets();
            return kit;
        }

        private static GameObject Save(string name, System.Action<GameObject> fill)
        {
            var root = new GameObject(name);
            try
            {
                fill(root);
                var path = AssetDatabase.GenerateUniqueAssetPath($"{Folder}/{name}.prefab");
                return PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static BlockoutPiece AddPiece(GameObject parent, string name, BlockoutShape shape, Vector3 size, BlockoutRole role, Vector3 localPosition, Color colour, bool useColour)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent.transform, false);
            child.transform.localPosition = localPosition;

            var piece = child.AddComponent<BlockoutPiece>();
            piece.Role = role;
            piece.Configure(shape, size);
            if (useColour)
            {
                piece.SetCustomColor(colour);
            }

            var renderer = child.GetComponent<MeshRenderer>();
            var material = BlockoutMaterials.Get(piece.IsVolume);
            if (renderer != null && material != null)
            {
                renderer.sharedMaterial = material;
            }

            piece.Color = BlockoutStyler.ResolveColor(piece);
            return piece;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            var parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
