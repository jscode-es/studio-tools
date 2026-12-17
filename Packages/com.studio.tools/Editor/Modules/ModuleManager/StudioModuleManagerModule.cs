using Studio.Editor.Core;

namespace Studio.Editor.Modules.ModuleManager
{
    /// <summary>Registers the Module Manager in the module catalogue.</summary>
    public sealed class StudioModuleManagerModule : IStudioModule
    {
        public string Id => "studio.settings.module-manager";

        public string DisplayName => "Module Manager";

        public string Description => "Install, update and remove Studio modules from the shared catalog.";

        public StudioCategory Category => StudioCategory.Settings;

        public void Open() => StudioModuleManagerWindow.Open();
    }
}
