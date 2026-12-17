using System.Collections.Generic;

namespace Studio.Editor.Modules.SceneLoading
{
    public enum SceneSeverity
    {
        Error,
        Warning,
        Info
    }

    /// <summary>The checks of the scene validator.</summary>
    public enum SceneRule
    {
        GroupWithoutMain,
        GroupBadId,
        DuplicateGroupId,
        SceneFileMissing,
        SceneNotInBuild,
        DuplicateSceneInGroup,
        BuildEntryFileMissing,
        BootstrapNotFirst,
        NoStartGroup,
        SceneInNoGroup
    }

    /// <summary>One thing the validator found: what is wrong and where.</summary>
    public sealed class SceneFinding
    {
        public SceneFinding(SceneRule rule, SceneSeverity severity, string message, string location)
        {
            Rule = rule;
            Severity = severity;
            Message = message;
            Location = location ?? string.Empty;
        }

        public SceneRule Rule { get; }

        public SceneSeverity Severity { get; }

        public string Message { get; }

        /// <summary>A scene path or a group name, so the window can select it.</summary>
        public string Location { get; }
    }

    public sealed class SceneReport
    {
        public SceneReport(List<SceneFinding> findings, int scenes, int groups)
        {
            Findings = findings;
            Scenes = scenes;
            Groups = groups;
        }

        public List<SceneFinding> Findings { get; }

        public int Scenes { get; }

        public int Groups { get; }

        public int Count(SceneSeverity severity)
        {
            var count = 0;
            for (var i = 0; i < Findings.Count; i++)
            {
                if (Findings[i].Severity == severity)
                {
                    count++;
                }
            }

            return count;
        }

        public string Summary()
        {
            return Scenes + " scene(s), " + Groups + " group(s): " + Count(SceneSeverity.Error) + " error(s), "
                   + Count(SceneSeverity.Warning) + " warning(s).";
        }
    }
}
