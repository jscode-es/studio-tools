using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Splines;

namespace Studio.Editor.Modules.LevelDesign
{
    /// <summary>
    /// Lets the Prefab Painter place along a spline. It only exists when the Splines package is installed; without it the
    /// painter keeps working with a path made of child objects. The first spline of the container is used.
    /// </summary>
    internal sealed class SplinePathReader : IPrefabPathReader
    {
        private const float SamplesPerMetre = 4f;
        private const int MinSamples = 16;
        private const int MaxSamples = 4096;

        public bool TryRead(GameObject source, List<Vector3> points, out bool closed, out string description)
        {
            closed = false;
            description = string.Empty;

            var container = source.GetComponent<SplineContainer>();
            if (container == null)
            {
                return false;
            }

            var splines = container.Splines;
            if (splines == null || splines.Count == 0 || splines[0].Count < 2)
            {
                return false;
            }

            closed = splines[0].Closed;
            var length = container.CalculateLength(0);
            var steps = Mathf.Clamp(Mathf.CeilToInt(length * SamplesPerMetre), MinSamples, MaxSamples);

            // A closed spline ends where it starts, so its last sample is left out and the polyline closes itself.
            var last = closed ? steps - 1 : steps;
            for (var i = 0; i <= last; i++)
            {
                var position = container.EvaluatePosition(0, i / (float)steps);
                points.Add(new Vector3(position.x, position.y, position.z));
            }

            description = "the spline of " + source.name;
            return true;
        }

        [InitializeOnLoadMethod]
        private static void Register()
        {
            PrefabPathSource.AddReader(new SplinePathReader());
        }
    }
}
