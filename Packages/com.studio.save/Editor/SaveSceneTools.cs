using System.Collections.Generic;
using System.Text;
using Studio.Runtime.Save;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Studio.Editor.Modules.SaveSystem
{
    /// <summary>Finds the <see cref="Saveable"/> objects of the open scenes and repairs their ids.</summary>
    public static class SaveSceneTools
    {
        /// <summary>Every Saveable of the loaded scenes (inactive ones too), in a stable order: by scene, then by hierarchy path.</summary>
        public static List<Saveable> FindInOpenScenes()
        {
            var found = Object.FindObjectsByType<Saveable>(FindObjectsInactive.Include);
            var list = new List<Saveable>(found.Length);
            foreach (var saveable in found)
            {
                if (saveable != null && saveable.gameObject.scene.IsValid() && !EditorUtility.IsPersistent(saveable))
                {
                    list.Add(saveable);
                }
            }

            list.Sort((a, b) =>
            {
                var byScene = string.CompareOrdinal(a.gameObject.scene.path, b.gameObject.scene.path);
                if (byScene != 0)
                {
                    return byScene;
                }

                var byName = string.CompareOrdinal(a.gameObject.scene.name, b.gameObject.scene.name);
                return byName != 0 ? byName : string.CompareOrdinal(HierarchyPath(a.transform), HierarchyPath(b.transform));
            });

            return list;
        }

        /// <summary>The path of an object in its scene, like "Level/Doors/Door 2".</summary>
        public static string HierarchyPath(Transform transform)
        {
            var names = new Stack<string>();
            for (var current = transform; current != null; current = current.parent)
            {
                names.Push(current.name);
            }

            var builder = new StringBuilder();
            foreach (var name in names)
            {
                if (builder.Length > 0)
                {
                    builder.Append('/');
                }

                builder.Append(name);
            }

            return builder.ToString();
        }

        /// <summary>The problem of every object by position in the list: a missing id, or an id an earlier object already has.</summary>
        public static Dictionary<int, SaveIdProblemKind> FindProblems(IReadOnlyList<Saveable> saveables)
        {
            var ids = new List<string>(saveables.Count);
            foreach (var saveable in saveables)
            {
                ids.Add(saveable != null ? saveable.Id : null);
            }

            var result = new Dictionary<int, SaveIdProblemKind>();
            foreach (var problem in SaveIdValidator.Find(ids))
            {
                result[problem.Index] = problem.Kind;
            }

            return result;
        }

        public static void Count(IReadOnlyList<Saveable> saveables, out int missing, out int duplicates)
        {
            missing = 0;
            duplicates = 0;
            foreach (var pair in FindProblems(saveables))
            {
                if (pair.Value == SaveIdProblemKind.Missing)
                {
                    missing++;
                }
                else
                {
                    duplicates++;
                }
            }
        }

        /// <summary>
        /// Gives a new id to every object that has none or shares one with an earlier object. Marks the scenes as
        /// changed and records one Undo step. Returns how many objects changed.
        /// </summary>
        public static int FixIds(IReadOnlyList<Saveable> saveables)
        {
            var problems = FindProblems(saveables);
            if (problems.Count == 0)
            {
                return 0;
            }

            var group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Fix Saveable ids");

            var changed = 0;
            foreach (var pair in problems)
            {
                var saveable = saveables[pair.Key];
                if (saveable == null)
                {
                    continue;
                }

                Undo.RecordObject(saveable, "Fix Saveable ids");
                saveable.AssignId(SaveIdValidator.NewId());
                PrefabUtility.RecordPrefabInstancePropertyModifications(saveable);
                EditorUtility.SetDirty(saveable);
                if (saveable.gameObject.scene.IsValid())
                {
                    EditorSceneManager.MarkSceneDirty(saveable.gameObject.scene);
                }

                changed++;
            }

            Undo.CollapseUndoOperations(group);
            return changed;
        }

        /// <summary>Gives one object a new id. Saves made with the old id will no longer find it.</summary>
        public static void RegenerateId(Saveable saveable)
        {
            Undo.RecordObject(saveable, "Regenerate Saveable id");
            saveable.AssignId(SaveIdValidator.NewId());
            PrefabUtility.RecordPrefabInstancePropertyModifications(saveable);
            EditorUtility.SetDirty(saveable);
            if (saveable.gameObject.scene.IsValid())
            {
                EditorSceneManager.MarkSceneDirty(saveable.gameObject.scene);
            }
        }
    }
}
