namespace Studio.Editor.Core
{
    /// <summary>One installable Studio module published in the catalog.</summary>
    public sealed class StudioCatalogEntry
    {
        public StudioCatalogEntry(
            string packageName,
            string displayName,
            string description,
            StudioCategory category,
            StudioVersion version,
            string path,
            StudioVersion? minCoreVersion)
        {
            PackageName = packageName;
            DisplayName = displayName;
            Description = description;
            Category = category;
            Version = version;
            Path = path;
            MinCoreVersion = minCoreVersion;
        }

        /// <summary>UPM package name, for example <c>com.studio.assets</c>.</summary>
        public string PackageName { get; }

        public string DisplayName { get; }

        public string Description { get; }

        public StudioCategory Category { get; }

        /// <summary>Latest published version.</summary>
        public StudioVersion Version { get; }

        /// <summary>Folder of the package inside the repository, without leading slash.</summary>
        public string Path { get; }

        /// <summary>Oldest Studio core version the module works with, when it has a requirement.</summary>
        public StudioVersion? MinCoreVersion { get; }
    }
}
