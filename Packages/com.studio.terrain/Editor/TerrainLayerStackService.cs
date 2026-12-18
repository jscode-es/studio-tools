using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Studio.Editor.Modules.TerrainToolkit
{
    public enum StackApplyStatus
    {
        Applied,
        Cancelled,

        /// <summary>The terrain no longer matches what the stack last wrote, so applying would discard edits made by hand.</summary>
        TerrainChanged,

        MissingBase,

        /// <summary>The terrain's heightmap resolution is not the one the base was saved with.</summary>
        ResolutionMismatch,
    }

    public readonly struct StackApplyResult
    {
        public StackApplyResult(StackApplyStatus status, string message)
        {
            Status = status;
            Message = message;
        }

        public StackApplyStatus Status { get; }

        public string Message { get; }

        public bool Succeeded => Status == StackApplyStatus.Applied;
    }

    /// <summary>Creates layer stacks and applies them to a <see cref="TerrainData"/>. Every change to the terrain is one Undo step.</summary>
    public static class TerrainLayerStackService
    {
        /// <summary>Creates a stack asset whose base is the terrain as it is now. The base is saved next to the asset.</summary>
        public static TerrainLayerStack Create(TerrainData data, string name)
        {
            TerrainFactory.EnsureTerrainFolder();
            var safe = TerrainFactory.SanitizeName(name);
            var assetPath = AssetDatabase.GenerateUniqueAssetPath($"{TerrainFactory.TerrainFolder}/{safe}LayerStack.asset");

            var stack = ScriptableObject.CreateInstance<TerrainLayerStack>();
            AssetDatabase.CreateAsset(stack, assetPath);
            stack.SetBase(WriteBase(Path.ChangeExtension(assetPath, ".base.bytes"), TerrainEditing.ReadHeights(data)));
            EditorUtility.SetDirty(stack);
            AssetDatabase.SaveAssets();
            return stack;
        }

        /// <summary>Makes the terrain as it is now the new base. The old base is overwritten and cannot be undone.</summary>
        public static void CaptureBase(TerrainLayerStack stack, TerrainData data)
        {
            var path = stack.BaseData != null
                ? AssetDatabase.GetAssetPath(stack.BaseData)
                : Path.ChangeExtension(AssetDatabase.GetAssetPath(stack), ".base.bytes");

            Undo.RecordObject(stack, "Studio Terrain: Capture base");
            stack.SetBase(WriteBase(path, TerrainEditing.ReadHeights(data)));
            EditorUtility.SetDirty(stack);
        }

        /// <summary>Applies the stack to the terrain, building the heightmap from the saved base.</summary>
        public static StackApplyResult Apply(TerrainLayerStack stack, TerrainData data, bool force, Func<float, bool> progress)
        {
            if (stack.BaseData == null)
            {
                return new StackApplyResult(StackApplyStatus.MissingBase, "The base heightmap of this stack is missing. Use the current terrain as base to create it again.");
            }

            float[,] baseHeights;
            try
            {
                baseHeights = TerrainHeightStorage.Decode(stack.BaseData.bytes);
            }
            catch (InvalidDataException exception)
            {
                return new StackApplyResult(StackApplyStatus.MissingBase, "The base heightmap of this stack cannot be read (" + exception.Message + ").");
            }

            return ApplyHeights(stack, data, baseHeights, force, progress);
        }

        /// <summary>The same as <see cref="Apply"/> with the base already in memory.</summary>
        public static StackApplyResult ApplyHeights(TerrainLayerStack stack, TerrainData data, float[,] baseHeights, bool force, Func<float, bool> progress)
        {
            if (baseHeights.GetLength(0) != data.heightmapResolution || baseHeights.GetLength(1) != data.heightmapResolution)
            {
                return new StackApplyResult(
                    StackApplyStatus.ResolutionMismatch,
                    $"The base was saved at {baseHeights.GetLength(0)} but the terrain is {data.heightmapResolution}. Change the resolution back, or use the current terrain as base.");
            }

            var current = TerrainEditing.ReadHeights(data);
            var expected = stack.HasResult ? stack.ResultChecksum : TerrainHeightStorage.Checksum(baseHeights);
            if (!force && TerrainHeightStorage.Checksum(current) != expected)
            {
                return new StackApplyResult(
                    StackApplyStatus.TerrainChanged,
                    "The terrain was changed since the stack last wrote it (by sculpting, erosion or another tool). Applying would discard those changes.");
            }

            var result = TerrainLayerEvaluator.Evaluate(baseHeights, data.size, stack.Layers, progress);
            if (result == null)
            {
                return new StackApplyResult(StackApplyStatus.Cancelled, "Cancelled: the terrain was not changed.");
            }

            Undo.RecordObject(stack, "Studio Terrain: Apply layers");
            TerrainEditing.WriteHeights(data, result, "Studio Terrain: Apply layers");
            stack.MarkApplied(TerrainHeightStorage.Checksum(TerrainEditing.ReadHeights(data)));
            EditorUtility.SetDirty(stack);
            return new StackApplyResult(StackApplyStatus.Applied, "Applied " + CountEnabled(stack) + " layer(s). Undo with Ctrl+Z.");
        }

        /// <summary>Puts the base back on the terrain, as if there were no layers.</summary>
        public static StackApplyResult RestoreBase(TerrainLayerStack stack, TerrainData data)
        {
            var saved = stack.Layers;
            var empty = new System.Collections.Generic.List<TerrainShapeLayer>();
            if (stack.BaseData == null)
            {
                return new StackApplyResult(StackApplyStatus.MissingBase, "The base heightmap of this stack is missing.");
            }

            float[,] baseHeights;
            try
            {
                baseHeights = TerrainHeightStorage.Decode(stack.BaseData.bytes);
            }
            catch (InvalidDataException exception)
            {
                return new StackApplyResult(StackApplyStatus.MissingBase, "The base heightmap of this stack cannot be read (" + exception.Message + ").");
            }

            if (baseHeights.GetLength(0) != data.heightmapResolution)
            {
                return new StackApplyResult(StackApplyStatus.ResolutionMismatch, "The base was saved at a different heightmap resolution than the terrain has now.");
            }

            Undo.RecordObject(stack, "Studio Terrain: Restore base");
            TerrainEditing.WriteHeights(data, TerrainLayerEvaluator.Evaluate(baseHeights, data.size, empty), "Studio Terrain: Restore base");
            stack.ClearResult();
            EditorUtility.SetDirty(stack);
            return new StackApplyResult(StackApplyStatus.Applied, "The terrain is back to its base (" + saved.Count + " layer(s) kept in the stack, not applied).");
        }

        public static int CountEnabled(TerrainLayerStack stack)
        {
            var count = 0;
            foreach (var layer in stack.Layers)
            {
                if (layer != null && layer.Enabled)
                {
                    count++;
                }
            }

            return count;
        }

        private static TextAsset WriteBase(string assetPath, float[,] heights)
        {
            var projectRoot = Directory.GetParent(Application.dataPath).FullName;
            File.WriteAllBytes(Path.Combine(projectRoot, assetPath), TerrainHeightStorage.Encode(heights));
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAssetAtPath<TextAsset>(assetPath);
        }
    }
}
