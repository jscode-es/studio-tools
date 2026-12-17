using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Studio.Editor.Modules.CharacterSetup
{
    /// <summary>Applies the import rules to model files: rig, scale, compression, clip names, loops and root motion.</summary>
    public static class CharacterImporter
    {
        /// <summary>Applies the rules to one model and returns a line saying what was done. The model is reimported.</summary>
        public static string Apply(string modelPath, CharacterImportRules rules, out string error)
        {
            error = null;
            var importer = AssetImporter.GetAtPath(modelPath) as ModelImporter;
            if (importer == null)
            {
                error = $"'{modelPath}' is not a model file.";
                return null;
            }

            importer.useFileScale = rules.UseFileScale;
            importer.globalScale = Mathf.Max(0.0001f, rules.ScaleFactor);
            importer.importBlendShapes = rules.ImportBlendShapes;
            importer.importCameras = rules.ImportCameras;
            importer.importLights = rules.ImportLights;
            importer.animationCompression = rules.Compression;

            var rigText = ApplyRig(importer, modelPath, rules.Rig);
            var clipCount = ApplyClips(importer, modelPath, rules);
            importer.SaveAndReimport();

            return $"{Path.GetFileName(modelPath)}: {rigText}, {clipCount} clip(s).";
        }

        private static string ApplyRig(ModelImporter importer, string modelPath, RigKind kind)
        {
            if (kind == RigKind.Generic)
            {
                importer.animationType = ModelImporterAnimationType.Generic;
                return "Generic rig";
            }

            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.SaveAndReimport();

            if (kind == RigKind.Humanoid)
            {
                return "Humanoid rig";
            }

            // Auto: keep Humanoid only when Unity could map the bones.
            var avatar = AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<Avatar>().FirstOrDefault();
            if (avatar != null && avatar.isValid && avatar.isHuman)
            {
                return "Humanoid rig";
            }

            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            return "Generic rig (the bones could not be mapped as Humanoid)";
        }

        private static int ApplyClips(ModelImporter importer, string modelPath, CharacterImportRules rules)
        {
            var clips = importer.clipAnimations;
            if (clips == null || clips.Length == 0)
            {
                clips = importer.defaultClipAnimations;
            }

            if (clips == null || clips.Length == 0)
            {
                return 0;
            }

            var fileName = Path.GetFileNameWithoutExtension(modelPath);
            var names = new List<string>(clips.Length);
            foreach (var clip in clips)
            {
                names.Add(rules.RenameClips ? ClipNamer.Clean(clip.name, fileName) : clip.name);
            }

            names = ClipNamer.MakeUnique(names);

            for (var i = 0; i < clips.Length; i++)
            {
                var clip = clips[i];
                clip.name = names[i];

                var expected = ClipRoles.ExpectedLoop(ClipRoleDetector.Detect(names[i]));
                if (expected.HasValue)
                {
                    clip.loopTime = expected.Value;
                    clip.loopPose = expected.Value;
                }

                var inPlace = rules.RootMotion == RootMotionMode.InPlace;
                clip.lockRootRotation = inPlace;
                clip.lockRootHeightY = inPlace;
                clip.lockRootPositionXZ = inPlace;
                clips[i] = clip;
            }

            importer.clipAnimations = clips;
            return clips.Length;
        }
    }
}
