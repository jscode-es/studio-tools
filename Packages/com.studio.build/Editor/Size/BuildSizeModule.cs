using Studio.Editor.Core;

namespace Studio.Editor.Modules.BuildManager
{
    public sealed class BuildSizeModule : IStudioModule
    {
        public string Id => "studio.build.size";

        public string DisplayName => "Build Size";

        public string Description => "Shows what makes a build big, by category, folder and asset, and what changed since another build.";

        public StudioCategory Category => StudioCategory.BuildDeploy;

        public void Open() => BuildSizeWindow.Open();
    }
}
