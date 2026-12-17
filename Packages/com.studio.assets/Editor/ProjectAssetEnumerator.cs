using System;
using System.Collections.Generic;
using System.IO;

namespace Studio.Editor.Modules.AssetValidator
{
    /// <summary>Lists the assets Unity imports under a folder, skipping what the editor itself ignores.</summary>
    internal static class ProjectAssetEnumerator
    {
        /// <summary>Asset paths (<c>Assets/...</c>) of every file under the folder, sorted.</summary>
        internal static List<string> EnumerateAssets(string projectRoot, string folderAssetPath)
        {
            var result = new List<string>();
            var pending = new Stack<string>();
            pending.Push(folderAssetPath);

            while (pending.Count > 0)
            {
                var current = pending.Pop();
                var absolute = Path.Combine(projectRoot, current);

                foreach (var directory in Directory.GetDirectories(absolute))
                {
                    var name = Path.GetFileName(directory);
                    if (IsHiddenByUnity(name))
                    {
                        continue;
                    }

                    pending.Push(current + "/" + name);
                }

                foreach (var file in Directory.GetFiles(absolute))
                {
                    var name = Path.GetFileName(file);
                    if (IsHiddenByUnity(name) || name.EndsWith(".meta", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    result.Add(current + "/" + name);
                }
            }

            result.Sort(StringComparer.OrdinalIgnoreCase);
            return result;
        }

        /// <summary>Names of the entries directly inside a folder that Unity shows.</summary>
        internal static List<string> GetVisibleEntryNames(string absoluteFolder)
        {
            var names = new List<string>();
            foreach (var entry in Directory.GetFileSystemEntries(absoluteFolder))
            {
                var name = Path.GetFileName(entry);
                if (!IsHiddenByUnity(name) && !name.EndsWith(".meta", StringComparison.OrdinalIgnoreCase))
                {
                    names.Add(name);
                }
            }

            return names;
        }

        private static bool IsHiddenByUnity(string name)
        {
            return name.StartsWith(".", StringComparison.Ordinal) || name.EndsWith("~", StringComparison.Ordinal);
        }
    }
}
