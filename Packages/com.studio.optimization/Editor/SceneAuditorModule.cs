using Studio.Editor.Core;

namespace Studio.Editor.Modules.SceneAuditor
{
    /// <summary>Registers the Scene Auditor in the module catalogue.</summary>
    public sealed class SceneAuditorModule : IStudioModule
    {
        public string Id => "studio.optimization.sceneauditor";

        public string DisplayName => "Scene Auditor";

        public string Description => "Shows what makes a scene heavy and compares it with per-platform budgets, without the Profiler.";

        public StudioCategory Category => StudioCategory.Optimization;

        public void Open() => SceneAuditorWindow.Open();
    }
}
