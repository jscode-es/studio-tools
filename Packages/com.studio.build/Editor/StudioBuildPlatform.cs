using System;
using UnityEditor;

namespace Studio.Editor.Modules.BuildManager
{
    /// <summary>Platforms a build profile can target. Kept as Studio's own enum so profiles stay stable across Unity versions.</summary>
    public enum StudioBuildPlatform
    {
        Windows64,
        MacOS,
        Linux64,
        Android,
        iOS,
        WebGL
    }

    /// <summary>Names and file conventions of each <see cref="StudioBuildPlatform"/>.</summary>
    public static class StudioBuildPlatforms
    {
        public static string DisplayName(StudioBuildPlatform platform)
        {
            switch (platform)
            {
                case StudioBuildPlatform.Windows64: return "Windows (64-bit)";
                case StudioBuildPlatform.MacOS: return "macOS";
                case StudioBuildPlatform.Linux64: return "Linux (64-bit)";
                case StudioBuildPlatform.Android: return "Android";
                case StudioBuildPlatform.iOS: return "iOS";
                case StudioBuildPlatform.WebGL: return "WebGL";
                default: return platform.ToString();
            }
        }

        /// <summary>Folder name under the output root, for example <c>Builds/Windows/0.1.0-b3</c>.</summary>
        public static string FolderName(StudioBuildPlatform platform)
        {
            switch (platform)
            {
                case StudioBuildPlatform.Windows64: return "Windows";
                case StudioBuildPlatform.MacOS: return "macOS";
                case StudioBuildPlatform.Linux64: return "Linux";
                case StudioBuildPlatform.Android: return "Android";
                case StudioBuildPlatform.iOS: return "iOS";
                case StudioBuildPlatform.WebGL: return "WebGL";
                default: return platform.ToString();
            }
        }

        /// <summary>True when Unity writes a folder (Xcode project, WebGL site) instead of a single file or bundle.</summary>
        public static bool OutputIsFolder(StudioBuildPlatform platform)
        {
            return platform == StudioBuildPlatform.iOS || platform == StudioBuildPlatform.WebGL;
        }

        /// <summary>Extension of the build output, including the dot. Empty for folder outputs.</summary>
        public static string OutputExtension(StudioBuildPlatform platform, bool androidAppBundle)
        {
            switch (platform)
            {
                case StudioBuildPlatform.Windows64: return ".exe";
                case StudioBuildPlatform.MacOS: return ".app";
                case StudioBuildPlatform.Linux64: return ".x86_64";
                case StudioBuildPlatform.Android: return androidAppBundle ? ".aab" : ".apk";
                default: return string.Empty;
            }
        }

        /// <summary>The Unity build target that builds this platform.</summary>
        public static BuildTarget ToBuildTarget(StudioBuildPlatform platform)
        {
            switch (platform)
            {
                case StudioBuildPlatform.Windows64: return BuildTarget.StandaloneWindows64;
                case StudioBuildPlatform.MacOS: return BuildTarget.StandaloneOSX;
                case StudioBuildPlatform.Linux64: return BuildTarget.StandaloneLinux64;
                case StudioBuildPlatform.Android: return BuildTarget.Android;
                case StudioBuildPlatform.iOS: return BuildTarget.iOS;
                case StudioBuildPlatform.WebGL: return BuildTarget.WebGL;
                default: throw new ArgumentOutOfRangeException(nameof(platform), platform, "Unsupported platform.");
            }
        }
    }
}
