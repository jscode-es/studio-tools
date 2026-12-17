using System.Collections.Generic;

namespace Studio.Editor.Core
{
    /// <summary>A package whose documentation should be listed. Built from the installed packages or by a test.</summary>
    public sealed class DocPackageSource
    {
        public DocPackageSource(string name, string displayName, string rootPath, StudioCategory? category)
        {
            Name = name;
            DisplayName = displayName;
            RootPath = rootPath;
            Category = category;
        }

        public string Name { get; }

        public string DisplayName { get; }

        public string RootPath { get; }

        /// <summary>Category of the package's tools, or null when it has no module.</summary>
        public StudioCategory? Category { get; }
    }

    /// <summary>One Markdown page of a package.</summary>
    public sealed class DocPage
    {
        public DocPage(string id, DocPackage package, string title, string filePath, bool isMain, string searchText)
        {
            Id = id;
            Package = package;
            Title = title;
            FilePath = filePath;
            IsMain = isMain;
            SearchText = searchText;
        }

        /// <summary>Stable id: the package name, a slash and the file name.</summary>
        public string Id { get; }

        public DocPackage Package { get; }

        public string Title { get; }

        public string FilePath { get; }

        /// <summary>True for the first page of a package, its README.</summary>
        public bool IsMain { get; }

        /// <summary>Lower-case text used by the search: the title, the package and the whole body.</summary>
        public string SearchText { get; }
    }

    /// <summary>A package and its pages.</summary>
    public sealed class DocPackage
    {
        private readonly List<DocPage> _pages = new List<DocPage>();
        private readonly List<DocScreenshotEntry> _screenshots = new List<DocScreenshotEntry>();

        public DocPackage(DocPackageSource source, string label)
        {
            Source = source;
            Label = label;
        }

        public DocPackageSource Source { get; }

        public string Name => Source.Name;

        /// <summary>Short name shown in the list, without the "Studio" prefix.</summary>
        public string Label { get; }

        public StudioCategory? Category => Source.Category;

        public IReadOnlyList<DocPage> Pages => _pages;

        /// <summary>The first page, or null when the package has no documentation at all.</summary>
        public DocPage MainPage => _pages.Count > 0 ? _pages[0] : null;

        /// <summary>Screenshots the package declares in <c>Documentation~/screenshots.json</c>.</summary>
        public IReadOnlyList<DocScreenshotEntry> Screenshots => _screenshots;

        internal void AddPage(DocPage page) => _pages.Add(page);

        internal void AddScreenshots(IEnumerable<DocScreenshotEntry> entries) => _screenshots.AddRange(entries);
    }
}
