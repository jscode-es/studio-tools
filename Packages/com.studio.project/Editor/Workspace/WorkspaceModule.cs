using Studio.Editor.Core;

namespace Studio.Editor.Modules.Workspace
{
    public sealed class WorkspaceModule : IStudioModule
    {
        public string Id => "studio.project.workspace";

        public string DisplayName => "Workspace";

        public string Description => "Jump between scenes, keep favorite assets at hand and mark the Hierarchy with colors, icons and section headers.";

        public StudioCategory Category => StudioCategory.Project;

        public void Open() => WorkspaceWindow.Open();
    }
}
