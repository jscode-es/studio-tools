using System;
using System.Collections.Generic;
using UnityEngine;

namespace Studio.Editor.Modules.TerrainToolkit
{
    /// <summary>
    /// Turns a base heightmap and a list of layers into a finished heightmap. The base is never modified: the same
    /// base and layers always give the same result, which is what lets a layer stack be edited without losing work.
    /// </summary>
    public static class TerrainLayerEvaluator
    {
        /// <summary>
        /// Applies the enabled layers, in order, to a copy of the base. Returns null when <paramref name="progress"/>
        /// asked to cancel. The callback gets the progress (0 to 1) and returns true to cancel.
        /// </summary>
        public static float[,] Evaluate(float[,] baseHeights, Vector3 size, IReadOnlyList<TerrainShapeLayer> layers, Func<float, bool> progress = null)
        {
            if (baseHeights == null)
            {
                throw new ArgumentNullException(nameof(baseHeights));
            }

            var rows = baseHeights.GetLength(0);
            if (rows < 2 || rows != baseHeights.GetLength(1))
            {
                throw new ArgumentException("The heightmap must be square and at least 2 x 2.", nameof(baseHeights));
            }

            var result = HeightmapOps.Clone(baseHeights);
            if (layers == null)
            {
                return result;
            }

            var enabled = 0;
            for (var i = 0; i < layers.Count; i++)
            {
                if (layers[i] != null && layers[i].Enabled)
                {
                    enabled++;
                }
            }

            var done = 0;
            for (var i = 0; i < layers.Count; i++)
            {
                var layer = layers[i];
                if (layer == null || !layer.Enabled)
                {
                    continue;
                }

                if (progress != null && progress(done / (float)Math.Max(1, enabled)))
                {
                    return null;
                }

                Apply(result, size, layer);
                done++;
            }

            return result;
        }

        /// <summary>Applies one layer to the heightmap in place.</summary>
        public static void Apply(float[,] heights, Vector3 size, TerrainShapeLayer layer)
        {
            var opacity = Mathf.Clamp01(layer.Opacity);
            if (opacity <= 0f)
            {
                return;
            }

            switch (layer.Kind)
            {
                case TerrainLayerKind.Noise:
                    ApplyNoise(heights, size, layer, opacity);
                    break;
                case TerrainLayerKind.Hill:
                    ApplyHill(heights, size, layer, opacity);
                    break;
                case TerrainLayerKind.Plateau:
                    ApplyPlateau(heights, size, layer, opacity);
                    break;
                case TerrainLayerKind.Smooth:
                    HeightmapOps.Smooth(heights, Mathf.Clamp(layer.Iterations, 1, 50), Weights(heights, size, layer, opacity));
                    break;
                case TerrainLayerKind.Road:
                    ApplyPath(heights, opacity, carved => PathCarver.Carve(
                        carved, size, layer.Points, Mathf.Max(0.5f, layer.Width), Mathf.Max(0f, layer.Falloff), Mathf.Max(0, layer.Levelling)));
                    break;
                case TerrainLayerKind.River:
                    ApplyPath(heights, opacity, carved => RiverCarver.Carve(
                        carved, size, layer.Points, Mathf.Max(0.5f, layer.Width), Mathf.Max(0f, layer.Falloff), layer.Depth, Mathf.Max(0, layer.Levelling)));
                    break;
            }
        }

        /// <summary>The weight of the layer for every cell: its round area (or everything) times its opacity.</summary>
        public static float[,] Weights(float[,] heights, Vector3 size, TerrainShapeLayer layer, float opacity)
        {
            var rows = heights.GetLength(0);
            var columns = heights.GetLength(1);
            float[,] weights;
            if (layer.AreaApplies)
            {
                weights = HeightmapOps.BuildCircleMask(
                    rows, columns, new Vector2(size.x, size.z), layer.Center, Mathf.Max(0f, layer.Radius), Mathf.Max(0f, layer.Falloff));
            }
            else
            {
                weights = new float[rows, columns];
                for (var y = 0; y < rows; y++)
                {
                    for (var x = 0; x < columns; x++)
                    {
                        weights[y, x] = 1f;
                    }
                }
            }

            if (opacity < 1f)
            {
                for (var y = 0; y < rows; y++)
                {
                    for (var x = 0; x < columns; x++)
                    {
                        weights[y, x] *= opacity;
                    }
                }
            }

            return weights;
        }

        private static void ApplyNoise(float[,] heights, Vector3 size, TerrainShapeLayer layer, float opacity)
        {
            var rows = heights.GetLength(0);
            var columns = heights.GetLength(1);
            var noise = HeightmapGenerator.Generate(layer.Noise, rows, new Vector2(size.x, size.z));
            var weights = Weights(heights, size, layer, opacity);

            for (var y = 0; y < rows; y++)
            {
                for (var x = 0; x < columns; x++)
                {
                    var current = heights[y, x];
                    var value = noise[y, x];
                    var weight = weights[y, x];
                    switch (layer.Blend)
                    {
                        case TerrainNoiseBlend.Add:
                            current += value * weight;
                            break;
                        case TerrainNoiseBlend.Max:
                            current = Mathf.Lerp(current, Mathf.Max(current, value), weight);
                            break;
                        default:
                            current = Mathf.Lerp(current, value, weight);
                            break;
                    }

                    heights[y, x] = Mathf.Clamp01(current);
                }
            }
        }

        private static void ApplyHill(float[,] heights, Vector3 size, TerrainShapeLayer layer, float opacity)
        {
            if (size.y <= 0f)
            {
                return;
            }

            var rows = heights.GetLength(0);
            var columns = heights.GetLength(1);
            var delta = layer.Height / size.y;
            var weights = Weights(heights, size, layer, opacity);
            for (var y = 0; y < rows; y++)
            {
                for (var x = 0; x < columns; x++)
                {
                    heights[y, x] = Mathf.Clamp01(heights[y, x] + delta * weights[y, x]);
                }
            }
        }

        private static void ApplyPlateau(float[,] heights, Vector3 size, TerrainShapeLayer layer, float opacity)
        {
            float target;
            if (layer.UseGroundHeight)
            {
                target = HeightmapOps.SampleBilinear(heights, layer.Center.x / size.x, layer.Center.y / size.z);
            }
            else
            {
                if (size.y <= 0f)
                {
                    return;
                }

                target = layer.Height / size.y;
            }

            HeightmapOps.Flatten(heights, Weights(heights, size, layer, opacity), target);
        }

        private static void ApplyPath(float[,] heights, float opacity, Func<float[,], int> carve)
        {
            var carved = HeightmapOps.Clone(heights);
            if (carve(carved) == 0)
            {
                return;
            }

            var rows = heights.GetLength(0);
            var columns = heights.GetLength(1);
            for (var y = 0; y < rows; y++)
            {
                for (var x = 0; x < columns; x++)
                {
                    heights[y, x] = opacity >= 1f ? carved[y, x] : Mathf.Lerp(heights[y, x], carved[y, x], opacity);
                }
            }
        }
    }
}
