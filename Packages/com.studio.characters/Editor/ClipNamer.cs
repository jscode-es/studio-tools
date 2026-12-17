using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Studio.Editor.Modules.CharacterSetup
{
    /// <summary>
    /// Gives clips names that follow the studio's convention: words in PascalCase joined by underscores
    /// ("walk forward" becomes Walk_Forward). Clips that came with a useless name, such as "mixamo.com" or
    /// "Take 001", take the name of the file instead.
    /// </summary>
    public static class ClipNamer
    {
        private static readonly HashSet<string> s_genericNames = new HashSet<string>
        {
            "mixamocom",
            "defaulttake",
            "unnamed",
            "animation",
            "animationclip",
            "anim",
            "clip",
            "action",
            "armatureaction",
            "newanimation",
        };

        /// <summary>The convention name for a clip. <paramref name="fileName"/> is used when the clip's own name says nothing.</summary>
        public static string Clean(string clipName, string fileName)
        {
            var name = StripRigPrefix(clipName ?? string.Empty);
            if (IsGeneric(name))
            {
                name = StripRigPrefix(Path.GetFileNameWithoutExtension(fileName ?? string.Empty));
            }

            return ToConvention(name);
        }

        /// <summary>Makes every name in the list unique by numbering repeats (Idle, Idle_2, Idle_3).</summary>
        public static List<string> MakeUnique(IReadOnlyList<string> names)
        {
            var result = new List<string>(names.Count);
            var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var name in names)
            {
                var candidate = name;
                var index = 2;
                while (!used.Add(candidate))
                {
                    candidate = name + "_" + index;
                    index++;
                }

                result.Add(candidate);
            }

            return result;
        }

        private static string StripRigPrefix(string name)
        {
            var bar = name.LastIndexOf('|');
            if (bar >= 0 && bar < name.Length - 1)
            {
                name = name.Substring(bar + 1);
            }

            var at = name.LastIndexOf('@');
            if (at >= 0 && at < name.Length - 1)
            {
                name = name.Substring(at + 1);
            }

            return name;
        }

        private static bool IsGeneric(string name)
        {
            var compact = new StringBuilder();
            foreach (var c in name)
            {
                if (char.IsLetterOrDigit(c))
                {
                    compact.Append(char.ToLowerInvariant(c));
                }
            }

            var text = compact.ToString();
            if (text.Length == 0 || s_genericNames.Contains(text))
            {
                return true;
            }

            // "Take 001", "take001".
            if (text.StartsWith("take", StringComparison.Ordinal))
            {
                for (var i = 4; i < text.Length; i++)
                {
                    if (!char.IsDigit(text[i]))
                    {
                        return false;
                    }
                }

                return true;
            }

            return false;
        }

        private static string ToConvention(string name)
        {
            var tokens = NameTokens.Split(name);
            if (tokens.Count == 0)
            {
                return "Clip";
            }

            var result = new StringBuilder();
            for (var i = 0; i < tokens.Count; i++)
            {
                if (i > 0)
                {
                    result.Append('_');
                }

                var token = tokens[i];
                result.Append(char.ToUpperInvariant(token[0]));
                if (token.Length > 1)
                {
                    result.Append(token.Substring(1).ToLowerInvariant());
                }
            }

            return result.ToString();
        }
    }
}
