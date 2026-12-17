using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Studio.Editor.Core
{
    /// <summary>The few file operations the documentation index needs, so tests can use memory instead of the disk.</summary>
    public interface IDocFileSystem
    {
        bool FileExists(string path);

        string ReadAllText(string path);

        /// <summary>Full paths of the files of <paramref name="directory"/> that match <paramref name="searchPattern"/>, sorted by name. Empty when the folder does not exist.</summary>
        IReadOnlyList<string> ListFiles(string directory, string searchPattern);
    }

    public sealed class DiskDocFileSystem : IDocFileSystem
    {
        public bool FileExists(string path) => File.Exists(path);

        public string ReadAllText(string path) => File.ReadAllText(path);

        public IReadOnlyList<string> ListFiles(string directory, string searchPattern)
        {
            if (!Directory.Exists(directory))
            {
                return new string[0];
            }

            return Directory.GetFiles(directory, searchPattern)
                .OrderBy(path => Path.GetFileName(path), System.StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
    }
}
