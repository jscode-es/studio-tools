using Studio.Editor.Core;

namespace Studio.Editor.Modules.SceneLoading
{
    /// <summary>Registers the Scenes tools in the module catalogue.</summary>
    public sealed class ScenesModule : IStudioModule
    {
        public string Id => "studio.scenes.tools";

        public string DisplayName => "Scenes";

        public string Description => "Scene groups, a Bootstrap scene, Build Settings sync and a scene validator, for the asynchronous scene loader.";

        public StudioCategory Category => StudioCategory.Project;

        public void Open() => SceneWindow.Open();
    }
}
