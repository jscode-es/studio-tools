using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Studio.Editor.Modules.PhysicsTools
{
    /// <summary>
    /// Reads and writes the project's layer names (TagManager) and layer collision matrix (Physics settings). Unity has no
    /// Undo for project settings, so before a preset is applied the current state is kept in memory and
    /// <see cref="Revert"/> puts it back.
    /// </summary>
    public static class PhysicsProjectSettings
    {
        private const string TagManagerPath = "ProjectSettings/TagManager.asset";

        private static LayerPresetData s_backup;

        public static bool CanRevert => s_backup != null;

        public static string[] ReadLayerNames()
        {
            var names = new string[CollisionMatrix.LayerCount];
            for (var i = 0; i < names.Length; i++)
            {
                names[i] = LayerMask.LayerToName(i) ?? string.Empty;
            }

            return names;
        }

        public static CollisionMatrix ReadMatrix()
        {
            var matrix = CollisionMatrix.AllCollide();
            for (var a = 0; a < CollisionMatrix.LayerCount; a++)
            {
                for (var b = a; b < CollisionMatrix.LayerCount; b++)
                {
                    if (Physics.GetIgnoreLayerCollision(a, b))
                    {
                        matrix.Set(a, b, false);
                    }
                }
            }

            return matrix;
        }

        /// <summary>The project as preset data: every layer name from 8 up (empty for unnamed) and the matrix.</summary>
        public static LayerPresetData Capture()
        {
            var data = new LayerPresetData();
            var names = ReadLayerNames();
            for (var i = LayerPlan.FirstUserLayer; i < CollisionMatrix.LayerCount; i++)
            {
                data.Names[i] = names[i];
            }

            data.Matrix = ReadMatrix();
            return data;
        }

        public static LayerPlan Plan(LayerPresetData preset)
        {
            return LayerPlan.Build(ReadLayerNames(), ReadMatrix(), preset);
        }

        /// <summary>Applies a plan. Returns what could not be written or did not read back as expected; empty means all went well.</summary>
        public static List<string> Apply(LayerPlan plan)
        {
            var problems = new List<string>();
            if (!plan.CanApply)
            {
                problems.Add("There is nothing to apply, or the preset has errors.");
                return problems;
            }

            s_backup = Capture();
            WriteNames(plan, problems);
            WriteMatrix(plan);
            AssetDatabase.SaveAssets();
            Verify(plan, problems);
            return problems;
        }

        /// <summary>Puts back the layer names and the matrix that were there before the last <see cref="Apply"/>.</summary>
        public static List<string> Revert()
        {
            if (s_backup == null)
            {
                return new List<string> { "There is nothing to revert." };
            }

            var backup = s_backup;
            var problems = new List<string>();
            var plan = Plan(backup);
            if (plan.HasChanges)
            {
                WriteNames(plan, problems);
                WriteMatrix(plan);
                AssetDatabase.SaveAssets();
                Verify(plan, problems);
            }

            s_backup = null;
            return problems;
        }

        private static void WriteNames(LayerPlan plan, List<string> problems)
        {
            if (plan.Layers.Count == 0)
            {
                return;
            }

            var assets = AssetDatabase.LoadAllAssetsAtPath(TagManagerPath);
            if (assets == null || assets.Length == 0)
            {
                problems.Add("Could not open " + TagManagerPath + ".");
                return;
            }

            var serialized = new SerializedObject(assets[0]);
            var layers = serialized.FindProperty("layers");
            if (layers == null || layers.arraySize < CollisionMatrix.LayerCount)
            {
                problems.Add("The layers list of " + TagManagerPath + " has an unexpected shape.");
                return;
            }

            for (var i = 0; i < plan.Layers.Count; i++)
            {
                var change = plan.Layers[i];
                layers.GetArrayElementAtIndex(change.Index).stringValue = change.To;
            }

            serialized.ApplyModifiedProperties();
        }

        private static void WriteMatrix(LayerPlan plan)
        {
            for (var i = 0; i < plan.Matrix.Count; i++)
            {
                var change = plan.Matrix[i];
                Physics.IgnoreLayerCollision(change.A, change.B, !change.Collide);
            }
        }

        private static void Verify(LayerPlan plan, List<string> problems)
        {
            for (var i = 0; i < plan.Layers.Count; i++)
            {
                var change = plan.Layers[i];
                var now = LayerMask.LayerToName(change.Index) ?? string.Empty;
                if (!string.Equals(now, change.To, System.StringComparison.Ordinal))
                {
                    problems.Add("Layer " + change.Index + " reads back as '" + now + "' instead of '" + change.To + "'.");
                }
            }

            var wrong = 0;
            for (var i = 0; i < plan.Matrix.Count; i++)
            {
                var change = plan.Matrix[i];
                if (Physics.GetIgnoreLayerCollision(change.A, change.B) == change.Collide)
                {
                    wrong++;
                }
            }

            if (wrong > 0)
            {
                problems.Add(wrong + " collision pair(s) did not change.");
            }
        }
    }
}
