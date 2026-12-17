using UnityEngine;

namespace Studio.Runtime.Interaction
{
    /// <summary>
    /// Tints the renderers of an object through a property block, so shared materials are never modified. Works with
    /// shaders that use <c>_BaseColor</c> (URP) or <c>_Color</c> (built-in).
    /// </summary>
    internal sealed class RendererTint
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private readonly Renderer[] _renderers;
        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        private bool _applied;

        public RendererTint(Renderer[] renderers)
        {
            _renderers = renderers ?? new Renderer[0];
        }

        public void Apply(Color tint, float strength)
        {
            for (var r = 0; r < _renderers.Length; r++)
            {
                var renderer = _renderers[r];
                if (renderer == null)
                {
                    continue;
                }

                var materials = renderer.sharedMaterials;
                for (var i = 0; i < materials.Length; i++)
                {
                    var material = materials[i];
                    if (material == null)
                    {
                        continue;
                    }

                    var property = ColourProperty(material);
                    if (property == 0)
                    {
                        continue;
                    }

                    renderer.GetPropertyBlock(_block, i);
                    _block.SetColor(property, Color.Lerp(material.GetColor(property), tint, Mathf.Clamp01(strength)));
                    renderer.SetPropertyBlock(_block, i);
                }
            }

            _applied = true;
        }

        public void Clear()
        {
            if (!_applied)
            {
                return;
            }

            for (var r = 0; r < _renderers.Length; r++)
            {
                var renderer = _renderers[r];
                if (renderer == null)
                {
                    continue;
                }

                var count = renderer.sharedMaterials.Length;
                for (var i = 0; i < count; i++)
                {
                    renderer.SetPropertyBlock(null, i);
                }
            }

            _applied = false;
        }

        private static int ColourProperty(Material material)
        {
            if (material.HasProperty(BaseColorId))
            {
                return BaseColorId;
            }

            return material.HasProperty(ColorId) ? ColorId : 0;
        }
    }
}
