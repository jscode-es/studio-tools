using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor.PackageManager;

namespace Studio.Editor.Core
{
    /// <summary>Finds the Studio packages installed in the open project.</summary>
    public static class DocPackages
    {
        public const string PackagePrefix = "com.studio.";

        /// <summary>Every installed <c>com.studio.*</c> package. The category comes from the first module the package contains.</summary>
        public static IReadOnlyList<DocPackageSource> FromInstalledPackages()
        {
            var categories = CategoriesByPackage();
            var sources = new List<DocPackageSource>();
            foreach (var package in PackageInfo.GetAllRegisteredPackages())
            {
                if (!package.name.StartsWith(PackagePrefix, StringComparison.Ordinal) || string.IsNullOrEmpty(package.resolvedPath))
                {
                    continue;
                }

                categories.TryGetValue(package.name, out var category);
                sources.Add(new DocPackageSource(package.name, package.displayName, package.resolvedPath, category));
            }

            return sources;
        }

        public static DocIndex BuildIndex()
        {
            return DocIndex.Build(FromInstalledPackages(), new DiskDocFileSystem());
        }

        private static Dictionary<string, StudioCategory?> CategoriesByPackage()
        {
            var result = new Dictionary<string, StudioCategory?>(StringComparer.Ordinal);
            foreach (var module in StudioModuleRegistry.Default.Modules)
            {
                var package = PackageInfo.FindForAssembly(module.GetType().Assembly);
                if (package != null && !result.ContainsKey(package.name))
                {
                    result.Add(package.name, module.Category);
                }
            }

            return result;
        }
    }
}
