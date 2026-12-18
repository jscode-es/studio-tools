using Studio.Editor.Core;

namespace Studio.Editor.Modules.GameFeelTools
{
    /// <summary>Registers the Game Feel tools in the module catalogue.</summary>
    public sealed class GameFeelModule : IStudioModule
    {
        public string Id => "studio.gamefeel";

        public string DisplayName => "Game Feel";

        public string Description => "Camera shake and hit-stop with presets, set up in one click and tried from the editor.";

        public StudioCategory Category => StudioCategory.Gameplay;

        public void Open() => GameFeelWindow.Open();
    }
}
