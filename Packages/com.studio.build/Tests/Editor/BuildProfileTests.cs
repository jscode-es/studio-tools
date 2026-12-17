using NUnit.Framework;

namespace Studio.Editor.Modules.BuildManager.Tests
{
    public sealed class BuildProfileTests
    {
        [Test]
        public void MakeUnique_FreeName_IsKept()
        {
            Assert.AreEqual("Android", BuildProfileNames.MakeUnique("Android", new[] { "Windows Dev" }));
        }

        [Test]
        public void MakeUnique_UsedName_GetsTheNextNumber()
        {
            var existing = new[] { "Windows Dev", "windows dev 2" };

            Assert.AreEqual("Windows Dev 3", BuildProfileNames.MakeUnique("Windows Dev", existing));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        public void MakeUnique_EmptyName_FallsBackToDefault(string desired)
        {
            Assert.AreEqual("New profile", BuildProfileNames.MakeUnique(desired, new string[0]));
        }

        [Test]
        public void CloneAs_CopiesEverythingButTheName()
        {
            var original = new StudioBuildProfile("Windows Dev", StudioBuildPlatform.Linux64, true, false);

            var copy = original.CloneAs("Linux Dev");

            Assert.AreEqual("Linux Dev", copy.Name);
            Assert.AreEqual(StudioBuildPlatform.Linux64, copy.Platform);
            Assert.IsTrue(copy.DevelopmentBuild);
            Assert.IsTrue(copy.ScriptDebugging);
            Assert.IsFalse(copy.RunPreflightChecks);
            Assert.AreNotSame(original.Scenes, copy.Scenes);
        }

        [Test]
        public void Constructor_ScriptDebuggingFollowsDevelopmentBuild()
        {
            Assert.IsTrue(new StudioBuildProfile("a", StudioBuildPlatform.WebGL, true, true).ScriptDebugging);
            Assert.IsFalse(new StudioBuildProfile("a", StudioBuildPlatform.WebGL, false, true).ScriptDebugging);
        }

        [Test]
        public void Platforms_FolderOutputsAreIosAndWebGl()
        {
            Assert.IsTrue(StudioBuildPlatforms.OutputIsFolder(StudioBuildPlatform.iOS));
            Assert.IsTrue(StudioBuildPlatforms.OutputIsFolder(StudioBuildPlatform.WebGL));
            Assert.IsFalse(StudioBuildPlatforms.OutputIsFolder(StudioBuildPlatform.Windows64));
        }

        [Test]
        public void Platforms_EveryPlatformHasNamesAndFolders()
        {
            foreach (StudioBuildPlatform platform in System.Enum.GetValues(typeof(StudioBuildPlatform)))
            {
                Assert.IsNotEmpty(StudioBuildPlatforms.DisplayName(platform));
                Assert.IsNotEmpty(StudioBuildPlatforms.FolderName(platform));
                Assert.IsNotNull(StudioBuildPlatforms.OutputExtension(platform, false));
            }
        }

        [Test]
        public void ToBuildTarget_MapsEveryPlatform()
        {
            foreach (StudioBuildPlatform platform in System.Enum.GetValues(typeof(StudioBuildPlatform)))
            {
                Assert.DoesNotThrow(() => StudioBuildPlatforms.ToBuildTarget(platform));
            }
        }
    }
}
