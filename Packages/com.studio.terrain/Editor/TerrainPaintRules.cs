using System;
using System.Collections.Generic;
using UnityEngine;

namespace Studio.Editor.Modules.TerrainToolkit
{
    /// <summary>One rule of the automatic painting: which layer, and where it goes by height and slope.</summary>
    [Serializable]
    public sealed class PaintRule
    {
        public string Name = "Layer";

        public TerrainLayer Layer;

        [Tooltip("Lowest height of the band, in metres.")]
        public float MinHeight;

        [Tooltip("Highest height of the band, in metres.")]
        public float MaxHeight = 10000f;

        [Tooltip("Metres over which the layer fades out beyond the band (0 = hard edge).")]
        public float HeightFalloff = 10f;

        [Range(0f, 90f)]
        public float MinSlope;

        [Range(0f, 90f)]
        public float MaxSlope = 90f;

        [Tooltip("Degrees over which the layer fades out beyond the slope range.")]
        public float SlopeFalloff = 5f;

        [Range(0f, 1f)]
        [Tooltip("Breaks the edges up with noise so the layers do not follow clean lines.")]
        public float NoiseAmount;

        [Tooltip("Size of the noise patches, in metres.")]
        public float NoiseScale = 30f;

        public PaintRuleData ToData()
        {
            return new PaintRuleData(MinHeight, MaxHeight, HeightFalloff, MinSlope, MaxSlope, SlopeFalloff, NoiseAmount, NoiseScale);
        }
    }

    /// <summary>
    /// The painting rules of a terrain style, shared by the team as an asset. The first rule is the base that covers
    /// everything; every later rule is painted over the ones before it, so the order is the priority.
    /// </summary>
    [CreateAssetMenu(fileName = "TerrainPaintRules", menuName = "Studio/Terrain/Paint Rules")]
    public sealed class TerrainPaintRules : ScriptableObject
    {
        public const int MaxLayers = 16;

        [SerializeField]
        private int _seed = 1;

        [SerializeField]
        private List<PaintRule> _rules = new List<PaintRule>();

        public int Seed => _seed;

        public List<PaintRule> Rules => _rules;

        /// <summary>The rules ready to calculate, in order.</summary>
        public List<PaintRuleData> ToData()
        {
            var data = new List<PaintRuleData>(_rules.Count);
            foreach (var rule in _rules)
            {
                data.Add(rule.ToData());
            }

            return data;
        }

        /// <summary>The layers in the order of the rules.</summary>
        public TerrainLayer[] GetLayers()
        {
            var layers = new TerrainLayer[_rules.Count];
            for (var i = 0; i < layers.Length; i++)
            {
                layers[i] = _rules[i].Layer;
            }

            return layers;
        }

        /// <summary>Problems that stop the painting. Empty when the rules can be applied.</summary>
        public List<string> FindProblems()
        {
            var problems = new List<string>();
            if (_rules.Count == 0)
            {
                problems.Add("There are no rules.");
            }

            if (_rules.Count > MaxLayers)
            {
                problems.Add($"There are {_rules.Count} rules; a terrain supports up to {MaxLayers} layers.");
            }

            for (var i = 0; i < _rules.Count; i++)
            {
                var rule = _rules[i];
                var label = string.IsNullOrEmpty(rule.Name) ? $"Rule {i + 1}" : $"'{rule.Name}'";
                if (rule.Layer == null)
                {
                    problems.Add($"{label} has no Terrain Layer.");
                }

                if (rule.MinHeight > rule.MaxHeight)
                {
                    problems.Add($"{label}: the lowest height is above the highest.");
                }

                if (rule.MinSlope > rule.MaxSlope)
                {
                    problems.Add($"{label}: the lowest slope is above the highest.");
                }
            }

            return problems;
        }

        /// <summary>Fills the asset with a sand, grass, snow and rock setup. The Terrain Layers are left empty for the project to assign.</summary>
        public void ResetToDefaults()
        {
            _seed = 1;
            _rules = new List<PaintRule>
            {
                new PaintRule { Name = "Grass (base)" },
                new PaintRule { Name = "Sand", MinHeight = 0f, MaxHeight = 6f, HeightFalloff = 3f, MaxSlope = 15f, SlopeFalloff = 5f, NoiseAmount = 0.3f, NoiseScale = 20f },
                new PaintRule { Name = "Snow", MinHeight = 220f, MaxHeight = 10000f, HeightFalloff = 40f, MaxSlope = 40f, SlopeFalloff = 10f, NoiseAmount = 0.4f, NoiseScale = 25f },
                new PaintRule { Name = "Rock", MinSlope = 32f, SlopeFalloff = 8f, NoiseAmount = 0.2f, NoiseScale = 15f },
            };
        }
    }
}
