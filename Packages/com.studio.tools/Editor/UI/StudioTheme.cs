using Studio.Editor.Core;
using UnityEditor;
using UnityEngine.UIElements;

namespace Studio.Editor.UI
{
    /// <summary>Applies the shared Studio style sheet to a window and makes it adapt to its size.</summary>
    public static class StudioTheme
    {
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

            // The window adds its own content after this call, so the "?" button is added once that is done.
            root.schedule.Execute(() => StudioHelpButton.AttachToOwner(root)).ExecuteLater(0);
        }
    }
}
