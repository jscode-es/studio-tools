using System.Collections.Generic;

namespace Studio.Editor.Modules.SceneLoading
{
    /// <summary>A scene group as the validator sees it.</summary>
    public sealed class GroupInfo
    {
        /// <summary>The asset name, used to point at the group.</summary>
        public string Name = string.Empty;

        /// <summary>The id the group is loaded by.</summary>
        public string Id = string.Empty;

        public string Main = string.Empty;

        public List<string> Additive = new List<string>();
    }

    /// <summary>Everything the validator needs to know about the project's scenes, as plain data.</summary>
    public sealed class SceneSnapshot
    {
        /// <summary>Every scene file of the project (asset paths).</summary>
        public readonly List<string> ExistingScenes = new List<string>();

        /// <summary>The Build Settings list.</summary>
        public readonly List<BuildEntry> Build = new List<BuildEntry>();

        public string Bootstrap = string.Empty;

        public readonly List<string> Persistent = new List<string>();

        public readonly List<GroupInfo> Groups = new List<GroupInfo>();

        /// <summary>The group the Bootstrap scene loads first, or empty when none is set.</summary>
        public string StartGroupId = string.Empty;
    }

    /// <summary>What the validator checks.</summary>
    public sealed class SceneRules
    {
        public SceneRules(bool reportUngroupedScenes)
        {
            ReportUngroupedScenes = reportUngroupedScenes;
        }

        /// <summary>Mention every scene that no group, persistent scene or Bootstrap scene uses (an information line).</summary>
        public bool ReportUngroupedScenes { get; }

        public static SceneRules Default()
        {
            return new SceneRules(false);
        }
    }
}
