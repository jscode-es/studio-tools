using System;
using System.Collections.Generic;
using System.Text;

namespace Studio.Editor.Modules.PhysicsTools
{
    /// <summary>What a layer preset wants. Plain data, so the plan can be built and tested without Unity.</summary>
    public sealed class LayerPresetData
    {
        /// <summary>
        /// A name per layer (32 entries). <c>null</c> leaves the layer alone, an empty string clears it, anything else
        /// names it. Layers 0 to 7 belong to Unity and are never changed.
        /// </summary>
        public string[] Names { get; } = new string[CollisionMatrix.LayerCount];

        public CollisionMatrix Matrix { get; set; } = CollisionMatrix.AllCollide();
    }

    /// <summary>How one layer name changes.</summary>
    public enum LayerChangeKind
    {
        Add,
        Rename,
        Clear
    }

    /// <summary>One layer whose name changes.</summary>
    public sealed class LayerChange
    {
        public LayerChange(int index, string from, string to, LayerChangeKind kind)
        {
            Index = index;
            From = from;
            To = to;
            Kind = kind;
        }

        public int Index { get; }

        public string From { get; }

        public string To { get; }

        public LayerChangeKind Kind { get; }
    }

    /// <summary>
    /// What applying a layer preset would do to the project: which layers are named or renamed, which collision pairs flip,
    /// what to be careful about and what makes it impossible. It is built before anything is changed, so the window can
    /// show it and ask.
    /// </summary>
    public sealed class LayerPlan
    {
        public const int FirstUserLayer = 8;

        private readonly List<LayerChange> _layers = new List<LayerChange>();
        private readonly List<MatrixChange> _matrix = new List<MatrixChange>();
        private readonly List<string> _warnings = new List<string>();
        private readonly List<string> _errors = new List<string>();

        public IReadOnlyList<LayerChange> Layers => _layers;

        public IReadOnlyList<MatrixChange> Matrix => _matrix;

        public IReadOnlyList<string> Warnings => _warnings;

        /// <summary>Problems that stop the preset from being applied.</summary>
        public IReadOnlyList<string> Errors => _errors;

        public bool HasChanges => _layers.Count > 0 || _matrix.Count > 0;

        public bool CanApply => _errors.Count == 0 && HasChanges;

        public static LayerPlan Build(IReadOnlyList<string> currentNames, CollisionMatrix currentMatrix, LayerPresetData preset)
        {
            var plan = new LayerPlan();
            var finalNames = new string[CollisionMatrix.LayerCount];
            for (var i = 0; i < CollisionMatrix.LayerCount; i++)
            {
                finalNames[i] = i < currentNames.Count && currentNames[i] != null ? currentNames[i] : string.Empty;
            }

            for (var i = 0; i < CollisionMatrix.LayerCount; i++)
            {
                var wanted = preset.Names[i];
                if (wanted == null)
                {
                    continue;
                }

                if (i < FirstUserLayer)
                {
                    if (!string.Equals(wanted, finalNames[i], StringComparison.Ordinal))
                    {
                        plan._warnings.Add("Layer " + i + " belongs to Unity, so the preset's name for it is ignored.");
                    }

                    continue;
                }

                var name = wanted.Trim();
                if (wanted.Length > 0 && name.Length == 0)
                {
                    plan._errors.Add("Layer " + i + " has a name made only of spaces.");
                    continue;
                }

                var current = finalNames[i];
                if (string.Equals(current, name, StringComparison.Ordinal))
                {
                    continue;
                }

                if (name.Length == 0)
                {
                    plan._layers.Add(new LayerChange(i, current, string.Empty, LayerChangeKind.Clear));
                    plan._warnings.Add("Layer " + i + " '" + current + "' is cleared: objects on it fall back to an unnamed layer.");
                }
                else if (current.Length == 0)
                {
                    plan._layers.Add(new LayerChange(i, current, name, LayerChangeKind.Add));
                }
                else
                {
                    plan._layers.Add(new LayerChange(i, current, name, LayerChangeKind.Rename));
                    plan._warnings.Add("Layer " + i + " '" + current + "' becomes '" + name + "': every object, prefab and script that uses it will change meaning.");
                }

                finalNames[i] = name;
            }

            plan.CheckDuplicates(finalNames);

            plan._matrix.AddRange(CollisionMatrix.Diff(currentMatrix, preset.Matrix));
            if (plan._matrix.Count > 0)
            {
                plan._warnings.Add(plan._matrix.Count + " collision pair(s) change. Existing objects will start or stop colliding.");
            }

            return plan;
        }

        /// <summary>Layer names are checked as they would be after the change: a name used by two layers cannot be looked up.</summary>
        private void CheckDuplicates(string[] finalNames)
        {
            var seen = new Dictionary<string, int>(StringComparer.Ordinal);
            for (var i = 0; i < finalNames.Length; i++)
            {
                if (string.IsNullOrEmpty(finalNames[i]))
                {
                    continue;
                }

                if (seen.TryGetValue(finalNames[i], out var first))
                {
                    _errors.Add("Layers " + first + " and " + i + " would both be called '" + finalNames[i] + "'.");
                }
                else
                {
                    seen[finalNames[i]] = i;
                }
            }
        }

        /// <summary>The plan as lines for the window: one per layer change, then the pairs (up to <paramref name="maxPairs"/>), then warnings.</summary>
        public string Describe(Func<int, string> layerName, int maxPairs)
        {
            var builder = new StringBuilder();
            for (var i = 0; i < _layers.Count; i++)
            {
                var change = _layers[i];
                switch (change.Kind)
                {
                    case LayerChangeKind.Add:
                        builder.Append("+ Layer ").Append(change.Index).Append(": name it '").Append(change.To).Append("'\n");
                        break;
                    case LayerChangeKind.Rename:
                        builder.Append("~ Layer ").Append(change.Index).Append(": '").Append(change.From).Append("' -> '").Append(change.To).Append("'\n");
                        break;
                    default:
                        builder.Append("- Layer ").Append(change.Index).Append(": clear '").Append(change.From).Append("'\n");
                        break;
                }
            }

            for (var i = 0; i < _matrix.Count && i < maxPairs; i++)
            {
                var pair = _matrix[i];
                builder.Append(pair.Collide ? "  collide: " : "  ignore:  ")
                    .Append(layerName(pair.A)).Append(" / ").Append(layerName(pair.B)).Append('\n');
            }

            if (_matrix.Count > maxPairs)
            {
                builder.Append("  ... and ").Append(_matrix.Count - maxPairs).Append(" more pair(s)\n");
            }

            return builder.ToString().TrimEnd();
        }
    }
}
