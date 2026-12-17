using System.Collections.Generic;

namespace Studio.Editor.Modules.LightingRendering
{
    /// <summary>How serious a render finding is. Errors are things that cannot be right; warnings are probable mistakes.</summary>
    public enum RenderSeverity
    {
        Error,
        Warning,
        Info
    }

    /// <summary>The checks of the render validator.</summary>
    public enum RenderRule
    {
        BrokenShader,
        BuiltInShader,
        EmptyMaterialSlot,
        EmptyBaseMap,
        TooManyRealtimeLights,
        TooManyShadowedLights,
        MissingLightmapUv,
        BakeNeeded,
        SkyboxMissing
    }

    /// <summary>One thing the validator found: what is wrong and where to look.</summary>
    public sealed class RenderFinding
    {
        public RenderFinding(RenderRule rule, RenderSeverity severity, string message, string location, string assetPath)
        {
            Rule = rule;
            Severity = severity;
            Message = message;
            Location = location ?? string.Empty;
            AssetPath = assetPath ?? string.Empty;
        }

        public RenderRule Rule { get; }

        public RenderSeverity Severity { get; }

        public string Message { get; }

        /// <summary>A scene object path or a scene name.</summary>
        public string Location { get; }

        /// <summary>The asset to select when the row is clicked. Empty when the finding is about a scene object.</summary>
        public string AssetPath { get; }
    }

    /// <summary>The result of one validation run.</summary>
    public sealed class RenderReport
    {
        public RenderReport(List<RenderFinding> findings, int scenes, int materials, int renderers, int lights)
        {
            Findings = findings;
            Scenes = scenes;
            Materials = materials;
            Renderers = renderers;
            Lights = lights;
        }

        public List<RenderFinding> Findings { get; }

        public int Scenes { get; }

        public int Materials { get; }

        public int Renderers { get; }

        public int Lights { get; }

        public int Count(RenderSeverity severity)
        {
            var count = 0;
            for (var i = 0; i < Findings.Count; i++)
            {
                if (Findings[i].Severity == severity)
                {
                    count++;
                }
            }

            return count;
        }

        public string Summary()
        {
            return Scenes + " scene(s), " + Renderers + " renderer(s), " + Materials + " material(s), " + Lights + " light(s): "
                   + Count(RenderSeverity.Error) + " error(s), " + Count(RenderSeverity.Warning) + " warning(s).";
        }
    }
}
