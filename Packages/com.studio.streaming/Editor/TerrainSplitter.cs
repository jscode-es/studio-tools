using UnityEditor;
using UnityEngine;

namespace Studio.Editor.Modules.Streaming
{
    /// <summary>
    /// Cuts one big terrain into square tiles that line up exactly: heights, texture weights and layers are copied,
    /// every tile is its own TerrainData asset, and the original terrain is hidden (not deleted).
    /// </summary>
    internal static class TerrainSplitter
    {
        public static string Apply(Terrain source, TerrainSplitPlan plan, string folder)
        {
            if (source == null || source.terrainData == null)
            {
                return "Pick a terrain that has terrain data.";
            }

            if (!plan.IsValid)
            {
                return "The terrain cannot be split with these settings: " + string.Join(" ", plan.Problems);
            }

            StreamingProject.EnsureFolder(folder);
            var sourceData = source.terrainData;
            var size = sourceData.size;
            var tileSize = new Vector3(size.x / plan.Tiles, size.y, size.z / plan.Tiles);
            var parent = new GameObject(source.name + " Tiles");
            Undo.RegisterCreatedObjectUndo(parent, "Split Terrain");
            parent.transform.position = source.transform.position;

            try
            {
                for (var tz = 0; tz < plan.Tiles; tz++)
                {
                    for (var tx = 0; tx < plan.Tiles; tx++)
                    {
                        var index = tz * plan.Tiles + tx;
                        EditorUtility.DisplayProgressBar("Splitting the terrain", "Tile " + tx + "," + tz, (float)index / plan.TileCount);
                        CreateTile(source, sourceData, plan, tx, tz, tileSize, folder, parent.transform);
                    }
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            Undo.RecordObject(source.gameObject, "Split Terrain");
            source.gameObject.SetActive(false);
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = parent;
            return "Created " + plan.TileCount + " terrain tiles under '" + parent.name + "' and hid '" + source.name
                   + "'. Run Split scene next to move each tile into its cell.";
        }

        private static void CreateTile(Terrain source, TerrainData sourceData, TerrainSplitPlan plan, int tx, int tz, Vector3 tileSize, string folder, Transform parent)
        {
            var data = new TerrainData
            {
                heightmapResolution = plan.TileHeightmapResolution,
                alphamapResolution = plan.TileAlphamapResolution
            };
            data.size = tileSize;
            data.terrainLayers = sourceData.terrainLayers;

            var heights = sourceData.GetHeights(plan.HeightOffset(tx), plan.HeightOffset(tz), plan.TileHeightmapResolution, plan.TileHeightmapResolution);
            data.SetHeights(0, 0, heights);

            if (sourceData.alphamapLayers > 0)
            {
                var maps = sourceData.GetAlphamaps(plan.AlphaOffset(tx), plan.AlphaOffset(tz), plan.TileAlphamapResolution, plan.TileAlphamapResolution);
                data.SetAlphamaps(0, 0, maps);
            }

            var assetPath = AssetDatabase.GenerateUniqueAssetPath(folder + "/" + source.name + "_" + tx + "_" + tz + ".asset");
            AssetDatabase.CreateAsset(data, assetPath);

            var tile = Terrain.CreateTerrainGameObject(data);
            tile.name = source.name + "_" + tx + "_" + tz;
            Undo.RegisterCreatedObjectUndo(tile, "Split Terrain");
            tile.transform.SetParent(parent, false);
            tile.transform.position = source.transform.position + new Vector3(tx * tileSize.x, 0f, tz * tileSize.z);

            var terrain = tile.GetComponent<Terrain>();
            terrain.groupingID = source.groupingID;
            terrain.allowAutoConnect = true;
            terrain.heightmapPixelError = source.heightmapPixelError;
            terrain.basemapDistance = source.basemapDistance;
            terrain.materialTemplate = source.materialTemplate;
        }
    }
}
