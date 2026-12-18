using Studio.Editor.Core;

namespace Studio.Editor.Modules.LevelDesign
{
    /// <summary>Registers the Decals tool in the module catalogue. It exists only when the Universal Render Pipeline is installed.</summary>
    public sealed class DecalModule : IStudioModule
    {
        public string Id => "studio.leveldesign.decals";

        public string DisplayName => "Decals";

        public string Description => "Check and enable URP decals, turn decal materials into prefabs the Prefab Painter can paint flat on any surface, and place a decal in the Scene view.";

        public StudioCategory Category => StudioCategory.LevelDesign;

        public void Open() => DecalToolsWindow.Open();
    }
}
