using System.Collections.Generic;
using NUnit.Framework;

namespace Studio.Editor.Modules.AssetValidator.Tests
{
    public sealed class AssetFixerTests
    {
        private sealed class FakeOperations : IAssetFixOperations
        {
            public readonly List<string> Log = new List<string>();
            public string RenameError = string.Empty;
            public bool ImportSucceeds = true;

            public string Rename(string assetPath, string newName)
            {
                Log.Add("rename " + assetPath + " > " + newName);
                return RenameError;
            }

            public bool SetTextureMaxSize(string assetPath, int size)
            {
                Log.Add("size " + assetPath + " " + size);
                return ImportSucceeds;
            }

            public bool SetTextureCompressed(string assetPath)
            {
                Log.Add("compress " + assetPath);
                return ImportSucceeds;
            }

            public bool SetImportSettings(string assetPath, IReadOnlyList<KeyValuePair<ImportSetting, int>> settings)
            {
                var parts = new List<string>();
                foreach (var setting in settings)
                {
                    parts.Add(setting.Key + "=" + setting.Value);
                }

                Log.Add("import " + assetPath + " " + string.Join(",", parts));
                return ImportSucceeds;
            }
        }

        private static AssetIssue Issue(string path, AssetFix fix)
        {
            return new AssetIssue(path, "rule", IssueSeverity.Warning, "message", fix);
        }

        [Test]
        public void Apply_RunsImportFixesBeforeRenames()
        {
            var operations = new FakeOperations();
            var issues = new[]
            {
                Issue("Assets/a.png", AssetFix.Rename("T_a")),
                Issue("Assets/a.png", AssetFix.TextureMaxSize(2048)),
                Issue("Assets/a.png", AssetFix.TextureCompressed()),
            };

            var result = AssetFixer.Apply(issues, operations);

            CollectionAssert.AreEqual(
                new[] { "size Assets/a.png 2048", "compress Assets/a.png", "rename Assets/a.png > T_a" },
                operations.Log);
            Assert.AreEqual(3, result.Applied);
            Assert.IsEmpty(result.Errors);
        }

        [Test]
        public void Apply_TwoRenameIssuesOfTheSameAsset_RenameOnce()
        {
            var operations = new FakeOperations();
            var issues = new[]
            {
                Issue("Assets/a b.png", AssetFix.Rename("T_a_b")),
                Issue("Assets/a b.png", AssetFix.Rename("T_a_b")),
            };

            var result = AssetFixer.Apply(issues, operations);

            Assert.AreEqual(1, operations.Log.Count);
            Assert.AreEqual(1, result.Applied);
        }

        [Test]
        public void Apply_IssuesWithoutFix_AreIgnored()
        {
            var operations = new FakeOperations();

            var result = AssetFixer.Apply(new[] { Issue("Assets/a.png", null), null }, operations);

            Assert.IsEmpty(operations.Log);
            Assert.AreEqual(0, result.Applied);
        }

        [Test]
        public void Apply_RenameError_IsReported()
        {
            var operations = new FakeOperations { RenameError = "Another asset has that name." };

            var result = AssetFixer.Apply(new[] { Issue("Assets/a.png", AssetFix.Rename("T_a")) }, operations);

            Assert.AreEqual(0, result.Applied);
            Assert.AreEqual(1, result.Errors.Count);
            StringAssert.Contains("Another asset", result.Errors[0]);
        }

        [Test]
        public void Apply_ImportFailure_IsReported()
        {
            var operations = new FakeOperations { ImportSucceeds = false };

            var result = AssetFixer.Apply(new[] { Issue("Assets/a.png", AssetFix.TextureCompressed()) }, operations);

            Assert.AreEqual(0, result.Applied);
            Assert.AreEqual(1, result.Errors.Count);
        }
    }
}
