using Studio.Editor.Core;

namespace Studio.Editor.Modules.PlayerControl
{
    /// <summary>Registers the Character Controller in the module catalogue.</summary>
    public sealed class ControllerModule : IStudioModule
    {
        public string Id => "studio.gameplay.controller";

        public string DisplayName => "Character Controller";

        public string Description => "Ready-to-use players (first person, third person, top-down, isometric and side-scroller) with their cameras and movement profiles.";

        public StudioCategory Category => StudioCategory.Gameplay;

        public void Open() => ControllerWindow.Open();
    }
}
