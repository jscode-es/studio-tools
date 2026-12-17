using Studio.Editor.Core;

namespace Studio.Editor.Modules.Health
{
    /// <summary>Registers the Health panel in the module catalogue.</summary>
    public sealed class StudioHealthModule : IStudioModule
    {
        public string Id => "studio.health";

        public string DisplayName => "Health";

        public string Description => "Runs the pre-build checks of every module in one place, with a button to open or repair each one.";

        public StudioCategory Category => StudioCategory.QADebug;

        public void Open() => StudioHealthWindow.Open();
    }
}
