using System.Collections.Generic;

namespace Studio.Editor.Modules.SoundEvents
{
    /// <summary>What <see cref="SoundFixer"/> needs from Unity, so the logic can be tested without importing assets.</summary>
    public interface ISoundFixOperations
    {
        /// <summary>Applies the import change to the clip. Returns false and an error message when it could not.</summary>
        bool Apply(string clipPath, SoundFixKind kind, out string error);
    }

    public sealed class SoundFixResult
    {
        public SoundFixResult(int applied, List<string> errors)
        {
            Applied = applied;
            Errors = errors;
        }

        public int Applied { get; }

        public List<string> Errors { get; }
    }

    /// <summary>Applies the automatic fixes of a list of issues.</summary>
    public static class SoundFixer
    {
        /// <summary>The same change to the same clip is made once, even when several events report it.</summary>
        public static SoundFixResult Apply(IEnumerable<SoundIssue> issues, ISoundFixOperations operations)
        {
            var done = new HashSet<string>();
            var errors = new List<string>();
            var applied = 0;

            foreach (var issue in issues)
            {
                if (!issue.IsFixable || !done.Add(issue.ClipPath + "|" + issue.Fix))
                {
                    continue;
                }

                if (operations.Apply(issue.ClipPath, issue.Fix, out var error))
                {
                    applied++;
                }
                else
                {
                    errors.Add($"'{issue.ClipPath}': {error}");
                }
            }

            return new SoundFixResult(applied, errors);
        }
    }
}
