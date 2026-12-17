using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Studio.Editor.Modules.ProjectExplorer
{
    /// <summary>What the Project Explorer ignores and what it counts as used. Stored in <c>ProjectSettings/StudioProjectExplorer.asset</c>.</summary>
    [FilePath("ProjectSettings/StudioProjectExplorer.asset", FilePathAttribute.Location.ProjectFolder)]
    public sealed class ProjectExplorerSettings : ScriptableSingleton<ProjectExplorerSettings>
    {
        [Tooltip("File extensions that are never reported as unused or duplicated, such as .cs.")]
        [SerializeField]
        private List<string> _ignoredExtensions = new List<string>(ExplorerFilters.DefaultExtensions);

        [Tooltip("Folder names that are never searched, at any depth. Editor, Plugins and Settings are assets that Unity loads without a reference.")]
        [SerializeField]
        private List<string> _ignoredFolders = new List<string>(ExplorerFilters.DefaultFolders);

        [Tooltip("Assets or folders that are always in use, for example the folder that Addressables loads from. Resources and StreamingAssets are always included.")]
        [SerializeField]
        private List<string> _extraRoots = new List<string>();

        [Tooltip("Treat every scene in the project as used, not only the ones enabled in Build Settings. Safer while scenes are work in progress.")]
        [SerializeField]
        private bool _everySceneIsUsed = true;

        [Tooltip("Files smaller than this many kilobytes are not compared when looking for duplicates.")]
        [SerializeField]
        private int _minimumDuplicateKilobytes = 1;

        public IReadOnlyList<string> IgnoredExtensions => _ignoredExtensions;

        public IReadOnlyList<string> IgnoredFolders => _ignoredFolders;

        public IReadOnlyList<string> ExtraRoots => _extraRoots;

        public bool EverySceneIsUsed => _everySceneIsUsed;

        public long MinimumDuplicateBytes => System.Math.Max(0, _minimumDuplicateKilobytes) * 1024L;

        public ExplorerFilters CreateFilters() => new ExplorerFilters(_ignoredExtensions, _ignoredFolders, _extraRoots);

        public void SaveSettings() => Save(true);
    }
}
