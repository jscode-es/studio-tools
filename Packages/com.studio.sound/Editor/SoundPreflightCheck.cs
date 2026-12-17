using System;
using Studio.Editor.Core;

namespace Studio.Editor.Modules.SoundEvents
{
    /// <summary>
    /// Validates every Sound Event before a build. Events without clips stop the build; import-setting problems only warn.
    /// </summary>
    public sealed class SoundPreflightCheck : IStudioPreflightCheck
    {
        public string Id => "studio.sound.audiomanager";

        public string Title => "Audio Manager";

        public int Order => 300;

        public StudioPreflightResult Run(Action<float> reportProgress)
        {
            var events = SoundEventCatalog.FindAll();
            reportProgress?.Invoke(0.5f);

            var issues = SoundValidator.Validate(SoundEventCatalog.DescribeAll(events));
            reportProgress?.Invoke(1f);

            var errors = 0;
            var warnings = 0;
            foreach (var issue in issues)
            {
                if (issue.Severity == SoundSeverity.Error)
                {
                    errors++;
                }
                else if (issue.Severity == SoundSeverity.Warning)
                {
                    warnings++;
                }
            }

            return new StudioPreflightResult(errors, warnings, $"{events.Count} sound event(s) checked: {errors} error(s), {warnings} warning(s).");
        }
    }
}
