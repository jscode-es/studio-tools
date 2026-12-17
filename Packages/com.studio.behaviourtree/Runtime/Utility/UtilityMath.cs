using System;
using System.Collections.Generic;
using UnityEngine;

namespace Studio.Runtime.AI.BehaviourTree
{
    public enum BtCompare
    {
        Less,
        LessOrEqual,
        Equal,
        NotEqual,
        GreaterOrEqual,
        Greater,
    }

    /// <summary>The small calculations behind the utility nodes, as plain functions so they can be tested.</summary>
    public static class BtUtilityMath
    {
        public static bool Compare(BtCompare comparison, float value, float reference)
        {
            switch (comparison)
            {
                case BtCompare.Less:
                    return value < reference;
                case BtCompare.LessOrEqual:
                    return value <= reference || Mathf.Approximately(value, reference);
                case BtCompare.Equal:
                    return Mathf.Approximately(value, reference);
                case BtCompare.NotEqual:
                    return !Mathf.Approximately(value, reference);
                case BtCompare.GreaterOrEqual:
                    return value >= reference || Mathf.Approximately(value, reference);
                case BtCompare.Greater:
                    return value > reference;
                default:
                    return false;
            }
        }

        public static string Symbol(BtCompare comparison)
        {
            switch (comparison)
            {
                case BtCompare.Less:
                    return "<";
                case BtCompare.LessOrEqual:
                    return "<=";
                case BtCompare.Equal:
                    return "==";
                case BtCompare.NotEqual:
                    return "!=";
                case BtCompare.GreaterOrEqual:
                    return ">=";
                default:
                    return ">";
            }
        }

        /// <summary>A roll between 0 and 1 succeeds when it is below the probability. A probability of 1 always succeeds, even for a roll of exactly 1.</summary>
        public static bool Chance(float probability, float roll)
        {
            var clamped = Mathf.Clamp01(probability);
            return clamped >= 1f || roll < clamped;
        }

        /// <summary>Fills a list with 0..count-1 in a random order (Fisher-Yates).</summary>
        public static void Shuffle(List<int> order, int count, System.Random random)
        {
            order.Clear();
            for (var i = 0; i < count; i++)
            {
                order.Add(i);
            }

            for (var i = count - 1; i > 0; i--)
            {
                var j = random.Next(i + 1);
                var swap = order[i];
                order[i] = order[j];
                order[j] = swap;
            }
        }

        /// <summary>True when a node that started at <paramref name="startedAt"/> has run for <paramref name="seconds"/> or more.</summary>
        public static bool TimedOut(float startedAt, float now, float seconds)
        {
            return seconds > 0f && now - startedAt >= seconds;
        }

        /// <summary>True when every attempt has been used.</summary>
        public static bool OutOfAttempts(int failures, int attempts)
        {
            return attempts > 0 && failures >= attempts;
        }
    }
}
