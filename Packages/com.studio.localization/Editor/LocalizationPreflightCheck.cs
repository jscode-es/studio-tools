using System;
using System.Collections.Generic;
using System.Globalization;
using Studio.Editor.Core;

namespace Studio.Editor.Modules.Localization
{
    /// <summary>
    /// Reports, before a build, how complete each language is. An incomplete language is a warning, never an error:
    /// shipping a language that is still being translated is a decision for the team.
    /// </summary>
    public sealed class LocalizationPreflightCheck : IStudioPreflightCheck
    {
        public string Id => "studio.localization";

        public string Title => "Localization";

        public int Order => 500;

        public StudioPreflightResult Run(Action<float> reportProgress)
        {
            var tables = LocalizationProject.Load();
            reportProgress?.Invoke(0.5f);

            if (tables.Count == 0)
            {
                reportProgress?.Invoke(1f);
                return new StudioPreflightResult(0, 0, "No string tables in the project.");
            }

            var sets = new List<TranslationSet>(tables.Count);
            for (var i = 0; i < tables.Count; i++)
            {
                sets.Add(tables[i].Set);
            }

            var statuses = TranslationAnalyzer.GetStatus(sets);
            var warnings = 0;
            var parts = new List<string>();
            for (var i = 0; i < statuses.Count; i++)
            {
                var status = statuses[i];
                if (!status.IsComplete)
                {
                    warnings++;
                    parts.Add(status.Code + " " + status.Percent.ToString("0", CultureInfo.InvariantCulture) + "% (" + (status.Missing + status.Empty) + " to translate)");
                }
            }

            reportProgress?.Invoke(1f);
            var summary = tables.Count + " table(s), " + statuses.Count + " language(s)";
            summary += warnings == 0 ? ", all complete." : ": incomplete: " + string.Join(", ", parts) + ".";
            return new StudioPreflightResult(0, warnings, summary);
        }
    }
}
