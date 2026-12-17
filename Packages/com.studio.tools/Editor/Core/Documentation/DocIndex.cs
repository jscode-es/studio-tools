using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Studio.Editor.Core
{
    /// <summary>
    /// The documentation of the installed Studio packages. A package's first page is its
    /// <c>README.md</c>; every other Markdown file in its <c>Documentation~</c> folder is a further page.
    /// </summary>
    public sealed class DocIndex
    {
        public const string DocumentationFolder = "Documentation~";
        public const string MainPageFileName = "README.md";
        public const string ChangelogFileName = "CHANGELOG.md";

        private readonly List<DocPackage> _packages = new List<DocPackage>();
        private readonly List<DocPage> _pages = new List<DocPage>();

        private DocIndex()
        {
        }

        /// <summary>Packages in menu order of their category (packages without one last), then by name.</summary>
        public IReadOnlyList<DocPackage> Packages => _packages;

        public IReadOnlyList<DocPage> Pages => _pages;

        public static DocIndex Build(IEnumerable<DocPackageSource> sources, IDocFileSystem files)
        {
            var index = new DocIndex();
            foreach (var source in sources)
            {
                index._packages.Add(ReadPackage(source, files));
            }

            index._packages.Sort(ComparePackages);
            foreach (var package in index._packages)
            {
                index._pages.AddRange(package.Pages);
            }

            return index;
        }

        public DocPackage FindPackage(string name)
        {
            return _packages.FirstOrDefault(package => string.Equals(package.Name, name, StringComparison.Ordinal));
        }

        public DocPage FindPage(string id)
        {
            return _pages.FirstOrDefault(page => string.Equals(page.Id, id, StringComparison.Ordinal));
        }

        /// <summary>The page a relative link points to, looked up from the page that holds the link. Null when it points elsewhere.</summary>
        public DocPage Resolve(DocPage from, string relativePath)
        {
            if (from == null || string.IsNullOrWhiteSpace(relativePath))
            {
                return null;
            }

            var target = relativePath.Trim();
            var hash = target.IndexOf('#');
            if (hash >= 0)
            {
                target = target.Substring(0, hash);
            }

            if (target.Length == 0 || target.Contains("://"))
            {
                return null;
            }

            string full;
            try
            {
                full = Normalize(Path.Combine(Path.GetDirectoryName(from.FilePath) ?? string.Empty, target));
            }
            catch (ArgumentException)
            {
                return null;
            }

            return _pages.FirstOrDefault(page => string.Equals(Normalize(page.FilePath), full, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Pages that contain every word of <paramref name="query"/>. Pages whose title has all the words come first.
        /// An empty query returns no pages.
        /// </summary>
        public IReadOnlyList<DocPage> Search(string query)
        {
            var words = (query ?? string.Empty)
                .ToLowerInvariant()
                .Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 0)
            {
                return new DocPage[0];
            }

            return _pages
                .Where(page => words.All(word => page.SearchText.Contains(word)))
                .OrderBy(page => words.All(word => page.Title.ToLowerInvariant().Contains(word) || page.Package.Label.ToLowerInvariant().Contains(word)) ? 0 : 1)
                .ToList();
        }

        public static string LabelFor(DocPackageSource source)
        {
            if (string.Equals(source.Name, StudioPaths.PackageName, StringComparison.Ordinal))
            {
                return "Studio core";
            }

            var name = string.IsNullOrWhiteSpace(source.DisplayName) ? source.Name : source.DisplayName.Trim();
            const string prefix = "Studio ";
            return name.StartsWith(prefix, StringComparison.Ordinal) && name.Length > prefix.Length
                ? name.Substring(prefix.Length)
                : name;
        }

        private static DocPackage ReadPackage(DocPackageSource source, IDocFileSystem files)
        {
            var package = new DocPackage(source, LabelFor(source));
            var readme = Path.Combine(source.RootPath, MainPageFileName);
            if (files.FileExists(readme))
            {
                package.AddPage(ReadPage(package, readme, true, files));
            }

            var folder = Path.Combine(source.RootPath, DocumentationFolder);
            foreach (var path in files.ListFiles(folder, "*.md"))
            {
                package.AddPage(ReadPage(package, path, package.Pages.Count == 0, files));
            }

            var changelog = Path.Combine(source.RootPath, ChangelogFileName);
            if (files.FileExists(changelog))
            {
                package.AddPage(ReadPage(package, changelog, package.Pages.Count == 0, files));
            }

            var shots = Path.Combine(folder, DocScreenshots.FileName);
            if (files.FileExists(shots))
            {
                package.AddScreenshots(DocScreenshots.Parse(files.ReadAllText(shots)));
            }

            return package;
        }

        private static DocPage ReadPage(DocPackage package, string path, bool isMain, IDocFileSystem files)
        {
            var text = files.ReadAllText(path);
            var blocks = MarkdownParser.Parse(text);
            var heading = MarkdownParser.FirstHeading(blocks);
            var title = heading != null
                ? MarkdownInline.ToPlainText(heading)
                : Path.GetFileNameWithoutExtension(path);
            var searchText = (title + "\n" + package.Label + "\n" + text).ToLowerInvariant();
            return new DocPage(package.Name + "/" + Path.GetFileName(path), package, title, path, isMain, searchText);
        }

        private static int ComparePackages(DocPackage a, DocPackage b)
        {
            var byCategory = CategoryRank(a.Category).CompareTo(CategoryRank(b.Category));
            return byCategory != 0
                ? byCategory
                : string.Compare(a.Label, b.Label, StringComparison.OrdinalIgnoreCase);
        }

        private static int CategoryRank(StudioCategory? category)
        {
            if (!category.HasValue)
            {
                return int.MaxValue;
            }

            var all = StudioCategories.All;
            for (var i = 0; i < all.Count; i++)
            {
                if (all[i].Category == category.Value)
                {
                    return i;
                }
            }

            return int.MaxValue - 1;
        }

        private static string Normalize(string path)
        {
            return Path.GetFullPath(path).Replace('\\', '/');
        }
    }
}
