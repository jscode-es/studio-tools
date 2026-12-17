using System.Collections.Generic;
using UnityEngine;

namespace Studio.Editor.Modules.LightingRendering
{
    /// <summary>What the validator needs to know about a material. Plain data, so the rules need no Unity objects.</summary>
    public sealed class MaterialInfo
    {
        public string Name = string.Empty;

        /// <summary>Asset path, or empty for a material that only exists in a scene.</summary>
        public string AssetPath = string.Empty;

        public string ShaderName = string.Empty;

        /// <summary>The shader is missing, failed to compile or is not supported on this machine (the material shows pink).</summary>
        public bool ShaderBroken;

        /// <summary>The material has a base map slot (<c>_BaseMap</c> or <c>_MainTex</c>) with no texture.</summary>
        public bool BaseMapEmpty;

        /// <summary>Path of the first scene object that uses it, or empty.</summary>
        public string UsedBy = string.Empty;
    }

    /// <summary>What the validator needs to know about a renderer.</summary>
    public sealed class RendererInfo
    {
        public string Path = string.Empty;

        public string SceneName = string.Empty;

        /// <summary>Material slots that hold no material.</summary>
        public int EmptySlots;

        /// <summary>The object contributes to global illumination (Static &gt; Contribute GI) and receives lightmaps.</summary>
        public bool ReceivesLightmaps;

        public string MeshName = string.Empty;

        /// <summary>The mesh is an asset (not built in, not procedural), so its lightmap UVs can be judged.</summary>
        public bool MeshIsAsset;

        public bool MeshHasLightmapUv = true;
    }

    /// <summary>What the validator needs to know about a light.</summary>
    public sealed class LightInfo
    {
        public string Path = string.Empty;

        public string SceneName = string.Empty;

        public LightType Type = LightType.Point;

        public bool Realtime;

        public bool Baked;

        public bool Mixed;

        public bool CastsShadows;
    }

    /// <summary>What the validator needs to know about a loaded scene.</summary>
    public sealed class SceneInfo
    {
        public string Name = string.Empty;

        public bool HasLightingData;
    }

    /// <summary>Everything the validator looks at, collected once so the rules are plain functions.</summary>
    public sealed class RenderSnapshot
    {
        public readonly List<SceneInfo> Scenes = new List<SceneInfo>();

        public readonly List<RendererInfo> Renderers = new List<RendererInfo>();

        public readonly List<MaterialInfo> Materials = new List<MaterialInfo>();

        public readonly List<LightInfo> Lights = new List<LightInfo>();

        /// <summary>The project renders with the Universal Render Pipeline, so Built-in shaders do not belong.</summary>
        public bool PipelineIsUniversal;

        /// <summary>The ambient mode of the active scene is Skybox.</summary>
        public bool AmbientUsesSkybox;

        /// <summary>The active scene has a skybox material.</summary>
        public bool SkyboxAssigned = true;

        public string ActiveSceneName = string.Empty;
    }
}
