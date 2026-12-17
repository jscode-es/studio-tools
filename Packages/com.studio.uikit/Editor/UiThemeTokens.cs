using System.Collections.Generic;

namespace Studio.Editor.Modules.UiKit
{
    public enum UiTokenKind
    {
        Color,
        Length,
    }

    /// <summary>One variable of the UI Kit theme, written as <c>--sk-&lt;Name&gt;</c> in USS.</summary>
    public sealed class UiThemeToken
    {
        public UiThemeToken(string group, string name, string defaultValue, UiTokenKind kind, string label)
        {
            Group = group;
            Name = name;
            DefaultValue = defaultValue;
            Kind = kind;
            Label = label;
        }

        public string Group { get; }

        /// <summary>The variable name without the <c>--sk-</c> prefix.</summary>
        public string Name { get; }

        public string DefaultValue { get; }

        public UiTokenKind Kind { get; }

        public string Label { get; }
    }

    /// <summary>The variables the theme exposes. They must match the <c>:root</c> block of <c>StudioKit.uss</c>.</summary>
    public static class UiThemeTokens
    {
        public const string Prefix = "--sk-";

        public static readonly IReadOnlyList<UiThemeToken> All = new List<UiThemeToken>
        {
            new UiThemeToken("Colors", "color-primary", "#3B82F6", UiTokenKind.Color, "Primary"),
            new UiThemeToken("Colors", "color-primary-hover", "#60A5FA", UiTokenKind.Color, "Primary (hover)"),
            new UiThemeToken("Colors", "color-primary-active", "#2563EB", UiTokenKind.Color, "Primary (pressed)"),
            new UiThemeToken("Colors", "color-secondary", "#475569", UiTokenKind.Color, "Secondary"),
            new UiThemeToken("Colors", "color-secondary-hover", "#64748B", UiTokenKind.Color, "Secondary (hover)"),
            new UiThemeToken("Colors", "color-danger", "#DC2626", UiTokenKind.Color, "Danger"),
            new UiThemeToken("Colors", "color-danger-hover", "#EF4444", UiTokenKind.Color, "Danger (hover)"),
            new UiThemeToken("Colors", "color-success", "#16A34A", UiTokenKind.Color, "Success"),
            new UiThemeToken("Colors", "color-warning", "#F59E0B", UiTokenKind.Color, "Warning"),
            new UiThemeToken("Colors", "color-background", "#0F172A", UiTokenKind.Color, "Screen background"),
            new UiThemeToken("Colors", "color-surface", "#1E293B", UiTokenKind.Color, "Panel"),
            new UiThemeToken("Colors", "color-surface-hover", "#334155", UiTokenKind.Color, "Panel (hover)"),
            new UiThemeToken("Colors", "color-scrim", "#000000A0", UiTokenKind.Color, "Scrim behind dialogs"),
            new UiThemeToken("Colors", "color-text", "#F8FAFC", UiTokenKind.Color, "Text"),
            new UiThemeToken("Colors", "color-text-muted", "#94A3B8", UiTokenKind.Color, "Text (muted)"),
            new UiThemeToken("Colors", "color-border", "#475569", UiTokenKind.Color, "Border"),
            new UiThemeToken("Colors", "color-focus", "#FACC15", UiTokenKind.Color, "Keyboard and gamepad focus"),
            new UiThemeToken("Spacing", "space-xs", "4px", UiTokenKind.Length, "Extra small"),
            new UiThemeToken("Spacing", "space-sm", "8px", UiTokenKind.Length, "Small"),
            new UiThemeToken("Spacing", "space-md", "16px", UiTokenKind.Length, "Medium"),
            new UiThemeToken("Spacing", "space-lg", "24px", UiTokenKind.Length, "Large"),
            new UiThemeToken("Spacing", "space-xl", "40px", UiTokenKind.Length, "Extra large"),
            new UiThemeToken("Shape", "radius-sm", "4px", UiTokenKind.Length, "Corner radius (small)"),
            new UiThemeToken("Shape", "radius-md", "8px", UiTokenKind.Length, "Corner radius (medium)"),
            new UiThemeToken("Shape", "button-height", "48px", UiTokenKind.Length, "Button height"),
            new UiThemeToken("Typography", "font-size-sm", "14px", UiTokenKind.Length, "Text (small)"),
            new UiThemeToken("Typography", "font-size-md", "18px", UiTokenKind.Length, "Text (medium)"),
            new UiThemeToken("Typography", "font-size-lg", "24px", UiTokenKind.Length, "Heading"),
            new UiThemeToken("Typography", "font-size-xl", "48px", UiTokenKind.Length, "Title"),
        };

        public static UiThemeToken Find(string name)
        {
            for (var i = 0; i < All.Count; i++)
            {
                if (All[i].Name == name)
                {
                    return All[i];
                }
            }

            return null;
        }
    }
}
