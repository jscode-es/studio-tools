using System;
using System.Collections.Generic;

namespace Studio.Editor.Modules.AnimationTools
{
    /// <summary>A setting a preset can turn on, turn off or leave as the file has it.</summary>
    public enum Choice
    {
        Keep,
        On,
        Off
    }

    /// <summary>One rule of an import preset: the clips whose name contains a word get these settings.</summary>
    [Serializable]
    public sealed class ClipImportRule
    {
        /// <summary>Words separated by commas, for example "idle, walk, run". A clip matches if its name contains any of them.</summary>
        public string NameContains = string.Empty;

        public Choice Loop = Choice.Keep;

        /// <summary>On bakes the root motion into the pose, so the character stays in place; Off keeps root motion.</summary>
        public Choice InPlace = Choice.Keep;
    }

    /// <summary>The settings chosen for one clip.</summary>
    public readonly struct ClipImportDecision
    {
        public ClipImportDecision(Choice loop, Choice inPlace)
        {
            Loop = loop;
            InPlace = inPlace;
        }

        public Choice Loop { get; }

        public Choice InPlace { get; }
    }

    public static class ClipImportRules
    {
        /// <summary>The first rule whose words appear in the clip name decides; with none, the defaults apply.</summary>
        public static ClipImportDecision Resolve(IReadOnlyList<ClipImportRule> rules, string clipName, Choice defaultLoop, Choice defaultInPlace)
        {
            if (rules != null && !string.IsNullOrEmpty(clipName))
            {
                for (var i = 0; i < rules.Count; i++)
                {
                    if (rules[i] != null && Matches(rules[i].NameContains, clipName))
                    {
                        return new ClipImportDecision(rules[i].Loop, rules[i].InPlace);
                    }
                }
            }

            return new ClipImportDecision(defaultLoop, defaultInPlace);
        }

        public static bool Matches(string words, string clipName)
        {
            if (string.IsNullOrWhiteSpace(words))
            {
                return false;
            }

            var parts = words.Split(',');
            for (var i = 0; i < parts.Length; i++)
            {
                var word = parts[i].Trim();
                if (word.Length > 0 && clipName.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
