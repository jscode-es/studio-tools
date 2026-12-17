using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Studio.Editor.Modules.CharacterSetup
{
    /// <summary>Checks a character model: avatar, humanoid bones, scale and the loops of its clips.</summary>
    public static class CharacterValidator
    {
        public static List<CharacterIssue> Validate(string modelPath, float minHumanHeight, float maxHumanHeight)
        {
            var issues = new List<CharacterIssue>();
            var importer = AssetImporter.GetAtPath(modelPath) as ModelImporter;
            if (importer == null)
            {
                issues.Add(new CharacterIssue(IssueSeverity.Error, $"'{modelPath}' is not a model file."));
                return issues;
            }

            var type = importer.animationType;
            if (type == ModelImporterAnimationType.None || type == ModelImporterAnimationType.Legacy)
            {
                issues.Add(new CharacterIssue(IssueSeverity.Warning, "The rig is set to None or Legacy. Use Humanoid or Generic with the Animator."));
            }
            else
            {
                CheckAvatar(importer, modelPath, type, issues);
            }

            // The height range is for people: an animal or a robot can be any size.
            if (type == ModelImporterAnimationType.Human)
            {
                var modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
                issues.AddRange(CharacterChecks.CheckHeight(ModelMeasure.Height(modelAsset), minHumanHeight, maxHumanHeight));
            }

            CheckClips(importer, issues);
            return issues;
        }

        private static void CheckAvatar(ModelImporter importer, string modelPath, ModelImporterAnimationType type, List<CharacterIssue> issues)
        {
            var avatar = AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<Avatar>().FirstOrDefault();
            if (avatar == null || !avatar.isValid)
            {
                issues.Add(new CharacterIssue(IssueSeverity.Error, "The avatar is missing or invalid. Open the model's Rig tab and fix the bone mapping."));
                return;
            }

            if (type != ModelImporterAnimationType.Human)
            {
                return;
            }

            if (!avatar.isHuman)
            {
                issues.Add(new CharacterIssue(IssueSeverity.Error, "The rig is Humanoid but the avatar is not a human one."));
                return;
            }

            var required = new List<string>();
            var names = HumanTrait.BoneName;
            for (var i = 0; i < HumanTrait.BoneCount; i++)
            {
                if (HumanTrait.RequiredBone(i))
                {
                    required.Add(names[i]);
                }
            }

            var mapped = importer.humanDescription.human.Select(bone => bone.humanName);
            issues.AddRange(CharacterChecks.CheckHumanBones(required, mapped));
        }

        private static void CheckClips(ModelImporter importer, List<CharacterIssue> issues)
        {
            var clips = importer.clipAnimations;
            if (clips == null || clips.Length == 0)
            {
                clips = importer.defaultClipAnimations;
            }

            if (clips == null)
            {
                return;
            }

            foreach (var clip in clips)
            {
                var role = ClipRoleDetector.Detect(clip.name);
                issues.AddRange(CharacterChecks.CheckClipLoop(clip.name, role, clip.loopTime));
            }
        }
    }
}
