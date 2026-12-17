using UnityEngine;
using UnityEngine.UIElements;

namespace Studio.Editor.Modules.LevelDesign
{
    /// <summary>Gives a button the look of a small colour sample. Inline, so it also works in inspectors.</summary>
    internal static class BlockoutSwatch
    {
        public static void Style(Button button, Color colour, bool selected = false)
        {
            var style = button.style;
            style.width = 22;
            style.height = 22;
            style.minWidth = 22;
            style.marginLeft = 0;
            style.marginRight = 4;
            style.marginTop = 0;
            style.marginBottom = 4;
            style.paddingLeft = 0;
            style.paddingRight = 0;
            style.backgroundColor = new Color(colour.r, colour.g, colour.b, 1f);
            var border = selected ? 2f : 1f;
            var borderColour = selected ? new Color(0.35f, 0.65f, 1f, 1f) : new Color(0f, 0f, 0f, 0.4f);
            style.borderTopWidth = border;
            style.borderBottomWidth = border;
            style.borderLeftWidth = border;
            style.borderRightWidth = border;
            style.borderTopColor = borderColour;
            style.borderBottomColor = borderColour;
            style.borderLeftColor = borderColour;
            style.borderRightColor = borderColour;
            style.borderTopLeftRadius = 3;
            style.borderTopRightRadius = 3;
            style.borderBottomLeftRadius = 3;
            style.borderBottomRightRadius = 3;
        }
    }
}
