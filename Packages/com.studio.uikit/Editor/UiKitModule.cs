using Studio.Editor.Core;

namespace Studio.Editor.Modules.UiKit
{
    /// <summary>Registers the UI Kit in the module catalogue.</summary>
    public sealed class UiKitModule : IStudioModule
    {
        public string Id => "studio.uikit";

        public string DisplayName => "UI Kit";

        public string Description => "A shared UI Toolkit theme, ready-made components and screen templates (main menu, pause, options, loading).";

        public StudioCategory Category => StudioCategory.UIUX;

        public void Open() => UiKitWindow.Open();
    }
}
