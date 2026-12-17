using Studio.Editor.Core;

namespace Studio.Editor.Modules.ProjectSetup
{
    /// <summary>Registers Project Setup in the module catalogue.</summary>
    public sealed class ProjectSetupModule : IStudioModule
    {
        public string Id => "studio.project.setup";

        public string DisplayName => "Project Setup";

        public string Description => "Creates and validates the studio's standard folder structure.";

        public StudioCategory Category => StudioCategory.Project;

        public void Open() => ProjectSetupWindow.Open();
    }
}
