using UnityEditor.PackageManager;

namespace Studio.Editor.Core
{
    /// <summary>Read-only information about the installed Studio package.</summary>
    public static class StudioPackage
    {
        public const string UnknownVersion = "unknown";

        public static string Version
        {
            get
            {
                var info = PackageInfo.FindForAssetPath(StudioPaths.PackageRoot);
                return info != null ? info.version : UnknownVersion;
            }
        }
    }
}
