using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Studio.Editor.Modules.AnimationTools
{
    /// <summary>What a preset would change in one model file.</summary>
    public sealed class ImportChangeSet
    {
        public ImportChangeSet(string assetPath)
        {
            AssetPath = assetPath;
        }

        public string AssetPath { get; }

        public List<string> Changes { get; } = new List<string>();

        public bool HasChanges => Changes.Count > 0;
    }

    /// <summary>Applies an <see cref="AnimationImportPreset"/> to model files.</summary>
    public static class AnimationBatchImporter
    {
        private static readonly string[] s_modelExtensions = { ".fbx", ".obj", ".dae", ".blend", ".3ds", ".ma", ".mb" };

        /// <summary>The model files of the given folders and files. With no paths, every model under Assets.</summary>
        public static List<string> FindModels(IEnumerable<string> folderOrFilePaths)
        {
            var result = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var roots = new List<string>();
            if (folderOrFilePaths != null)
            {
                foreach (var path in folderOrFilePaths)
                {
                    roots.Add(path);
                }
            }

            if (roots.Count == 0)
            {
                roots.Add("Assets");
            }

            foreach (var root in roots)
            {
                if (AssetDatabase.IsValidFolder(root))
                {
                    foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { root }))
                    {
                        AddModel(AssetDatabase.GUIDToAssetPath(guid), result, seen);
                    }
                }
                else
                {
                    AddModel(root, result, seen);
                }
            }

            return result;
        }

        /// <summary>What the preset would change, without touching any file.</summary>
        public static List<ImportChangeSet> Plan(AnimationImportPreset preset, IEnumerable<string> modelPaths)
        {
            var plan = new List<ImportChangeSet>();
            foreach (var path in modelPaths)
            {
                var set = new ImportChangeSet(path);
                Process(preset, path, false, set.Changes);
                plan.Add(set);
            }

            return plan;
        }

        /// <summary>Writes the preset into the files and reimports them. Returns how many files changed.</summary>
        public static int Apply(AnimationImportPreset preset, IEnumerable<string> modelPaths)
        {
            var changed = 0;
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var path in modelPaths)
                {
                    if (Process(preset, path, true, new List<string>()))
                    {
                        changed++;
                    }
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            return changed;
        }

        private static void AddModel(string path, List<string> result, HashSet<string> seen)
        {
            if (string.IsNullOrEmpty(path) || !IsModel(path) || !seen.Add(path))
            {
                return;
            }

            result.Add(path);
        }

        private static bool IsModel(string path)
        {
            for (var i = 0; i < s_modelExtensions.Length; i++)
            {
                if (path.EndsWith(s_modelExtensions[i], StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool Process(AnimationImportPreset preset, string path, bool write, List<string> notes)
        {
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null)
            {
                return false;
            }

            var changed = false;
            var wantedRig = MapRig(preset.Rig);
            if (wantedRig.HasValue && importer.animationType != wantedRig.Value)
            {
                notes.Add("rig " + importer.animationType + " -> " + wantedRig.Value);
                if (write)
                {
                    importer.animationType = wantedRig.Value;
                }

                changed = true;
            }

            if (!importer.importAnimation)
            {
                if (write && changed)
                {
                    importer.SaveAndReimport();
                }

                return changed;
            }

            var clips = importer.clipAnimations;
            if (clips == null || clips.Length == 0)
            {
                clips = importer.defaultClipAnimations;
            }

            var clipsChanged = false;
            for (var i = 0; i < clips.Length; i++)
            {
                var decision = ClipImportRules.Resolve(preset.Rules, clips[i].name, preset.DefaultLoop, preset.DefaultInPlace);
                clipsChanged |= ApplyLoop(clips[i], decision.Loop, notes);
                clipsChanged |= ApplyInPlace(clips[i], decision.InPlace, notes);
            }

            if (clipsChanged)
            {
                changed = true;
                if (write)
                {
                    importer.clipAnimations = clips;
                }
            }

            if (write && changed)
            {
                importer.SaveAndReimport();
            }

            return changed;
        }

        private static bool ApplyLoop(ModelImporterClipAnimation clip, Choice choice, List<string> notes)
        {
            if (choice == Choice.Keep)
            {
                return false;
            }

            var wanted = choice == Choice.On;
            if (clip.loopTime == wanted)
            {
                return false;
            }

            clip.loopTime = wanted;
            notes.Add(clip.name + ": loop " + (wanted ? "on" : "off"));
            return true;
        }

        private static bool ApplyInPlace(ModelImporterClipAnimation clip, Choice choice, List<string> notes)
        {
            if (choice == Choice.Keep)
            {
                return false;
            }

            var wanted = choice == Choice.On;
            if (clip.lockRootRotation == wanted && clip.lockRootHeightY == wanted && clip.lockRootPositionXZ == wanted)
            {
                return false;
            }

            clip.lockRootRotation = wanted;
            clip.lockRootHeightY = wanted;
            clip.lockRootPositionXZ = wanted;
            notes.Add(clip.name + ": " + (wanted ? "in place (root motion baked into the pose)" : "root motion kept"));
            return true;
        }

        private static ModelImporterAnimationType? MapRig(RigChoice rig)
        {
            switch (rig)
            {
                case RigChoice.None:
                    return ModelImporterAnimationType.None;
                case RigChoice.Generic:
                    return ModelImporterAnimationType.Generic;
                case RigChoice.Humanoid:
                    return ModelImporterAnimationType.Human;
                default:
                    return null;
            }
        }
    }
}
