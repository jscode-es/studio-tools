using Studio.Editor.Core;

namespace Studio.Editor.Modules.BuildManager
{
    /// <summary>Registers the Build Manager in the module catalogue.</summary>
    public sealed class BuildManagerModule : IStudioModule
    {
        public string Id => "studio.build.manager";

        public string DisplayName => "Build Manager";

        public string Description => "Builds the game from named profiles, numbers every build and leaves a report.";

        public StudioCategory Category => StudioCategory.BuildDeploy;

        public void Open() => BuildManagerWindow.Open();
    }
}
