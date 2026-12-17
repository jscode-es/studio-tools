using System;

namespace Studio.Editor.Modules.LightingRendering
{
    /// <summary>Tells shaders of the Built-in pipeline from the ones that work under the Universal Render Pipeline.</summary>
    public static class ShaderNames
    {
        /// <summary>
        /// True for the shaders that only render correctly in the Built-in pipeline: Standard and its variants, the legacy
        /// shaders, the Mobile and Nature families and the Standard particle shaders. Universal, Shader Graph, Sprites, UI,
        /// TextMeshPro and Unlit-like shaders are fine.
        /// </summary>
        public static bool IsBuiltInPipelineShader(string shaderName)
        {
            if (string.IsNullOrEmpty(shaderName))
            {
                return false;
            }

            return string.Equals(shaderName, "Standard", StringComparison.Ordinal)
                   || shaderName.StartsWith("Standard (", StringComparison.Ordinal)
                   || shaderName.StartsWith("Legacy Shaders/", StringComparison.Ordinal)
                   || shaderName.StartsWith("Mobile/", StringComparison.Ordinal)
                   || shaderName.StartsWith("Nature/", StringComparison.Ordinal)
                   || shaderName.StartsWith("Particles/Standard", StringComparison.Ordinal);
        }

        /// <summary>The name Unity gives the shader it shows when a material's own shader is missing or failed to compile.</summary>
        public static bool IsErrorShader(string shaderName)
        {
            return string.Equals(shaderName, "Hidden/InternalErrorShader", StringComparison.Ordinal);
        }
    }
}
