using System;

namespace Studio.Editor.Modules.Workspace
{
    /// <summary>
    /// Recognizes the names that act as section headers in the hierarchy, such as <c>--- Environment ---</c> or
    /// <c>=== UI ===</c>. A header starts with at least two marker characters.
    /// </summary>
    public static class WorkspaceSeparator
    {
        public const string DefaultName = "--- Separator ---";
        public const int MinimumMarkers = 2;

        private static readonly char[] s_markers = { '-', '=', '_', '#', '*', '~' };

        /// <summary>True when the name is a header. <paramref name="title"/> is the text between the markers, and may be empty.</summary>
        public static bool TryParse(string name, out string title)
        {
            title = string.Empty;
            if (string.IsNullOrWhiteSpace(name))
            {
                return false;
            }

            var text = name.Trim();
            var start = 0;
            var markers = 0;
            while (start < text.Length && (IsMarker(text[start]) || text[start] == ' '))
            {
                if (text[start] != ' ')
                {
                    markers++;
                }

                start++;
            }

            if (markers < MinimumMarkers)
            {
                return false;
            }

            var end = text.Length;
            while (end > start && (IsMarker(text[end - 1]) || text[end - 1] == ' '))
            {
                end--;
            }

            title = text.Substring(start, end - start).Trim();
            return true;
        }

        public static string MakeName(string title)
        {
            return string.IsNullOrWhiteSpace(title) ? DefaultName : "--- " + title.Trim() + " ---";
        }

        private static bool IsMarker(char character)
        {
            return Array.IndexOf(s_markers, character) >= 0;
        }
    }
}
