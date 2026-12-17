using System.Collections.Generic;
using Studio.Runtime.LevelDesign;
using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.LevelDesign
{
    /// <summary>A small thumbnail of a preset: its shape drawn at an angle and shaded, in the colour of its role.</summary>
    internal sealed class BlockoutPreviewElement : VisualElement
    {
        private const float Margin = 6f;

        private static readonly Dictionary<BlockoutPreset, IReadOnlyList<BlockoutPreviewTriangle>> s_cache =
            new Dictionary<BlockoutPreset, IReadOnlyList<BlockoutPreviewTriangle>>();

        private readonly BlockoutPreset _preset;
        private readonly IReadOnlyList<BlockoutPreviewTriangle> _triangles;
        private Color _colour;

        public BlockoutPreviewElement(BlockoutPreset preset)
        {
            _preset = preset;
            if (!s_cache.TryGetValue(preset, out _triangles))
            {
                _triangles = BlockoutPreviewProjector.Project(BlockoutMeshBuilder.Build(preset.ToParameters()));
                s_cache[preset] = _triangles;
            }

            style.height = 64;
            style.flexShrink = 0;
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
            RefreshColour();
        }

        /// <summary>Takes the working colour of the kit, so every thumbnail shows the colour new pieces will have.</summary>
        public void RefreshColour()
        {
            _colour = BlockoutColorState.Current;
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            var rect = contentRect;
            var side = Mathf.Min(rect.width, rect.height) - 2f * Margin;
            if (side < 4f)
            {
                return;
            }

            var painter = context.painter2D;
            var isVolume = _preset.Role == BlockoutRole.Zone || _preset.Role == BlockoutRole.Trigger;
            var alpha = isVolume ? 0.6f : 1f;
            painter.lineWidth = 1f;
            foreach (var triangle in _triangles)
            {
                var colour = new Color(_colour.r * triangle.Shade, _colour.g * triangle.Shade, _colour.b * triangle.Shade, alpha);
                painter.BeginPath();
                painter.MoveTo(ToPoint(triangle.A, rect, side));
                painter.LineTo(ToPoint(triangle.B, rect, side));
                painter.LineTo(ToPoint(triangle.C, rect, side));
                painter.ClosePath();
                painter.fillColor = colour;
                painter.Fill();

                // A thin outline in the same colour hides the hairline seams between neighbouring triangles.
                painter.strokeColor = colour;
                painter.Stroke();
            }
        }

        private static Vector2 ToPoint(Vector2 unit, Rect rect, float side)
        {
            return new Vector2(rect.center.x + (unit.x - 0.5f) * side, rect.center.y + (unit.y - 0.5f) * side);
        }
    }
}
