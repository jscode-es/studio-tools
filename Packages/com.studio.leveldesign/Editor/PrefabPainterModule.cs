using Studio.Editor.Core;

namespace Studio.Editor.Modules.LevelDesign
{
    /// <summary>Registers the Prefab Painter in the module catalogue.</summary>
    public sealed class PrefabPainterModule : IStudioModule
    {
        public string Id => "studio.leveldesign.prefabpainter";

        public string DisplayName => "Prefab Painter";

        public string Description => "Paint or place prefabs on any surface with shared palettes, a scatter brush and one Undo step per stroke.";

        public StudioCategory Category => StudioCategory.LevelDesign;

        public void Open() => PrefabPainterWindow.Open();
    }
}
