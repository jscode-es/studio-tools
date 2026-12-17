using Studio.Editor.Core;

namespace Studio.Editor.Modules.LevelDesign
{
    /// <summary>Registers the Blockout Kit in the module catalogue.</summary>
    public sealed class BlockoutKitModule : IStudioModule
    {
        public string Id => "studio.leveldesign.blockout";

        public string DisplayName => "Blockout Kit";

        public string Description => "Greybox levels at real scale: sized pieces on a world-space grid, colour per piece, art swap and player measures.";

        public StudioCategory Category => StudioCategory.LevelDesign;

        public void Open() => BlockoutKitWindow.Open();
    }
}
