using System;
using Studio.Editor.Core;

namespace Studio.Editor.Modules.Dialogue
{
    /// <summary>
    /// Runs the validator before a build: a dead link or an unknown quest would break a conversation in the game, so those
    /// are errors. Texts that say nothing and unknown items are warnings.
    /// </summary>
    public sealed class DialoguePreflightCheck : IStudioPreflightCheck
    {
        public string Id => "studio.dialogue";

        public string Title => "Dialogue and Quests";

        public int Order => 870;

        public StudioPreflightResult Run(Action<float> reportProgress)
        {
            if (!DialogueEditorSettings.instance.PreflightEnabled)
            {
                return new StudioPreflightResult(0, 0, "Disabled in Project Settings > Studio.");
            }

            reportProgress?.Invoke(0.3f);
            var report = DialogueProject.Validate();
            if (report.DialogueCount == 0 && report.QuestCount == 0)
            {
                return new StudioPreflightResult(0, 0, "The project has no dialogues or quests, so there is nothing to check.");
            }

            var summary = report.Summary();
            for (var i = 0; i < report.Findings.Count; i++)
            {
                if (report.Findings[i].Severity == DialogueSeverity.Error)
                {
                    summary += " First error: " + report.Findings[i];
                    break;
                }
            }

            reportProgress?.Invoke(1f);
            return new StudioPreflightResult(report.Count(DialogueSeverity.Error), report.Count(DialogueSeverity.Warning), summary);
        }
    }
}
