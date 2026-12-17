using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Studio.Editor.Modules.LevelDesign
{
    /// <summary>Finds and creates the scene objects that hold the painted prefabs, one per layer path such as <c>Env/Rocks</c>.</summary>
    public static class PrefabContainers
    {
        public const string DefaultPath = "Painted";

        /// <summary>Cleans a path: trims names, drops empty ones and uses single slashes. An empty path becomes <see cref="DefaultPath"/>.</summary>
        public static string Normalize(string path)
        {
            var names = new List<string>();
            foreach (var part in (path ?? string.Empty).Split('/'))
            {
                var name = part.Trim();
                if (name.Length > 0)
                {
                    names.Add(name);
                }
            }

            return names.Count == 0 ? DefaultPath : string.Join("/", names);
        }

        /// <summary>The container for a path, or null if it does not exist yet. Does not create anything.</summary>
        public static Transform Find(string path)
        {
            Transform current = null;
            foreach (var name in Normalize(path).Split('/'))
            {
                current = FindChild(current, name);
                if (current == null)
                {
                    return null;
                }
            }

            return current;
        }

        /// <summary>The container for a path, creating the missing levels in the active scene with Undo.</summary>
        public static Transform GetOrCreate(string path)
        {
            Transform current = null;
            foreach (var name in Normalize(path).Split('/'))
            {
                var child = FindChild(current, name);
                if (child == null)
                {
                    var created = new GameObject(name);
                    Undo.RegisterCreatedObjectUndo(created, "Create prefab container");
                    if (current != null)
                    {
                        created.transform.SetParent(current, false);
                    }

                    child = created.transform;
                }

                current = child;
            }

            return current;
        }

        private static Transform FindChild(Transform parent, string name)
        {
            if (parent != null)
            {
                return parent.Find(name);
            }

            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (root.name == name)
                {
                    return root.transform;
                }
            }

            return null;
        }
    }
}
