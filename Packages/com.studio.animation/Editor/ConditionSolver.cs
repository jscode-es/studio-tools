using System;
using System.Collections.Generic;

namespace Studio.Editor.Modules.AnimationTools
{
    /// <summary>Decides whether the conditions of one transition can ever be true together.</summary>
    public static class ConditionSolver
    {
        /// <summary>
        /// Returns the name of the first parameter whose conditions contradict each other (for example
        /// "Speed greater than 5" together with "Speed less than 3"), or null when every parameter can be satisfied.
        /// </summary>
        public static string FindContradiction(IReadOnlyList<ConditionModel> conditions, IReadOnlyList<ParameterModel> parameters)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < conditions.Count; i++)
            {
                var name = conditions[i].Parameter;
                if (!seen.Add(name))
                {
                    continue;
                }

                var kind = KindOf(parameters, name);
                if (!CanBeSatisfied(conditions, name, kind))
                {
                    return name;
                }
            }

            return null;
        }

        private static bool CanBeSatisfied(IReadOnlyList<ConditionModel> conditions, string name, ParameterKind kind)
        {
            var wantsTrue = false;
            var wantsFalse = false;
            var equals = new List<float>();
            var notEquals = new List<float>();
            var lower = float.NegativeInfinity;
            var upper = float.PositiveInfinity;

            for (var i = 0; i < conditions.Count; i++)
            {
                var condition = conditions[i];
                if (condition.Parameter != name)
                {
                    continue;
                }

                switch (condition.Mode)
                {
                    case ConditionMode.If:
                        wantsTrue = true;
                        break;
                    case ConditionMode.IfNot:
                        wantsFalse = true;
                        break;
                    case ConditionMode.Greater:
                        lower = Math.Max(lower, condition.Threshold);
                        break;
                    case ConditionMode.Less:
                        upper = Math.Min(upper, condition.Threshold);
                        break;
                    case ConditionMode.Equals:
                        equals.Add(condition.Threshold);
                        break;
                    default:
                        notEquals.Add(condition.Threshold);
                        break;
                }
            }

            if (wantsTrue && wantsFalse)
            {
                return false;
            }

            if (equals.Count > 0)
            {
                var value = equals[0];
                for (var i = 1; i < equals.Count; i++)
                {
                    if (equals[i] != value)
                    {
                        return false;
                    }
                }

                return !notEquals.Contains(value) && value > lower && value < upper;
            }

            if (kind == ParameterKind.Int)
            {
                return HasFreeInteger(lower, upper, notEquals);
            }

            return lower < upper;
        }

        private static bool HasFreeInteger(float lower, float upper, List<float> excluded)
        {
            var first = float.IsNegativeInfinity(lower) ? -1000000f : (float)Math.Floor(lower) + 1f;
            var last = float.IsPositiveInfinity(upper) ? 1000000f : (float)Math.Ceiling(upper) - 1f;
            if (first > last)
            {
                return false;
            }

            var count = last - first + 1f;
            if (count > excluded.Count)
            {
                return true;
            }

            for (var candidate = first; candidate <= last; candidate += 1f)
            {
                if (!excluded.Contains(candidate))
                {
                    return true;
                }
            }

            return false;
        }

        private static ParameterKind KindOf(IReadOnlyList<ParameterModel> parameters, string name)
        {
            for (var i = 0; i < parameters.Count; i++)
            {
                if (parameters[i].Name == name)
                {
                    return parameters[i].Kind;
                }
            }

            return ParameterKind.Float;
        }
    }
}
