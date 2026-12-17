using System;
using UnityEditor;

namespace Studio.Editor.Core
{
    /// <summary>
    /// Lets any window open the documentation of a package without referencing the window that shows it.
    /// The documentation window listens to <see cref="Requested"/>.
    /// </summary>
    public static class StudioDocumentationRequest
    {
        public const string MenuPath = StudioMenuPaths.Help + "Documentation";

        private static string s_pending;

        /// <summary>Raised with the name of the package whose documentation was asked for.</summary>
        public static event Action<string> Requested;

        /// <summary>Opens the documentation window on the main page of <paramref name="packageName"/>.</summary>
        public static void Open(string packageName)
        {
            s_pending = packageName;
            EditorApplication.ExecuteMenuItem(MenuPath);
            Requested?.Invoke(packageName);
        }

        /// <summary>The package asked for before the window existed. It is returned once and then forgotten.</summary>
        public static string TakePending()
        {
            var pending = s_pending;
            s_pending = null;
            return pending;
        }
    }
}
