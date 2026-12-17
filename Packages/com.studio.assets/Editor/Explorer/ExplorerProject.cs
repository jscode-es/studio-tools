using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;

namespace Studio.Editor.Modules.ProjectExplorer
{
    /// <summary>The Unity side of the Project Explorer: which assets exist, what they use, how big they are and what they contain.</summary>
    internal static class ExplorerProject
    {
        private static string ProjectRoot => Directory.GetParent(Application.dataPath).FullName;

        /// <summary>Every asset file in <c>Assets/</c>, the way Unity sees them: no folders, no .meta files, no hidden names.</summary>
        internal static List<string> EnumerateAssets()
        {
            var result = new List<string>();
            var pending = new Stack<string>();
            pending.Push("Assets");

            while (pending.Count > 0)
            {
                var current = pending.Pop();
                var absolute = Path.Combine(ProjectRoot, current);
                if (!Directory.Exists(absolute))
                {
                    continue;
                }

                foreach (var directory in Directory.GetDirectories(absolute))
                {
                    var name = Path.GetFileName(directory);
                    if (!IsHidden(name))
                    {
                        pending.Push(current + "/" + name);
                    }
                }

                foreach (var file in Directory.GetFiles(absolute))
                {
                    var name = Path.GetFileName(file);
                    if (!IsHidden(name) && !name.EndsWith(".meta", StringComparison.OrdinalIgnoreCase))
                    {
                        result.Add(current + "/" + name);
                    }
                }
            }

            result.Sort(StringComparer.OrdinalIgnoreCase);
            return result;
        }

        internal static IEnumerable<string> Dependencies(string assetPath)
        {
            return AssetDatabase.GetDependencies(assetPath, false);
        }

        /// <summary>The scenes the build starts from: the enabled ones in Build Settings, or every scene when the setting says so.</summary>
        internal static List<string> SceneRoots(IReadOnlyList<string> assets, bool everySceneIsUsed)
        {
            var roots = new List<string>();
            if (everySceneIsUsed)
            {
                foreach (var path in assets)
                {
                    if (path.EndsWith(".unity", StringComparison.OrdinalIgnoreCase))
                    {
                        roots.Add(path);
                    }
                }

                return roots;
            }

            foreach (var scene in EditorBuildSettings.scenes)
            {
                if (scene.enabled && !string.IsNullOrEmpty(scene.path))
                {
                    roots.Add(scene.path);
                }
            }

            return roots;
        }

        internal static long SizeOf(string assetPath)
        {
            try
            {
                var info = new FileInfo(Path.Combine(ProjectRoot, assetPath));
                return info.Exists ? info.Length : 0L;
            }
            catch (IOException)
            {
                return 0L;
            }
        }

        /// <summary>A hash of the content of a file, or null when it cannot be read.</summary>
        internal static string HashOf(string assetPath)
        {
            try
            {
                using (var stream = File.OpenRead(Path.Combine(ProjectRoot, assetPath)))
                using (var sha = SHA256.Create())
                {
                    return BitConverter.ToString(sha.ComputeHash(stream));
                }
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                return null;
            }
        }

        internal static bool Trash(string assetPath) => AssetDatabase.MoveAssetToTrash(assetPath);

        internal static void Ping(string assetPath)
        {
            var asset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(assetPath);
            if (asset != null)
            {
                Selection.activeObject = asset;
                EditorGUIUtility.PingObject(asset);
            }
        }

        private static bool IsHidden(string name)
        {
            return name.StartsWith(".", StringComparison.Ordinal) || name.EndsWith("~", StringComparison.Ordinal);
        }
    }
}
