using Studio.Editor.Core;

namespace Studio.Editor.Modules.TerrainToolkit
{
    /// <summary>Registers the Terrain Toolkit in the module catalogue.</summary>
    public sealed class TerrainToolkitModule : IStudioModule
    {
        public string Id => "studio.worldbuilding.terrain";

        public string DisplayName => "Terrain Toolkit";

        public string Description => "Create terrains, shape them with noise or a heightmap, sculpt with rules and paint the layers automatically.";

        public StudioCategory Category => StudioCategory.WorldBuilding;

        public void Open() => TerrainToolkitWindow.Open();
    }
}
