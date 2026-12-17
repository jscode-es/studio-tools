using System;
using System.Collections.Generic;

namespace Studio.Editor.Modules.ProjectSetup
{
    /// <summary>
    /// A validated list of folders, relative to <c>Assets</c>, in tree order: every parent appears before its children.
    /// </summary>
    public sealed class ProjectStructureDefinition
    {
        private static readonly char[] s_invalidCharacters = { '\\', ':', '*', '?', '"', '<', '>', '|' };

        private ProjectStructureDefinition(List<string> folders)
        {
            Folders = folders;
        }

        /// <summary>Normalized folder paths using '/', without the <c>Assets/</c> prefix, parents included.</summary>
        public IReadOnlyList<string> Folders { get; }

        /// <summary>
        /// Builds a definition from user-provided paths. Invalid entries are skipped and described in
        /// <paramref name="errors"/>; the rest are normalized, de-duplicated (ignoring case) and expanded with their parents.
        /// </summary>
        public static ProjectStructureDefinition Create(IEnumerable<string> paths, out List<string> errors)
        {
            errors = new List<string>();
            var folders = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (paths != null)
            {
                foreach (var raw in paths)
                {
                    if (!TryNormalize(raw, out var normalized, out var error))
                    {
                        errors.Add(error);
                        continue;
                    }

                    var segments = normalized.Split('/');
                    var current = string.Empty;
                    foreach (var segment in segments)
                    {
                        current = current.Length == 0 ? segment : current + "/" + segment;
                        if (seen.Add(current))
                        {
                            folders.Add(current);
                        }
                    }
                }
            }

            return new ProjectStructureDefinition(folders);
        }

        private static bool TryNormalize(string raw, out string normalized, out string error)
        {
            normalized = null;

            if (string.IsNullOrWhiteSpace(raw))
            {
                error = "An empty folder path was ignored.";
                return false;
            }

            var path = raw.Trim().Replace('\\', '/').Trim('/');
            if (path.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase))
            {
                path = path.Substring("Assets/".Length);
            }

            if (path.Length == 0 || path.Equals("Assets", StringComparison.OrdinalIgnoreCase))
            {
                error = $"'{raw}' does not name a folder inside Assets.";
                return false;
            }

            foreach (var segment in path.Split('/'))
            {
                if (segment.Length == 0 || segment == "." || segment == "..")
                {
                    error = $"'{raw}' contains an empty or relative segment.";
                    return false;
                }

                if (segment.IndexOfAny(s_invalidCharacters) >= 0 || HasControlCharacter(segment))
                {
                    error = $"'{raw}' contains characters that are not allowed in a folder name.";
                    return false;
                }

                if (segment.EndsWith(".", StringComparison.Ordinal) || segment.EndsWith(" ", StringComparison.Ordinal))
                {
                    error = $"'{raw}': folder names cannot end with a dot or a space.";
                    return false;
                }
            }

            normalized = path;
            error = null;
            return true;
        }

        private static bool HasControlCharacter(string text)
        {
            foreach (var character in text)
            {
                if (char.IsControl(character))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
