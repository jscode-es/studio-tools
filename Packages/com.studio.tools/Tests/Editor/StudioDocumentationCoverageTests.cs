using System.IO;
using System.Linq;
using NUnit.Framework;
using Studio.Editor.Core;

namespace Studio.Editor.Tests
{
    /// <summary>Every installed Studio package must be documented. A new module without a README fails here.</summary>
    public sealed class StudioDocumentationCoverageTests
    {
        [Test]
        public void EveryInstalledStudioPackage_HasAReadme()
        {
            var index = DocPackages.BuildIndex();

            var undocumented = index.Packages
                .Where(package => package.MainPage == null || !package.MainPage.IsMain)
                .Select(package => package.Name)
                .ToArray();

            Assert.IsEmpty(undocumented, "These packages have no README.md: " + string.Join(", ", undocumented));
        }

        [Test]
        public void EveryDeclaredScreenshot_AppearsInAPageOfItsPackage()
        {
            var index = DocPackages.BuildIndex();
            var problems = new System.Collections.Generic.List<string>();

            foreach (var package in index.Packages)
            {
                var text = string.Join("\n", package.Pages.Select(page => File.ReadAllText(page.FilePath)));
                foreach (var shot in package.Screenshots)
                {
                    if (!text.Contains(shot.image))
                    {
                        problems.Add($"{package.Name}: '{shot.image}' is declared in screenshots.json but no page shows it");
                    }
                }
            }

            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        [Test]
        public void EveryScreenshotThePagesShow_IsDeclared()
        {
            var index = DocPackages.BuildIndex();
            var problems = new System.Collections.Generic.List<string>();

            foreach (var package in index.Packages)
            {
                var declared = package.Screenshots.Select(shot => shot.image).ToArray();
                foreach (var page in package.Pages)
                {
                    foreach (var block in MarkdownParser.Parse(File.ReadAllText(page.FilePath)))
                    {
                        var isLocalScreenshot = block.Kind == MarkdownBlockKind.Image
                            && block.Path.StartsWith(DocIndex.DocumentationFolder + "/images/", System.StringComparison.Ordinal);
                        if (isLocalScreenshot && !declared.Contains(block.Path))
                        {
                            problems.Add($"{package.Name}: '{block.Path}' is shown but not declared in screenshots.json, so Capture would skip it");
                        }
                    }
                }
            }

            Assert.IsEmpty(problems, string.Join("\n", problems));
        }
    }
}
