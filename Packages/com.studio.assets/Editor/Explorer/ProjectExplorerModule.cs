using Studio.Editor.Core;

namespace Studio.Editor.Modules.ProjectExplorer
{
    public sealed class ProjectExplorerModule : IStudioModule
    {
        public string Id => "studio.assets.explorer";

        public string DisplayName => "Project Explorer";

        public string Description => "Shows where an asset is used, which assets nothing uses and which files are duplicated.";

        public StudioCategory Category => StudioCategory.Assets;

        public void Open() => ProjectExplorerWindow.Open();
    }
}
