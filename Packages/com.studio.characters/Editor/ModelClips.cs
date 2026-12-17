using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Studio.Editor.Modules.CharacterSetup
{
    /// <summary>One animation clip found in a model file.</summary>
    public sealed class ClipEntry
    {
        public string AssetPath;
        public AnimationClip Clip;

        /// <summary>The name after the studio convention.</summary>
        public string Name;

        public ClipRole Role;
    }

    /// <summary>Finds the animation clips in model files and tells what each one is for.</summary>
    public static class ModelClips
    {
        /// <summary>Every clip of one model file. The hidden preview clips Unity adds are left out.</summary>
        public static List<ClipEntry> Read(string modelPath)
        {
            var result = new List<ClipEntry>();
            var fileName = Path.GetFileNameWithoutExtension(modelPath);
            foreach (var clip in AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<AnimationClip>())
            {
                if (clip.name.StartsWith("__preview__", System.StringComparison.Ordinal))
                {
                    continue;
                }

                var name = ClipNamer.Clean(clip.name, fileName);
                result.Add(new ClipEntry
                {
                    AssetPath = modelPath,
                    Clip = clip,
                    Name = name,
                    Role = ClipRoleDetector.Detect(name),
                });
            }

            return result;
        }

        /// <summary>The model files directly or deeply inside a folder, in path order.</summary>
        public static List<string> ModelsInFolder(string folderPath)
        {
            var paths = new List<string>();
            if (string.IsNullOrEmpty(folderPath) || !AssetDatabase.IsValidFolder(folderPath))
            {
                return paths;
            }

            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { folderPath }))
            {
                paths.Add(AssetDatabase.GUIDToAssetPath(guid));
            }

            paths.Sort(System.StringComparer.OrdinalIgnoreCase);
            return paths;
        }

        /// <summary>The model itself plus every model in the animation folder, without repeating a file.</summary>
        public static List<string> Sources(string modelPath, string animationFolder)
        {
            var paths = new List<string>();
            if (!string.IsNullOrEmpty(modelPath))
            {
                paths.Add(modelPath);
            }

            foreach (var path in ModelsInFolder(animationFolder))
            {
                if (!paths.Contains(path))
                {
                    paths.Add(path);
                }
            }

            return paths;
        }

        /// <summary>The first clip of every role, in the order the files were given.</summary>
        public static Dictionary<ClipRole, AnimationClip> PickByRole(IEnumerable<ClipEntry> entries)
        {
            var picked = new Dictionary<ClipRole, AnimationClip>();
            foreach (var entry in entries)
            {
                if (entry.Role != ClipRole.Other && !picked.ContainsKey(entry.Role))
                {
                    picked.Add(entry.Role, entry.Clip);
                }
            }

            return picked;
        }
    }
}
