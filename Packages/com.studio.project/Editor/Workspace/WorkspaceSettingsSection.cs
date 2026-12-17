using Studio.Editor.Core;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.Workspace
{
    /// <summary>Adds the Workspace rules to <b>Project Settings &gt; Studio</b>.</summary>
    public sealed class WorkspaceSettingsSection : IStudioSettingsSection
    {
        public string Id => "studio.project.workspace";

        public string Title => "Workspace";

        public int Order => 150;

        public VisualElement CreateContent() => WorkspaceSettingsPanel.Create();
    }
}
