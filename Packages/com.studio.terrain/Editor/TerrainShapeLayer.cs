using System;
using System.Collections.Generic;
using UnityEngine;

namespace Studio.Editor.Modules.TerrainToolkit
{
    public enum TerrainLayerKind
    {
        /// <summary>Procedural relief added on top of what is below.</summary>
        Noise,

        /// <summary>A round hill (or a pit, with a negative height).</summary>
        Hill,

        /// <summary>A round flat area, for a village or a camp.</summary>
        Plateau,

        /// <summary>Softens the terrain, everywhere or in a round area.</summary>
        Smooth,

        /// <summary>A levelled strip along a path.</summary>
        Road,

        /// <summary>A channel that only ever goes downhill along a path.</summary>
        River,
    }

    public enum TerrainNoiseBlend
    {
        /// <summary>The noise is added to the terrain.</summary>
        Add,

        /// <summary>The terrain keeps the higher of the two.</summary>
        Max,

        /// <summary>The noise replaces the terrain.</summary>
        Replace,
    }

    /// <summary>
    /// One step of a layer stack. It is plain data: a <see cref="TerrainLayerKind"/> picks which fields matter, and
    /// <see cref="TerrainLayerEvaluator"/> turns the list of steps into a heightmap. Every position is in terrain
    /// metres (x, z) so the layers stay valid if the terrain object moves.
    /// </summary>
    [Serializable]
    public sealed class TerrainShapeLayer
    {
        public const int MaxPoints = 1024;

        public string Name = "Layer";
        public bool Enabled = true;
        public TerrainLayerKind Kind;

        [Range(0f, 1f)]
        [Tooltip("How much of the layer is applied (0 to 1).")]
        public float Opacity = 1f;

        // Round area (Hill and Plateau always use it; Noise and Smooth can limit themselves to it)
        public bool UseArea;
        public Vector2 Center;
        public float Radius = 60f;

        [Tooltip("Metres over which the edge eases out. Also the width of the banks of a road or river.")]
        public float Falloff = 40f;

        // Noise
        public NoiseSettings Noise = new NoiseSettings();
        public TerrainNoiseBlend Blend = TerrainNoiseBlend.Add;

        // Hill (signed offset in metres) and Plateau (absolute height in metres)
        public float Height = 20f;

        [Tooltip("Plateau only: use the height the terrain has at the centre instead of a fixed height.")]
        public bool UseGroundHeight;

        // Smooth
        public int Iterations = 4;

        // Road and River
        public List<Vector2> Points = new List<Vector2>();
        public float Width = 6f;
        public float Depth = 3f;

        [Tooltip("How much the height of the road or river is averaged along its length. Higher is gentler.")]
        public int Levelling = 8;

        public bool NeedsArea => Kind == TerrainLayerKind.Hill || Kind == TerrainLayerKind.Plateau;

        public bool CanLimitToArea => Kind == TerrainLayerKind.Noise || Kind == TerrainLayerKind.Smooth;

        public bool UsesPath => Kind == TerrainLayerKind.Road || Kind == TerrainLayerKind.River;

        /// <summary>True when the layer only acts inside its round area.</summary>
        public bool AreaApplies => NeedsArea || (CanLimitToArea && UseArea);

        /// <summary>A layer with sensible values for its kind, centred on the terrain.</summary>
        public static TerrainShapeLayer Create(TerrainLayerKind kind, Vector2 terrainSizeMeters)
        {
            var layer = new TerrainShapeLayer
            {
                Kind = kind,
                Name = DefaultName(kind),
                Center = terrainSizeMeters * 0.5f,
            };

            var smallest = Mathf.Max(10f, Mathf.Min(terrainSizeMeters.x, terrainSizeMeters.y));
            switch (kind)
            {
                case TerrainLayerKind.Noise:
                    layer.Noise = NoiseSettings.FromPreset(NoisePreset.Hills, 1234);
                    layer.Noise.HeightScale = 0.1f;
                    layer.Radius = smallest * 0.25f;
                    layer.Falloff = smallest * 0.15f;
                    break;
                case TerrainLayerKind.Hill:
                    layer.UseArea = true;
                    layer.Height = 30f;
                    layer.Radius = smallest * 0.05f;
                    layer.Falloff = smallest * 0.12f;
                    break;
                case TerrainLayerKind.Plateau:
                    layer.UseArea = true;
                    layer.UseGroundHeight = true;
                    layer.Height = 10f;
                    layer.Radius = smallest * 0.06f;
                    layer.Falloff = smallest * 0.05f;
                    break;
                case TerrainLayerKind.Smooth:
                    layer.Iterations = 4;
                    layer.Radius = smallest * 0.25f;
                    layer.Falloff = smallest * 0.1f;
                    break;
                case TerrainLayerKind.Road:
                    layer.Width = 6f;
                    layer.Falloff = 8f;
                    layer.Levelling = 8;
                    break;
                case TerrainLayerKind.River:
                    layer.Width = 10f;
                    layer.Falloff = 12f;
                    layer.Depth = 4f;
                    layer.Levelling = 12;
                    break;
            }

            return layer;
        }

        public static string DefaultName(TerrainLayerKind kind)
        {
            switch (kind)
            {
                case TerrainLayerKind.Noise: return "Relief noise";
                case TerrainLayerKind.Hill: return "Hill";
                case TerrainLayerKind.Plateau: return "Plateau";
                case TerrainLayerKind.Smooth: return "Smooth";
                case TerrainLayerKind.Road: return "Road";
                default: return "River";
            }
        }
    }
}
