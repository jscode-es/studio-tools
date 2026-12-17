using System;
using System.Collections.Generic;
using System.Security;

namespace Studio.Editor.Modules.UiKit
{
    /// <summary>A screen the generator can create: its UXML and the names the Screen Controller should bind.</summary>
    public sealed class UiScreenTemplate
    {
        public UiScreenTemplate(
            string id,
            string displayName,
            string description,
            string uxmlBody,
            string[] buttons,
            string[] sliders,
            string[] toggles,
            bool startHidden,
            bool pauseTime,
            string defaultFocus,
            bool bindsOptions = false)
        {
            Id = id;
            DisplayName = displayName;
            Description = description;
            UxmlBody = uxmlBody;
            Buttons = buttons;
            Sliders = sliders;
            Toggles = toggles;
            StartHidden = startHidden;
            PauseTime = pauseTime;
            DefaultFocus = defaultFocus;
            BindsOptions = bindsOptions;
        }

        public string Id { get; }

        public string DisplayName { get; }

        public string Description { get; }

        /// <summary>The UXML content of the screen, with the <c>{{Title}}</c> placeholder.</summary>
        public string UxmlBody { get; }

        public string[] Buttons { get; }

        public string[] Sliders { get; }

        public string[] Toggles { get; }

        public bool StartHidden { get; }

        /// <summary>The screen freezes the game while visible (a pause menu).</summary>
        public bool PauseTime { get; }

        public string DefaultFocus { get; }

        /// <summary>The screen is the options menu: the generator adds the Options Screen component, which saves and applies the choices.</summary>
        public bool BindsOptions { get; }
    }

    /// <summary>The screen templates and the UXML wrapper around them.</summary>
    public static class UiTemplates
    {
        public const string KitStylePath = "project://database/Packages/com.studio.uikit/Runtime/Styles/StudioKit.uss";
        public const string OverridesStylePath = "project://database/Assets/_Project/UI/Theme/StudioThemeOverrides.uss";
        public const string TitlePlaceholder = "{{Title}}";

        private static readonly Dictionary<string, UiScreenTemplate> s_byId = new Dictionary<string, UiScreenTemplate>();

        private static readonly UiScreenTemplate[] s_all =
        {
            new UiScreenTemplate(
                "main-menu",
                "Main menu",
                "Title, Play, Options and Quit, with a confirmation dialog before quitting.",
                @"    <ui:VisualElement class=""sk-screen"">
        <ui:VisualElement class=""sk-panel sk-panel--menu"">
            <ui:Label text=""{{Title}}"" class=""sk-title"" />
            <ui:Button name=""play"" text=""Play"" class=""sk-button sk-button--primary sk-focus-default"" />
            <ui:Button name=""options"" text=""Options"" class=""sk-button"" />
            <ui:Button name=""quit"" text=""Quit"" class=""sk-button sk-button--danger"" />
        </ui:VisualElement>
        <sk:StudioDialog name=""quit-dialog"" title=""Quit the game?"" message=""Unsaved progress will be lost."" confirm-text=""Quit"" cancel-text=""Stay"" show-cancel=""true"" open-button=""quit"" />
    </ui:VisualElement>",
                new[] { "play", "options", "quit" },
                new string[0],
                new string[0],
                false,
                false,
                "play"),

            new UiScreenTemplate(
                "pause",
                "Pause menu",
                "Resume, Options and Quit to menu. Starts hidden and freezes the game while it is visible.",
                @"    <ui:VisualElement class=""sk-screen sk-screen--scrim"">
        <ui:VisualElement class=""sk-panel sk-panel--menu"">
            <ui:Label text=""{{Title}}"" class=""sk-heading"" />
            <ui:Button name=""resume"" text=""Resume"" class=""sk-button sk-button--primary sk-focus-default"" />
            <ui:Button name=""options"" text=""Options"" class=""sk-button"" />
            <ui:Button name=""quit-to-menu"" text=""Quit to menu"" class=""sk-button sk-button--danger"" />
        </ui:VisualElement>
    </ui:VisualElement>",
                new[] { "resume", "options", "quit-to-menu" },
                new string[0],
                new string[0],
                true,
                true,
                "resume"),

            new UiScreenTemplate(
                "options",
                "Options",
                "Volume, resolution, quality, full screen, vertical sync, language, subtitles and controls. Connected to Studio Options: it saves and applies the choices.",
                @"    <ui:VisualElement class=""sk-screen"">
        <ui:VisualElement class=""sk-panel sk-panel--wide"">
            <ui:Label text=""{{Title}}"" class=""sk-heading"" />
            <ui:Slider name=""master-volume"" label=""Master volume"" low-value=""0"" high-value=""1"" value=""1"" class=""sk-slider sk-focus-default"" />
            <ui:Slider name=""music-volume"" label=""Music volume"" low-value=""0"" high-value=""1"" value=""0.8"" class=""sk-slider"" />
            <ui:Slider name=""sfx-volume"" label=""Effects volume"" low-value=""0"" high-value=""1"" value=""1"" class=""sk-slider"" />
            <ui:DropdownField name=""resolution"" label=""Resolution"" class=""sk-dropdown"" />
            <ui:DropdownField name=""quality"" label=""Quality"" class=""sk-dropdown"" />
            <ui:Toggle name=""fullscreen"" label=""Fullscreen"" class=""sk-toggle"" />
            <ui:Toggle name=""vsync"" label=""Vertical sync"" class=""sk-toggle"" />
            <ui:DropdownField name=""language"" label=""Language"" class=""sk-dropdown"" />
            <ui:Toggle name=""subtitles"" label=""Subtitles"" class=""sk-toggle"" />
            <ui:Slider name=""sensitivity"" label=""Look sensitivity"" low-value=""0.1"" high-value=""3"" value=""1"" class=""sk-slider"" />
            <ui:Toggle name=""invert-y"" label=""Invert Y axis"" class=""sk-toggle"" />
            <ui:VisualElement class=""sk-row"">
                <ui:Button name=""reset"" text=""Reset"" class=""sk-button"" />
                <ui:Button name=""back"" text=""Back"" class=""sk-button sk-button--primary"" />
            </ui:VisualElement>
        </ui:VisualElement>
    </ui:VisualElement>",
                new[] { "back" },
                new[] { "master-volume", "music-volume", "sfx-volume", "sensitivity" },
                new[] { "fullscreen", "vsync", "subtitles", "invert-y" },
                false,
                false,
                "master-volume",
                true),

            new UiScreenTemplate(
                "loading",
                "Loading",
                "A title, a progress bar and a hint. Drive the bar from code through its element name.",
                @"    <ui:VisualElement class=""sk-screen"">
        <ui:VisualElement class=""sk-panel sk-panel--wide"">
            <ui:Label text=""{{Title}}"" class=""sk-heading"" />
            <ui:ProgressBar name=""loading-bar"" value=""0"" class=""sk-progress"" />
            <ui:Label name=""loading-hint"" text=""Preparing the level..."" class=""sk-label sk-label--muted sk-label--center"" />
        </ui:VisualElement>
    </ui:VisualElement>",
                new string[0],
                new string[0],
                new string[0],
                false,
                false,
                null),

            new UiScreenTemplate(
                "gallery",
                "Component gallery",
                "Every component on one screen, to check a theme change at a glance.",
                @"    <ui:VisualElement class=""sk-screen"">
        <ui:VisualElement class=""sk-panel sk-panel--wide"">
            <ui:Label text=""{{Title}}"" class=""sk-heading"" />
            <ui:VisualElement class=""sk-row"">
                <ui:Button name=""primary"" text=""Primary"" class=""sk-button sk-button--primary sk-focus-default"" />
                <ui:Button name=""secondary"" text=""Secondary"" class=""sk-button"" />
                <ui:Button name=""danger"" text=""Danger"" class=""sk-button sk-button--danger"" />
                <ui:Button name=""small"" text=""Small"" class=""sk-button sk-button--small"" tooltip=""Tooltips use the Studio theme."" />
            </ui:VisualElement>
            <ui:Slider name=""slider"" label=""Slider"" low-value=""0"" high-value=""1"" value=""0.5"" class=""sk-slider"" />
            <ui:Toggle name=""toggle"" label=""Toggle"" class=""sk-toggle"" />
            <ui:ProgressBar name=""progress"" value=""60"" class=""sk-progress"" />
            <sk:StudioHealthBar name=""health"" value=""75"" max-value=""100"" low-threshold=""0.5"" critical-threshold=""0.25"" show-label=""true"" />
            <sk:StudioHealthBar name=""health-low"" value=""40"" max-value=""100"" low-threshold=""0.5"" critical-threshold=""0.25"" show-label=""true"" />
            <sk:StudioHealthBar name=""health-critical"" value=""15"" max-value=""100"" low-threshold=""0.5"" critical-threshold=""0.25"" show-label=""true"" />
            <ui:Button name=""open-dialog"" text=""Open dialog"" class=""sk-button"" />
        </ui:VisualElement>
        <sk:StudioDialog name=""sample-dialog"" title=""Dialog"" message=""A dialog with a confirm and a cancel button."" open-button=""open-dialog"" show-cancel=""true"" />
    </ui:VisualElement>",
                new[] { "primary", "secondary", "danger", "small", "open-dialog" },
                new[] { "slider" },
                new[] { "toggle" },
                false,
                false,
                "primary"),
        };

        static UiTemplates()
        {
            foreach (var template in s_all)
            {
                s_byId[template.Id] = template;
            }
        }

        public static IReadOnlyList<UiScreenTemplate> All => s_all;

        public static UiScreenTemplate Find(string id)
        {
            return id != null && s_byId.TryGetValue(id, out var template) ? template : null;
        }

        /// <summary>The complete UXML file for a template: namespaces, both style sheets and the screen.</summary>
        public static string Render(UiScreenTemplate template, string title)
        {
            if (template == null)
            {
                throw new ArgumentNullException(nameof(template));
            }

            var safeTitle = SecurityElement.Escape(string.IsNullOrWhiteSpace(title) ? template.DisplayName : title.Trim());
            var body = template.UxmlBody.Replace(TitlePlaceholder, safeTitle);
            return "<ui:UXML xmlns:ui=\"UnityEngine.UIElements\" xmlns:sk=\"Studio.Runtime.UIKit\" editor-extension-mode=\"False\">\n"
                   + "    <Style src=\"" + KitStylePath + "\" />\n"
                   + "    <Style src=\"" + OverridesStylePath + "\" />\n"
                   + body + "\n"
                   + "</ui:UXML>\n";
        }

        /// <summary>Turns "Main Menu!" into "MainMenu" so it is safe as a folder and file name. Empty when nothing is left.</summary>
        public static string SanitizeName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return string.Empty;
            }

            var builder = new System.Text.StringBuilder();
            var upperNext = true;
            foreach (var character in name)
            {
                if (char.IsLetterOrDigit(character) && character < 128)
                {
                    builder.Append(upperNext ? char.ToUpperInvariant(character) : character);
                    upperNext = false;
                }
                else
                {
                    upperNext = true;
                }
            }

            if (builder.Length > 0 && char.IsDigit(builder[0]))
            {
                builder.Insert(0, "Screen");
            }

            return builder.ToString();
        }
    }
}
