using Studio.Editor.Core;
using UnityEditor;
using UnityEngine.UIElements;

namespace Studio.Editor.UI
{
    /// <summary>Applies the shared Studio style sheet to a window and makes it adapt to its size.</summary>
    public static class StudioTheme
    {
        /// <summary>Class added to the root of a window while the user prefers the compact density.</summary>
        public const string CompactDensityClass = "studio-density-compact";

        private const string StyleSheetPath = StudioPaths.PackageRoot + "/Editor/UI/Styles/StudioTheme.uss";

        public static void Apply(VisualElement root)
        {
            var styleSheet = AssetDatabase.LoadAssetAtPath<StyleSheet>(StyleSheetPath);
            if (styleSheet == null)
            {
                StudioLog.Warning($"Style sheet not found at '{StyleSheetPath}'.");
                return;
            }

            root.styleSheets.Add(styleSheet);
            StudioResponsive.Install(root);
            InstallDensity(root);

            // The window adds its own content after this call, so the "?" button is added once that is done.
            root.schedule.Execute(() => StudioHelpButton.AttachToOwner(root)).ExecuteLater(0);
        }

        // The window follows the preference while it is open: changing it in the settings applies at once.
        private static void InstallDensity(VisualElement root)
        {
            void Refresh()
            {
                root.EnableInClassList(CompactDensityClass, StudioInterfacePreferences.Density == StudioDensity.Compact);
            }

            Refresh();
            root.RegisterCallback<AttachToPanelEvent>(evt =>
            {
                StudioInterfacePreferences.Changed -= Refresh;
                StudioInterfacePreferences.Changed += Refresh;
                Refresh();
            });
            root.RegisterCallback<DetachFromPanelEvent>(evt => StudioInterfacePreferences.Changed -= Refresh);
        }
    }
}
