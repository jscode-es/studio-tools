using System;
using System.Collections.Generic;
using System.Text;

namespace Studio.Editor.Modules.AnimationTools
{
    /// <summary>What the name of a state suggests about its clip.</summary>
    public enum LoopExpectation
    {
        /// <summary>The name says nothing, or says both.</summary>
        None,

        /// <summary>A state that stays on, like Idle or Run: its clip should loop.</summary>
        Loop,

        /// <summary>A state that plays once, like Jump or Attack: its clip should not loop.</summary>
        OneShot
    }

    /// <summary>Guesses, from a state name, whether its clip should loop. It is a hint, never a rule.</summary>
    public static class LoopNames
    {
        private static readonly HashSet<string> s_loop = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "idle", "walk", "run", "sprint", "jog", "loop", "swim", "fly", "hover", "crouch", "crawl", "strafe", "locomotion", "breathe"
        };

        private static readonly HashSet<string> s_oneShot = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "jump", "attack", "hit", "hurt", "die", "death", "dead", "land", "roll", "dodge", "shoot", "fire", "reload",
            "throw", "punch", "kick", "slash", "cast", "swing", "equip", "unequip", "draw", "sheathe", "interact"
        };

        private static readonly HashSet<string> s_placeholder = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "empty", "none", "nothing", "null", "blank", "default", "entry", "exit"
        };

        public static LoopExpectation Expect(string stateName)
        {
            var loop = false;
            var oneShot = false;
            foreach (var word in Words(stateName))
            {
                loop |= s_loop.Contains(word);
                oneShot |= s_oneShot.Contains(word);
            }

            if (loop == oneShot)
            {
                return LoopExpectation.None;
            }

            return loop ? LoopExpectation.Loop : LoopExpectation.OneShot;
        }

        /// <summary>True for names like Empty or None: states that are meant to have no clip.</summary>
        public static bool IsPlaceholder(string stateName)
        {
            foreach (var word in Words(stateName))
            {
                if (s_placeholder.Contains(word))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Splits "RunJump_01" or "run jump" into lowercase words: run, jump.</summary>
        public static List<string> Words(string name)
        {
            var words = new List<string>();
            if (string.IsNullOrEmpty(name))
            {
                return words;
            }

            var current = new StringBuilder();
            for (var i = 0; i < name.Length; i++)
            {
                var c = name[i];
                if (!char.IsLetter(c))
                {
                    Flush(words, current);
                    continue;
                }

                if (char.IsUpper(c) && current.Length > 0 && char.IsLower(current[current.Length - 1]))
                {
                    Flush(words, current);
                }

                current.Append(char.ToLowerInvariant(c));
            }

            Flush(words, current);
            return words;
        }

        private static void Flush(List<string> words, StringBuilder current)
        {
            if (current.Length > 0)
            {
                words.Add(current.ToString());
                current.Length = 0;
            }
        }
    }
}
