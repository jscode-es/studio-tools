using Studio.Editor.Core;

namespace Studio.Editor.Modules.LightingRendering
{
    /// <summary>Registers the Lighting and Rendering tools in the module catalogue.</summary>
    public sealed class RenderingModule : IStudioModule
    {
        public string Id => "studio.rendering.tools";

        public string DisplayName => "Lighting & Rendering";

        public string Description => "Lighting presets, a background bake manager and a render validator, on the native RenderSettings and Lightmapping APIs.";

        public StudioCategory Category => StudioCategory.LightingRendering;

        public void Open() => RenderingWindow.Open();
    }
}
