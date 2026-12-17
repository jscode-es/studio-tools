using System.Collections.Generic;
using UnityEditor.Build.Reporting;

namespace Studio.Editor.Modules.BuildManager
{
    /// <summary>
    /// Reads the sizes out of the <see cref="BuildReport"/> that Unity returns after a player build. Only the packed assets
    /// and the output files are used; both are part of the public build report API.
    /// </summary>
    internal static class BuildSizeCollector
    {
        internal static BuildSizeReport Collect(BuildReport report)
        {
            var assets = new List<BuildSizeAsset>();
            var packedAssets = report.packedAssets;
            if (packedAssets != null)
            {
                foreach (var packed in packedAssets)
                {
                    var contents = packed.contents;
                    if (contents == null)
                    {
                        continue;
                    }

                    foreach (var info in contents)
                    {
                        assets.Add(new BuildSizeAsset
                        {
                            path = info.sourceAssetPath,
                            type = info.type == null ? string.Empty : info.type.ToString(),
                            bytes = (long)info.packedSize,
                        });
                    }
                }
            }

            var outputPath = (report.summary.outputPath ?? string.Empty).Replace('\\', '/');
            var files = new List<BuildSizeFile>();
            foreach (var file in report.GetFiles())
            {
                files.Add(new BuildSizeFile
                {
                    path = RelativeTo(outputPath, file.path),
                    role = file.role,
                    bytes = (long)file.size,
                });
            }

            return BuildSizeAnalyzer.Create(assets, files, (long)report.summary.totalSize);
        }

        internal static string RelativeTo(string root, string path)
        {
            var normalized = (path ?? string.Empty).Replace('\\', '/');
            if (string.IsNullOrEmpty(root))
            {
                return normalized;
            }

            var folder = root;
            var dot = folder.LastIndexOf('.');
            var slash = folder.LastIndexOf('/');
            if (dot > slash)
            {
                folder = slash >= 0 ? folder.Substring(0, slash) : string.Empty;
            }

            if (folder.Length > 0 && normalized.StartsWith(folder + "/", System.StringComparison.Ordinal))
            {
                return normalized.Substring(folder.Length + 1);
            }

            return normalized;
        }
    }
}
