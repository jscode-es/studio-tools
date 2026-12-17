using System.Collections.Generic;
using UnityEngine;

namespace Studio.Editor.Modules.LevelDesign
{
    /// <summary>Turns an object into a list of path points. Packages add readers for their own path types (splines).</summary>
    public interface IPrefabPathReader
    {
        /// <summary>Fills <paramref name="points"/> with world positions and returns true when this reader understands the object.</summary>
        bool TryRead(GameObject source, List<Vector3> points, out bool closed, out string description);
    }

    /// <summary>
    /// Finds the path of an object: first through the registered readers (a spline when the Splines package is installed),
    /// then as a line through its children, in order. The children path works in every project.
    /// </summary>
    public static class PrefabPathSource
    {
        private static readonly List<IPrefabPathReader> s_readers = new List<IPrefabPathReader>();

        /// <summary>True when at least one extra reader is installed, for example the Splines one.</summary>
        public static bool HasExtraReaders => s_readers.Count > 0;

        public static void AddReader(IPrefabPathReader reader)
        {
            if (reader != null && !s_readers.Contains(reader))
            {
                s_readers.Add(reader);
            }
        }

        public static void RemoveReader(IPrefabPathReader reader)
        {
            s_readers.Remove(reader);
        }

        public static bool TryRead(GameObject source, bool closeChildrenPath, out List<Vector3> points, out bool closed, out string description)
        {
            points = new List<Vector3>();
            closed = false;
            description = string.Empty;
            if (source == null)
            {
                return false;
            }

            foreach (var reader in s_readers)
            {
                var found = new List<Vector3>();
                if (reader.TryRead(source, found, out var readerClosed, out var readerDescription) && found.Count >= 2)
                {
                    points = found;
                    closed = readerClosed;
                    description = readerDescription;
                    return true;
                }
            }

            return TryReadChildren(source.transform, closeChildrenPath, points, out closed, out description);
        }

        public static bool TryReadChildren(Transform root, bool closeIt, List<Vector3> points, out bool closed, out string description)
        {
            closed = false;
            description = string.Empty;
            if (root == null)
            {
                return false;
            }

            foreach (Transform child in root)
            {
                points.Add(child.position);
            }

            if (points.Count < 2)
            {
                points.Clear();
                return false;
            }

            closed = closeIt && points.Count >= 3;
            description = points.Count + " points (the children of " + root.name + ")";
            return true;
        }
    }
}
