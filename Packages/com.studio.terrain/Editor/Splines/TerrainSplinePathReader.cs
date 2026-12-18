using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Splines;

namespace Studio.Editor.Modules.TerrainToolkit
{
    /// <summary>
    /// Lets roads and rivers follow a spline. It only exists when the Splines package is installed; without it a path
    /// is made of the children of an object. The first spline of the container is used.
    /// </summary>
    internal sealed class TerrainSplinePathReader : ITerrainPathReader
    {
        private const int MinSamples = 8;

        public bool TryRead(GameObject source, float spacing, List<Vector3> points, out string description)
        {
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

            var length = container.CalculateLength(0);
            var steps = Mathf.Clamp(Mathf.CeilToInt(length / Mathf.Max(0.5f, spacing)), MinSamples, TerrainShapeLayer.MaxPoints - 1);
            for (var i = 0; i <= steps; i++)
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
            TerrainPathSource.AddReader(new TerrainSplinePathReader());
        }
    }
}
