using System.Collections.Generic;
using System.Globalization;

namespace Studio.Editor.Modules.CharacterSetup
{
    /// <summary>The checks of the validation that need no Unity assets, so they can be tested.</summary>
    public static class CharacterChecks
    {
        /// <summary>Required humanoid bones that are not mapped. Error when any is missing.</summary>
        public static List<CharacterIssue> CheckHumanBones(IEnumerable<string> requiredBones, IEnumerable<string> mappedBones)
        {
            var mapped = new HashSet<string>(mappedBones);
            var missing = new List<string>();
            foreach (var bone in requiredBones)
            {
                if (!mapped.Contains(bone))
                {
                    missing.Add(bone);
                }
            }

            var issues = new List<CharacterIssue>();
            if (missing.Count > 0)
            {
                issues.Add(new CharacterIssue(IssueSeverity.Error, "Required humanoid bones are not mapped: " + string.Join(", ", missing) + "."));
            }

            return issues;
        }

        /// <summary>A humanoid taller or shorter than expected usually has the wrong scale.</summary>
        public static List<CharacterIssue> CheckHeight(float height, float min, float max)
        {
            var issues = new List<CharacterIssue>();
            if (height <= 0f)
            {
                issues.Add(new CharacterIssue(IssueSeverity.Warning, "The model has no visible mesh, so its height could not be measured."));
                return issues;
            }

            if (height < min || height > max)
            {
                var text = string.Format(
                    CultureInfo.InvariantCulture,
                    "The model is {0:0.00} m tall, outside the expected {1:0.0} to {2:0.0} m. Check the scale in the import rules.",
                    height,
                    min,
                    max);
                issues.Add(new CharacterIssue(IssueSeverity.Warning, text));
            }

            return issues;
        }

        /// <summary>Whether a clip loops the way its role needs.</summary>
        public static List<CharacterIssue> CheckClipLoop(string clipName, ClipRole role, bool loopTime)
        {
            var issues = new List<CharacterIssue>();
            var expected = ClipRoles.ExpectedLoop(role);
            if (expected == null || expected.Value == loopTime)
            {
                return issues;
            }

            if (expected.Value)
            {
                issues.Add(new CharacterIssue(IssueSeverity.Warning, $"'{clipName}' is a {role} clip and should loop, but Loop Time is off."));
            }
            else
            {
                issues.Add(new CharacterIssue(IssueSeverity.Warning, $"'{clipName}' is a {role} clip and should play once, but Loop Time is on."));
            }

            return issues;
        }
    }
}
