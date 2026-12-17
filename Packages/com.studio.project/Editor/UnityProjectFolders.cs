using System.IO;
using UnityEditor;

namespace Studio.Editor.Modules.ProjectSetup
{
    /// <summary>Reads and creates folders of the open Unity project. Paths are relative to <c>Assets</c>.</summary>
    internal static class UnityProjectFolders
    {
        public static FolderState GetState(string relativePath)
        {
            var assetPath = "Assets/" + relativePath;
            if (AssetDatabase.IsValidFolder(assetPath))
            {
                return FolderState.Present;
            }

            // The folder may exist on disk without being imported yet.
            var absolutePath = Path.Combine(GetProjectRoot(), assetPath);
            if (Directory.Exists(absolutePath))
            {
                return FolderState.Present;
            }

            return File.Exists(absolutePath) ? FolderState.Conflict : FolderState.Missing;
        }

        /// <summary>Creates the folder and any missing parent. Returns false when something is in the way.</summary>
        public static bool Ensure(string relativePath)
        {
            var current = "Assets";
            foreach (var segment in relativePath.Split('/'))
            {
                var next = current + "/" + segment;
                if (!AssetDatabase.IsValidFolder(next)
                    && string.IsNullOrEmpty(AssetDatabase.CreateFolder(current, segment)))
                {
                    return false;
                }

                current = next;
            }

            return true;
        }

        private static string GetProjectRoot()
        {
            return Directory.GetParent(UnityEngine.Application.dataPath).FullName;
        }
    }
}
