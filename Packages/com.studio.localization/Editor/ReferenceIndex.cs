using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Studio.Editor.Modules.Localization
{
    /// <summary>
    /// What the project's scenes, prefabs, assets and scripts refer to. A key that nothing refers to by id or by
    /// name is very likely unused. It is a search over text, so a key built in code ("menu_" + name) is invisible to
    /// it: the window words the result as "appears unused".
    /// </summary>
    public sealed class ReferenceIndex
    {
        private static readonly Regex s_keyId = new Regex(@"m_KeyId:\s*(-?\d+)", RegexOptions.Compiled);
        private static readonly Regex s_keyName = new Regex(@"m_Key:[ \t]*([^\r\n]*)", RegexOptions.Compiled);
        private static readonly Regex s_literal = new Regex("\"((?:[^\"\\\\\\r\\n]|\\\\.)*)\"", RegexOptions.Compiled);

        private readonly HashSet<long> _ids = new HashSet<long>();
        private readonly HashSet<string> _names = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>Reads the references of a Unity YAML file (scene, prefab or asset).</summary>
        public void AddYaml(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            foreach (Match match in s_keyId.Matches(text))
            {
                if (long.TryParse(match.Groups[1].Value, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var id) && id != 0)
                {
                    _ids.Add(id);
                }
            }

            foreach (Match match in s_keyName.Matches(text))
            {
                var name = Unquote(match.Groups[1].Value.Trim());
                if (name.Length > 0)
                {
                    _names.Add(name);
                }
            }
        }

        /// <summary>Reads the string literals of a script.</summary>
        public void AddCode(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            foreach (Match match in s_literal.Matches(text))
            {
                var literal = match.Groups[1].Value;
                if (literal.Length > 0)
                {
                    _names.Add(literal);
                }
            }
        }

        public bool IsReferenced(string key, long id)
        {
            return (!string.IsNullOrEmpty(key) && _names.Contains(key)) || (id != 0 && _ids.Contains(id));
        }

        private static string Unquote(string value)
        {
            if (value.Length >= 2 && ((value[0] == '\'' && value[value.Length - 1] == '\'') || (value[0] == '"' && value[value.Length - 1] == '"')))
            {
                return value.Substring(1, value.Length - 2);
            }

            return value;
        }
    }
}
