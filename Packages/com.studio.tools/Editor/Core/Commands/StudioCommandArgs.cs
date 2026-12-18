using System;
using System.Collections.Generic;
using System.Text;

namespace Studio.Editor.Core
{
    /// <summary>
    /// Reads the arguments of a command from a line of text: <c>name=value</c>, <c>--name=value</c> or a bare <c>--flag</c>
    /// (which means true). A value with spaces goes between double quotes, with <c>\"</c> and <c>\\</c> as escapes.
    /// Names are not case sensitive and <c>_</c> counts as <c>-</c>, so <c>dry_run</c> and <c>dry-run</c> are the same.
    /// </summary>
    public static class StudioCommandArgs
    {
        public static string NormalizeName(string name)
        {
            return string.IsNullOrEmpty(name) ? string.Empty : name.Trim().ToLowerInvariant().Replace('_', '-');
        }

        /// <summary>The value ready to put after <c>name=</c>: between quotes when it has spaces, quotes or backslashes.</summary>
        public static string Quote(string value)
        {
            var text = value ?? string.Empty;
            if (text.Length > 0 && text.IndexOfAny(new[] { ' ', '\t', '"', '\\' }) < 0)
            {
                return text;
            }

            return "\"" + text.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
        }

        /// <summary>False, with a message that says what is wrong, when the line cannot be read.</summary>
        public static bool TryParse(string line, out Dictionary<string, string> values, out string error)
        {
            values = new Dictionary<string, string>(StringComparer.Ordinal);
            error = string.Empty;

            if (string.IsNullOrWhiteSpace(line))
            {
                return true;
            }

            var position = 0;
            while (true)
            {
                SkipSpaces(line, ref position);
                if (position >= line.Length)
                {
                    return true;
                }

                var nameStart = position;
                while (position < line.Length && !char.IsWhiteSpace(line[position]) && line[position] != '=')
                {
                    position++;
                }

                var rawName = line.Substring(nameStart, position - nameStart);
                var isFlag = rawName.StartsWith("--", StringComparison.Ordinal);
                var name = NormalizeName(isFlag ? rawName.Substring(2) : rawName);
                if (name.Length == 0)
                {
                    error = "An argument has no name near '" + Excerpt(line, nameStart) + "'. Use name=value.";
                    return false;
                }

                if (position < line.Length && line[position] == '=')
                {
                    position++;
                    if (!TryReadValue(line, ref position, out var value, out error))
                    {
                        return false;
                    }

                    values[name] = value;
                    continue;
                }

                if (!isFlag)
                {
                    error = "'" + rawName + "' has no value. Use " + rawName + "=value.";
                    return false;
                }

                values[name] = "true";
            }
        }

        private static bool TryReadValue(string line, ref int position, out string value, out string error)
        {
            error = string.Empty;
            if (position < line.Length && line[position] == '"')
            {
                position++;
                var builder = new StringBuilder();
                while (position < line.Length)
                {
                    var c = line[position++];
                    if (c == '\\' && position < line.Length && (line[position] == '"' || line[position] == '\\'))
                    {
                        builder.Append(line[position++]);
                    }
                    else if (c == '"')
                    {
                        value = builder.ToString();
                        return true;
                    }
                    else
                    {
                        builder.Append(c);
                    }
                }

                value = string.Empty;
                error = "A quoted value is missing its closing quote.";
                return false;
            }

            var start = position;
            while (position < line.Length && !char.IsWhiteSpace(line[position]))
            {
                position++;
            }

            value = line.Substring(start, position - start);
            return true;
        }

        private static void SkipSpaces(string line, ref int position)
        {
            while (position < line.Length && char.IsWhiteSpace(line[position]))
            {
                position++;
            }
        }

        private static string Excerpt(string line, int start)
        {
            var length = Math.Min(12, line.Length - start);
            return line.Substring(start, length);
        }
    }
}
