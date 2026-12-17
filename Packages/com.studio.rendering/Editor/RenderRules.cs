namespace Studio.Editor.Modules.LightingRendering
{
    /// <summary>An immutable copy of the validator's settings for one run.</summary>
    public sealed class RenderRules
    {
        public RenderRules(int maxRealtimeLights, int maxShadowedLights, bool flagBuiltInShaders, bool flagEmptyBaseMap, bool flagMissingLightmapUv)
        {
            MaxRealtimeLights = maxRealtimeLights;
            MaxShadowedLights = maxShadowedLights;
            FlagBuiltInShaders = flagBuiltInShaders;
            FlagEmptyBaseMap = flagEmptyBaseMap;
            FlagMissingLightmapUv = flagMissingLightmapUv;
        }

        /// <summary>A scene with more enabled realtime lights than this (the directional sun does not count) is flagged. 0 disables the check.</summary>
        public int MaxRealtimeLights { get; }

        /// <summary>A scene with more realtime or mixed lights with shadows than this is flagged. 0 disables the check.</summary>
        public int MaxShadowedLights { get; }

        public bool FlagBuiltInShaders { get; }

        public bool FlagEmptyBaseMap { get; }

        public bool FlagMissingLightmapUv { get; }

        public static RenderRules Default()
        {
            return new RenderRules(8, 4, true, false, true);
        }
    }
}
