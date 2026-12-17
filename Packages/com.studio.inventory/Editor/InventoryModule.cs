using Studio.Editor.Core;

namespace Studio.Editor.Modules.InventorySystem
{
    /// <summary>Registers the Inventory in the module catalogue.</summary>
    public sealed class InventoryModule : IStudioModule
    {
        public string Id => "studio.gameplay.inventory";

        public string DisplayName => "Inventory";

        public string Description => "One inventory for every game: items as assets, a bag limited by slots or weight, stacking, equipment and an on-screen view.";

        public StudioCategory Category => StudioCategory.Gameplay;

        public void Open() => InventoryWindow.Open();
    }
}
