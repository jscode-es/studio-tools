using System;
using System.Collections.Generic;

namespace Studio.Editor.Modules.Workspace
{
    /// <summary>Small list operations behind the favorites and the recent scenes.</summary>
    public static class WorkspaceLists
    {
        public const int RecentCapacity = 8;

        /// <summary>Adds the item at the end, or removes it when it is already there. Returns true when it was added.</summary>
        public static bool Toggle(List<string> list, string item)
        {
            if (list == null)
            {
                throw new ArgumentNullException(nameof(list));
            }

            if (string.IsNullOrEmpty(item))
            {
                return false;
            }

            var index = list.IndexOf(item);
            if (index >= 0)
            {
                list.RemoveAt(index);
                return false;
            }

            list.Add(item);
            return true;
        }

        /// <summary>Puts the item first, removing an older copy, and keeps at most <paramref name="capacity"/> items.</summary>
        public static void PushRecent(List<string> list, string item, int capacity = RecentCapacity)
        {
            if (list == null)
            {
                throw new ArgumentNullException(nameof(list));
            }

            if (string.IsNullOrEmpty(item))
            {
                return;
            }

            list.Remove(item);
            list.Insert(0, item);
            if (capacity > 0 && list.Count > capacity)
            {
                list.RemoveRange(capacity, list.Count - capacity);
            }
        }

        /// <summary>Moves the item by <paramref name="offset"/> places (negative is up). Returns false when it cannot move.</summary>
        public static bool Move(List<string> list, string item, int offset)
        {
            if (list == null)
            {
                throw new ArgumentNullException(nameof(list));
            }

            var from = list.IndexOf(item);
            var to = from + offset;
            if (from < 0 || to < 0 || to >= list.Count || offset == 0)
            {
                return false;
            }

            list.RemoveAt(from);
            list.Insert(to, item);
            return true;
        }
    }

    /// <summary>Filters and orders the scene paths of the project.</summary>
    public static class WorkspaceSceneFilter
    {
        /// <summary>The scenes whose path contains every word of the filter, sorted by scene name.</summary>
        public static List<string> Filter(IEnumerable<string> paths, string filter)
        {
            var words = string.IsNullOrWhiteSpace(filter)
                ? Array.Empty<string>()
                : filter.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

            var result = new List<string>();
            if (paths == null)
            {
                return result;
            }

            foreach (var path in paths)
            {
                if (string.IsNullOrEmpty(path))
                {
                    continue;
                }

                var matches = true;
                foreach (var word in words)
                {
                    if (path.IndexOf(word, StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        matches = false;
                        break;
                    }
                }

                if (matches)
                {
                    result.Add(path);
                }
            }

            result.Sort((a, b) =>
            {
                var byName = string.Compare(NameOf(a), NameOf(b), StringComparison.OrdinalIgnoreCase);
                return byName != 0 ? byName : string.CompareOrdinal(a, b);
            });
            return result;
        }

        /// <summary>"Assets/Scenes/Level 1.unity" is "Level 1".</summary>
        public static string NameOf(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return string.Empty;
            }

            var slash = path.LastIndexOf('/');
            var name = slash >= 0 ? path.Substring(slash + 1) : path;
            var dot = name.LastIndexOf('.');
            return dot > 0 ? name.Substring(0, dot) : name;
        }

        public static string FolderOf(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return string.Empty;
            }

            var slash = path.LastIndexOf('/');
            return slash > 0 ? path.Substring(0, slash) : string.Empty;
        }
    }
}
