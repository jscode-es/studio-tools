using Studio.Editor.Core;

namespace Studio.Editor.Modules.LevelDesign
{
    /// <summary>What the decal tools need to know about the project, gathered once so the rules can be tested without Unity objects.</summary>
    public readonly struct DecalFacts
    {
        public DecalFacts(bool usesUrp, int rendererCount, int renderersWithDecals, int invalidMaterials)
        {
            UsesUrp = usesUrp;
            RendererCount = rendererCount;
            RenderersWithDecals = renderersWithDecals;
            InvalidMaterials = invalidMaterials;
        }

        public bool UsesUrp { get; }

        /// <summary>Universal renderers of the active pipeline asset that can have the Decal Renderer Feature.</summary>
        public int RendererCount { get; }

        public int RenderersWithDecals { get; }

        /// <summary>Materials in the selection that cannot render as a decal.</summary>
        public int InvalidMaterials { get; }
    }

    /// <summary>The messages of the Decals window.</summary>
    public static class DecalChecks
    {
        public static void Evaluate(StudioInspectorReport report, DecalFacts facts)
        {
            report
                .When(!facts.UsesUrp, StudioMessageSeverity.Error, "The project is not using the Universal Render Pipeline. Decal projectors only work with URP.")
                .When(facts.UsesUrp && facts.RendererCount == 0, StudioMessageSeverity.Warning, "The pipeline asset has no Universal Renderer, so there is nowhere to enable decals.")
                .When(
                    facts.RendererCount > 0 && facts.RenderersWithDecals < facts.RendererCount,
                    StudioMessageSeverity.Warning,
                    (facts.RendererCount - facts.RenderersWithDecals) + " of " + facts.RendererCount + " renderer(s) do not have the Decal Renderer Feature, so decals will not show. Press Enable decals.")
                .When(
                    facts.InvalidMaterials > 0,
                    StudioMessageSeverity.Warning,
                    facts.InvalidMaterials + " selected material(s) cannot render as a decal. Make them from a Decal Shader Graph (Create > Shader Graph > URP > Decal Shader Graph).")
                .When(
                    facts.UsesUrp && facts.RendererCount > 0 && facts.RenderersWithDecals == facts.RendererCount && facts.InvalidMaterials == 0,
                    StudioMessageSeverity.Info,
                    "Decals are enabled.");
        }
    }
}
