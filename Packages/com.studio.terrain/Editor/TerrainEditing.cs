using UnityEditor;
using UnityEngine;

namespace Studio.Editor.Modules.TerrainToolkit
{
    /// <summary>The thin layer between the pure heightmap operations and Unity's <see cref="TerrainData"/>. Every write is one Undo step.</summary>
    public static class TerrainEditing
    {
        public static float[,] ReadHeights(TerrainData data)
        {
            var resolution = data.heightmapResolution;
            return data.GetHeights(0, 0, resolution, resolution);
        }

        public static void WriteHeights(TerrainData data, float[,] heights, string undoName)
        {
            Undo.RegisterCompleteObjectUndo(data, undoName);
            data.SetHeights(0, 0, heights);
            EditorUtility.SetDirty(data);
        }

        /// <summary>Replaces the layers and paints the alphamap. Both change in the same Undo step.</summary>
        public static void WriteLayers(TerrainData data, TerrainLayer[] layers, float[,,] alphamap, string undoName)
        {
            Undo.RegisterCompleteObjectUndo(data, undoName);
            data.terrainLayers = layers;
            data.SetAlphamaps(0, 0, alphamap);
            EditorUtility.SetDirty(data);
        }

        /// <summary>A world position as metres inside the terrain (x, z). The terrain is assumed not to be rotated.</summary>
        public static Vector2 ToTerrainMeters(Terrain terrain, Vector3 world)
        {
            var local = world - terrain.GetPosition();
            return new Vector2(local.x, local.z);
        }

        public static Vector2 SizeMeters(TerrainData data)
        {
            return new Vector2(data.size.x, data.size.z);
        }
    }
}
