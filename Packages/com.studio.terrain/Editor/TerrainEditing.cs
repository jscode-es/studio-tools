using System.Collections.Generic;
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
        /// <summary>
        /// Replaces the tree prototypes and instances of the terrain. The instances sit on the heightmap, so their
        /// height does not need to be given. One undo step.
        /// </summary>
        public static void WriteTrees(TerrainData data, GameObject[] prefabs, IReadOnlyList<VegetationPoint> points, bool keepExisting, string undoName)
        {
            Undo.RegisterCompleteObjectUndo(data, undoName);

            var prototypes = new List<TreePrototype>();
            var instances = new List<TreeInstance>();
            var remap = new int[prefabs.Length];

            if (keepExisting)
            {
                prototypes.AddRange(data.treePrototypes);
                instances.AddRange(data.treeInstances);
            }

            for (var i = 0; i < prefabs.Length; i++)
            {
                remap[i] = IndexOfPrefab(prototypes, prefabs[i]);
                if (remap[i] < 0)
                {
                    prototypes.Add(new TreePrototype { prefab = prefabs[i] });
                    remap[i] = prototypes.Count - 1;
                }
            }

            foreach (var point in points)
            {
                instances.Add(new TreeInstance
                {
                    prototypeIndex = remap[point.Rule],
                    position = new Vector3(point.U, 0f, point.V),
                    widthScale = point.Scale,
                    heightScale = point.Scale,
                    rotation = point.YawRadians,
                    color = Color.white,
                    lightmapColor = Color.white,
                });
            }

            data.treePrototypes = prototypes.ToArray();
            data.SetTreeInstances(instances.ToArray(), true);
            EditorUtility.SetDirty(data);
        }

        public static void ClearTrees(TerrainData data, string undoName)
        {
            Undo.RegisterCompleteObjectUndo(data, undoName);
            data.SetTreeInstances(new TreeInstance[0], true);
            EditorUtility.SetDirty(data);
        }

        private static int IndexOfPrefab(List<TreePrototype> prototypes, GameObject prefab)
        {
            for (var i = 0; i < prototypes.Count; i++)
            {
                if (prototypes[i].prefab == prefab)
                {
                    return i;
                }
            }

            return -1;
        }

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
