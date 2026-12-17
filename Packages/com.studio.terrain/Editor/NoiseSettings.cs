using System;
using UnityEngine;

namespace Studio.Editor.Modules.TerrainToolkit
{
    public enum NoisePreset
    {
        Plains,
        Hills,
        Mountains,
    }

    /// <summary>The recipe of a generated relief. The same settings and seed always give the same terrain.</summary>
    [Serializable]
    public sealed class NoiseSettings
    {
        public const int MaxOctaves = 8;

        public int Seed = 1234;

        [Tooltip("Size of the biggest features, in metres.")]
        public float FeatureSize = 300f;

        public int Octaves = 5;

        [Tooltip("How much each octave adds relative to the previous one (0 to 1).")]
        public float Persistence = 0.5f;

        public float Lacunarity = 2f;

        [Tooltip("Sharp ridges instead of rounded hills.")]
        public bool Ridged;

        [Tooltip("Above 1 flattens the low areas and keeps the peaks.")]
        public float Power = 1f;

        [Tooltip("Fraction of the terrain height the relief may use (0 to 1).")]
        public float HeightScale = 0.4f;

        [Tooltip("Sinks the edges of the terrain, to make an island (0 = off, 1 = the whole terrain).")]
        public float EdgeFalloff;

        public static NoiseSettings FromPreset(NoisePreset preset, int seed)
        {
            switch (preset)
            {
                case NoisePreset.Plains:
                    return new NoiseSettings { Seed = seed, FeatureSize = 500f, Octaves = 4, Persistence = 0.35f, Lacunarity = 2f, Ridged = false, Power = 1.4f, HeightScale = 0.12f };
                case NoisePreset.Mountains:
                    return new NoiseSettings { Seed = seed, FeatureSize = 400f, Octaves = 6, Persistence = 0.5f, Lacunarity = 2.1f, Ridged = true, Power = 1f, HeightScale = 0.9f };
                default:
                    return new NoiseSettings { Seed = seed, FeatureSize = 300f, Octaves = 5, Persistence = 0.5f, Lacunarity = 2f, Ridged = false, Power = 1.1f, HeightScale = 0.35f };
            }
        }

        /// <summary>A copy with every value inside the range the generator supports.</summary>
        public NoiseSettings Clamped()
        {
            return new NoiseSettings
            {
                Seed = Seed,
                FeatureSize = Mathf.Max(1f, FeatureSize),
                Octaves = Mathf.Clamp(Octaves, 1, MaxOctaves),
                Persistence = Mathf.Clamp(Persistence, 0.05f, 1f),
                Lacunarity = Mathf.Clamp(Lacunarity, 1.1f, 4f),
                Ridged = Ridged,
                Power = Mathf.Clamp(Power, 0.2f, 5f),
                HeightScale = Mathf.Clamp01(HeightScale),
                EdgeFalloff = Mathf.Clamp01(EdgeFalloff),
            };
        }
    }
}
