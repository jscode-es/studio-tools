using System;
using Studio.Editor.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Studio.Editor.Modules.LevelDesign
{
    /// <summary>Creates and finds the two materials every blockout piece uses: an opaque one and a see-through one.</summary>
    public static class BlockoutMaterials
    {
        public const string ShaderName = "Studio/Blockout Grid";
        public const string SolidName = "M_BlockoutGrid";
        public const string VolumeName = "M_BlockoutVolume";

        /// <summary>Returns the material, creating it the first time. Null when the shader cannot be found.</summary>
        public static Material Get(bool seeThrough)
        {
            var path = $"{BlockoutSettings.instance.MaterialFolder}/{(seeThrough ? VolumeName : SolidName)}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
                return existing;
            }

            var shader = Shader.Find(ShaderName);
            if (shader == null)
            {
                StudioLog.Error($"Shader '{ShaderName}' was not found. Is the Universal Render Pipeline installed?");
                return null;
            }

            EnsureFolder(BlockoutSettings.instance.MaterialFolder);
            var material = new Material(shader) { name = seeThrough ? VolumeName : SolidName };
            Configure(material, seeThrough);
            AssetDatabase.CreateAsset(material, path);
            AssetDatabase.SaveAssets();
            return material;
        }

        /// <summary>Applies the project's grid size to both materials, creating them if needed.</summary>
        public static void ApplyGridSize()
        {
            foreach (var seeThrough in new[] { false, true })
            {
                var material = Get(seeThrough);
                if (material == null)
                {
                    continue;
                }

                material.SetFloat("_CellSize", BlockoutSettings.instance.GridSize);
                EditorUtility.SetDirty(material);
            }

            AssetDatabase.SaveAssets();
        }

        private static void Configure(Material material, bool seeThrough)
        {
            material.SetFloat("_CellSize", BlockoutSettings.instance.GridSize);
            if (!seeThrough)
            {
                material.SetFloat("_SrcBlend", (float)BlendMode.One);
                material.SetFloat("_DstBlend", (float)BlendMode.Zero);
                material.SetFloat("_ZWrite", 1f);
                material.renderQueue = (int)RenderQueue.Geometry;
                return;
            }

            // Zones and triggers are see-through volumes: they blend, never write depth and cast no shadow.
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)RenderQueue.Transparent;
            material.SetShaderPassEnabled("ShadowCaster", false);
            material.SetShaderPassEnabled("DepthOnly", false);
            material.SetFloat("_LineStrength", 1.3f);
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
            {
                return;
            }

            var parent = folder.Substring(0, folder.LastIndexOf('/'));
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folder.Substring(folder.LastIndexOf('/') + 1));
        }
    }
}
