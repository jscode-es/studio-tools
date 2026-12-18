using System.Collections.Generic;
using UnityEngine;

namespace Studio.Editor.Modules.TerrainToolkit
{
    /// <summary>Reads a path (in world space) from an object. Other packages can add readers, such as the one for splines.</summary>
    public interface ITerrainPathReader
    {
        /// <summary>Adds the points of the path of <paramref name="source"/>, about <paramref name="spacing"/> metres apart where the reader has to sample a curve.</summary>
        bool TryRead(GameObject source, float spacing, List<Vector3> points, out string description);
    }

    /// <summary>
    /// Finds the path an object describes: a registered reader first (the spline reader exists only when the Splines
    /// package is installed), otherwise the children of the object in Hierarchy order.
    /// </summary>
    public static class TerrainPathSource
    {
        private static readonly List<ITerrainPathReader> s_readers = new List<ITerrainPathReader>();

        public static void AddReader(ITerrainPathReader reader)
        {
            if (reader != null && !s_readers.Contains(reader))
            {
                s_readers.Add(reader);
            }
        }

        public static void RemoveReader(ITerrainPathReader reader)
        {
            s_readers.Remove(reader);
        }

        /// <summary>The path as terrain metres (x, z). Returns false when the object has no usable path.</summary>
        public static bool TryRead(Terrain terrain, GameObject source, float spacing, List<Vector2> result, out string description)
        {
            description = string.Empty;
            if (terrain == null || source == null)
            {
                return false;
            }

            var world = new List<Vector3>();
            var found = false;
            foreach (var reader in s_readers)
            {
                world.Clear();
                if (reader.TryRead(source, spacing, world, out description) && world.Count >= 2)
                {
                    found = true;
                    break;
                }
            }

            if (!found)
            {
                world.Clear();
                var transform = source.transform;
                for (var i = 0; i < transform.childCount; i++)
                {
                    world.Add(transform.GetChild(i).position);
                }

                if (world.Count < 2)
                {
                    description = string.Empty;
                    return false;
                }

                description = "the " + world.Count + " children of " + source.name;
            }

            var limit = Mathf.Min(world.Count, TerrainShapeLayer.MaxPoints);
            for (var i = 0; i < limit; i++)
            {
                result.Add(TerrainEditing.ToTerrainMeters(terrain, world[i]));
            }

            return true;
        }
    }
}
