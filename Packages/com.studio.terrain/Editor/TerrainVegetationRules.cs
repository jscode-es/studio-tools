using System;
using System.Collections.Generic;
using UnityEngine;

namespace Studio.Editor.Modules.TerrainToolkit
{
    /// <summary>One kind of vegetation: which prefab, how many, and where it grows by height and slope.</summary>
    [Serializable]
    public sealed class VegetationRule
    {
        public string Name = "Trees";

        [Tooltip("The tree or bush. Any prefab with a mesh works; a prefab with a LOD Group gets level of detail.")]
        public GameObject Prefab;

        [Min(0f)]
        [Tooltip("Instances per 1000 square metres on ground that fully matches the rule.")]
        public float Density = 5f;

        [Tooltip("Lowest height where it grows, in metres.")]
        public float MinHeight;

        [Tooltip("Highest height where it grows, in metres.")]
        public float MaxHeight = 10000f;

        [Min(0f)]
        [Tooltip("Metres over which the chance fades out beyond the height band.")]
        public float HeightFalloff = 10f;

        [Range(0f, 90f)]
        public float MinSlope;

        [Range(0f, 90f)]
        [Tooltip("Steepest ground where it grows, in degrees.")]
        public float MaxSlope = 30f;

        [Min(0f)]
        [Tooltip("Degrees over which the chance fades out beyond the slope range.")]
        public float SlopeFalloff = 8f;

        [Min(0.01f)]
        public float ScaleMin = 0.8f;

        [Min(0.01f)]
        public float ScaleMax = 1.3f;

        [Min(0f)]
        [Tooltip("Closest two instances of this rule may be, in metres. 0 allows any distance.")]
        public float MinDistance = 2f;

        [Range(0f, 1f)]
        [Tooltip("Groups the instances into clumps with clearings between them. 0 spreads them evenly.")]
        public float ClusterAmount = 0.5f;

        [Min(0.1f)]
        [Tooltip("Size of the clumps, in metres.")]
        public float ClusterScale = 40f;

        public VegetationRuleData ToData()
        {
            return new VegetationRuleData(
                Density, MinHeight, MaxHeight, HeightFalloff, MinSlope, MaxSlope, SlopeFalloff,
                ScaleMin, ScaleMax, MinDistance, ClusterAmount, ClusterScale);
        }
    }

    /// <summary>
    /// The vegetation rules of a terrain style, shared by the team as an asset. Rules earlier in the list get their
    /// instances first, so they win when the instance limit is reached.
    /// </summary>
    [CreateAssetMenu(fileName = "TerrainVegetationRules", menuName = "Studio/Terrain/Vegetation Rules")]
    public sealed class TerrainVegetationRules : ScriptableObject
    {
        public const int MaxPrototypes = 32;
        public const int DefaultMaxInstances = 50000;

        [SerializeField]
        private int _seed = 1;

        [Tooltip("Most instances placed in one run. Keep it moderate: every tree costs rendering time.")]
        [Range(100, VegetationScatter.HardMaxInstances)]
        [SerializeField]
        private int _maxInstances = DefaultMaxInstances;

        [Tooltip("Remove the trees that are already on the terrain before placing the new ones.")]
        [SerializeField]
        private bool _replaceExisting = true;

        [SerializeField]
        private List<VegetationRule> _rules = new List<VegetationRule>();

        public int Seed => _seed;

        public int MaxInstances => Mathf.Clamp(_maxInstances, 100, VegetationScatter.HardMaxInstances);

        public bool ReplaceExisting => _replaceExisting;

        public List<VegetationRule> Rules => _rules;

        /// <summary>The rules ready to calculate, in order.</summary>
        public List<VegetationRuleData> ToData()
        {
            var data = new List<VegetationRuleData>(_rules.Count);
            foreach (var rule in _rules)
            {
                data.Add(rule.ToData());
            }

            return data;
        }

        /// <summary>Problems that stop the scatter. Empty when the rules can be applied.</summary>
        public List<string> FindProblems()
        {
            var problems = new List<string>();
            if (_rules.Count == 0)
            {
                problems.Add("There are no rules.");
            }

            if (_rules.Count > MaxPrototypes)
            {
                problems.Add($"There are {_rules.Count} rules; keep them to {MaxPrototypes} or fewer.");
            }

            for (var i = 0; i < _rules.Count; i++)
            {
                var rule = _rules[i];
                var label = string.IsNullOrEmpty(rule.Name) ? $"Rule {i + 1}" : $"'{rule.Name}'";
                if (rule.Prefab == null)
                {
                    problems.Add($"{label} has no prefab.");
                }

                if (rule.MinHeight > rule.MaxHeight)
                {
                    problems.Add($"{label}: the lowest height is above the highest.");
                }

                if (rule.MinSlope > rule.MaxSlope)
                {
                    problems.Add($"{label}: the lowest slope is above the highest.");
                }

                if (rule.ScaleMin > rule.ScaleMax)
                {
                    problems.Add($"{label}: the smallest scale is above the largest.");
                }
            }

            return problems;
        }

        /// <summary>Fills the asset with a forest, bushes and rocks setup. The prefabs are left empty for the project to assign.</summary>
        public void ResetToDefaults()
        {
            _seed = 1;
            _maxInstances = DefaultMaxInstances;
            _replaceExisting = true;
            _rules = new List<VegetationRule>
            {
                new VegetationRule { Name = "Trees", Density = 6f, MinHeight = 4f, MaxHeight = 200f, HeightFalloff = 20f, MaxSlope = 28f, MinDistance = 3f, ClusterAmount = 0.6f, ClusterScale = 50f },
                new VegetationRule { Name = "Bushes", Density = 12f, MinHeight = 2f, MaxHeight = 150f, HeightFalloff = 15f, MaxSlope = 35f, ScaleMin = 0.7f, ScaleMax = 1.2f, MinDistance = 1.5f, ClusterAmount = 0.7f, ClusterScale = 25f },
                new VegetationRule { Name = "Rocks", Density = 1.5f, MinHeight = 0f, MaxHeight = 10000f, MaxSlope = 60f, ScaleMin = 0.6f, ScaleMax = 1.8f, MinDistance = 5f, ClusterAmount = 0.3f, ClusterScale = 60f },
            };
        }
    }
}
