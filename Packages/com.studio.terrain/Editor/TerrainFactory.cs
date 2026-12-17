using System.IO;
using UnityEditor;
using UnityEngine;

namespace Studio.Editor.Modules.TerrainToolkit
{
    /// <summary>Creates terrains with the studio's standard size, resolution and place in the project.</summary>
    public static class TerrainFactory
    {
        public const string TerrainFolder = "Assets/_Project/Terrain";

        /// <summary>A name that is safe to use as a file name. Falls back to "Terrain".</summary>
        public static string SanitizeName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return "Terrain";
            }

            var cleaned = name.Trim();
            foreach (var character in Path.GetInvalidFileNameChars())
            {
                cleaned = cleaned.Replace(character, '_');
            }

            cleaned = cleaned.Trim('.', ' ');
            return cleaned.Length == 0 ? "Terrain" : cleaned;
        }

        /// <summary>
        /// Creates the TerrainData asset in <see cref="TerrainFolder"/> and a terrain object in the open scene,
        /// centred on the origin. Both are undone together with Ctrl+Z (the asset stays in the project).
        /// </summary>
        public static Terrain Create(string name, Vector3 size, int heightmapResolution, int alphamapResolution, out string error)
        {
            if (!TerrainSizes.IsValidHeightmapResolution(heightmapResolution))
            {
                error = $"{heightmapResolution} is not a valid heightmap resolution: use a power of two plus one, like 513 or 1025.";
                return null;
            }

            if (size.x < 1f || size.y < 1f || size.z < 1f)
            {
                error = "The terrain needs a size of at least 1 metre on every axis.";
                return null;
            }

            name = SanitizeName(name);
            EnsureTerrainFolder();

            var data = new TerrainData
            {
                heightmapResolution = heightmapResolution,
                alphamapResolution = alphamapResolution,
            };
            data.size = size;

            var path = AssetDatabase.GenerateUniqueAssetPath($"{TerrainFolder}/{name}.asset");
            AssetDatabase.CreateAsset(data, path);
            AssetDatabase.SaveAssets();

            var terrainObject = Terrain.CreateTerrainGameObject(data);
            terrainObject.name = name;
            terrainObject.transform.position = new Vector3(-size.x * 0.5f, 0f, -size.z * 0.5f);
            Undo.RegisterCreatedObjectUndo(terrainObject, "Create Terrain");

            error = null;
            return terrainObject.GetComponent<Terrain>();
        }

        /// <summary>Creates Assets/_Project/Terrain when it does not exist.</summary>
        public static void EnsureTerrainFolder()
        {
            EnsureFolder("Assets", "_Project");
            EnsureFolder("Assets/_Project", "Terrain");
        }

        private static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + name))
            {
                AssetDatabase.CreateFolder(parent, name);
            }
        }
    }
}
