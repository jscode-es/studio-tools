using Studio.Editor.Core;

namespace Studio.Editor.Modules.SaveSystem
{
    /// <summary>Registers the Save System in the module catalogue.</summary>
    public sealed class SaveSystemModule : IStudioModule
    {
        public string Id => "studio.gameplay.save";

        public string DisplayName => "Save System";

        public string Description => "Save slots, autosave and versioned JSON saves, with a window to inspect and edit them.";

        public StudioCategory Category => StudioCategory.Gameplay;

        public void Open() => SaveSystemWindow.Open();
    }
}
