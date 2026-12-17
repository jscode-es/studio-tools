using Studio.Editor.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace Studio.Editor.UI
{
    /// <summary>
    /// Adds a small "?" button to the corner of a Studio window. It opens the documentation of the package the
    /// window comes from. <see cref="StudioTheme.Apply"/> adds it, so a module needs no extra code.
    /// </summary>
    public static class StudioHelpButton
    {
        public const string ClassName = "studio-help-button";

        /// <summary>Add this class to a window root that must not get the button, such as the documentation window itself.</summary>
        public const string OptOutClass = "studio-no-help";

        /// <summary>Finds the Studio window that owns <paramref name="root"/> and gives it the button. Other roots are ignored.</summary>
        public static void AttachToOwner(VisualElement root)
        {
            if (root == null || root.ClassListContains(OptOutClass))
            {
                return;
            }

            foreach (var window in Resources.FindObjectsOfTypeAll<EditorWindow>())
            {
                if (!IsStudioWindow(window))
                {
                    continue;
                }

                if (window.rootVisualElement == root)
                {
                    Attach(root, window);
                    return;
                }
            }
        }

        public static void Attach(VisualElement root, EditorWindow window)
        {
            if (root == null || window == null || root.Q<Button>(className: ClassName) != null)
            {
                return;
            }

            var package = PackageInfo.FindForAssembly(window.GetType().Assembly);
            if (package == null)
            {
                return;
            }

            var packageName = package.name;
            var button = new Button(() => StudioDocumentationRequest.Open(packageName))
            {
                text = "?",
                tooltip = "Open the documentation of this tool."
            };
            button.AddToClassList(ClassName);
            root.Add(button);
        }

        private static bool IsStudioWindow(EditorWindow window)
        {
            return window != null && window.GetType().Assembly.GetName().Name.StartsWith("Studio.", System.StringComparison.Ordinal);
        }
    }
}
