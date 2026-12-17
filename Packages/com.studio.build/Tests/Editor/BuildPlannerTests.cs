using System.Collections.Generic;
using NUnit.Framework;

namespace Studio.Editor.Modules.BuildManager.Tests
{
    public sealed class BuildPlannerTests
    {
        private static BuildPlanInput CreateInput(StudioBuildProfile profile = null)
        {
            return new BuildPlanInput
            {
                Profile = profile ?? new StudioBuildProfile("Windows Release", StudioBuildPlatform.Windows64, false, true),
                Version = "1.2.3",
                BuildNumber = 7,
                ProductName = "My Game",
                ProjectRoot = "C:\\Work\\Game",
                OutputRoot = "Builds",
                BuildSettingsScenes = new List<string> { "Assets/Scenes/Main.unity", "Assets/Scenes/Menu.unity" },
                PathExists = _ => false,
                SceneExists = _ => true,
            };
        }

        [Test]
        public void Create_WindowsProfile_BuildsStandardLayout()
        {
            var result = BuildPlanner.Create(CreateInput());

            Assert.IsNotNull(result.Plan);
            Assert.AreEqual("C:/Work/Game/Builds/Windows/1.2.3-b7", result.Plan.OutputDirectory);
            Assert.AreEqual("C:/Work/Game/Builds/Windows/1.2.3-b7/My_Game.exe", result.Plan.LocationPath);
            Assert.AreEqual("1.2.3", result.Plan.Version);
            Assert.AreEqual(7, result.Plan.BuildNumber);
            CollectionAssert.AreEqual(new[] { "Assets/Scenes/Main.unity", "Assets/Scenes/Menu.unity" }, result.Plan.Scenes);
        }

        [Test]
        public void Create_NormalizesShortVersion()
        {
            var input = CreateInput();
            input.Version = "0.1";

            Assert.AreEqual("0.1.0", BuildPlanner.Create(input).Plan.Version);
        }

        [Test]
        public void Create_InvalidVersion_Fails()
        {
            var input = CreateInput();
            input.Version = "alpha";

            var result = BuildPlanner.Create(input);

            Assert.IsNull(result.Plan);
            Assert.AreEqual(1, result.Errors.Count);
        }

        [Test]
        public void Create_BuildNumberBelowOne_Fails()
        {
            var input = CreateInput();
            input.BuildNumber = 0;

            Assert.IsNull(BuildPlanner.Create(input).Plan);
        }

        [Test]
        public void Create_ExistingFolder_PicksNextFreeSuffix()
        {
            var input = CreateInput();
            var taken = new HashSet<string>
            {
                "C:/Work/Game/Builds/Windows/1.2.3-b7",
                "C:/Work/Game/Builds/Windows/1.2.3-b7-2",
            };
            input.PathExists = taken.Contains;

            var plan = BuildPlanner.Create(input).Plan;

            Assert.AreEqual("C:/Work/Game/Builds/Windows/1.2.3-b7-3", plan.OutputDirectory);
        }

        [Test]
        public void Create_NeverReturnsAnExistingFolder()
        {
            var input = CreateInput();
            input.PathExists = _ => true;

            var result = BuildPlanner.Create(input);

            Assert.IsNull(result.Plan);
            Assert.AreEqual(1, result.Errors.Count);
        }

        [TestCase(StudioBuildPlatform.MacOS, "macOS", "My_Game.app")]
        [TestCase(StudioBuildPlatform.Linux64, "Linux", "My_Game.x86_64")]
        [TestCase(StudioBuildPlatform.Android, "Android", "My_Game.apk")]
        public void Create_UsesPlatformFolderAndExtension(StudioBuildPlatform platform, string folder, string file)
        {
            var input = CreateInput(new StudioBuildProfile("P", platform, false, false));

            var plan = BuildPlanner.Create(input).Plan;

            Assert.AreEqual($"C:/Work/Game/Builds/{folder}/1.2.3-b7/{file}", plan.LocationPath);
        }

        [Test]
        public void Create_AndroidAppBundle_UsesAab()
        {
            var input = CreateInput(new StudioBuildProfile("P", StudioBuildPlatform.Android, false, false));
            input.AndroidAppBundle = true;

            Assert.IsTrue(BuildPlanner.Create(input).Plan.LocationPath.EndsWith("My_Game.aab"));
        }

        [TestCase(StudioBuildPlatform.WebGL, "WebGL")]
        [TestCase(StudioBuildPlatform.iOS, "iOS")]
        public void Create_FolderPlatforms_BuildIntoTheFolder(StudioBuildPlatform platform, string folder)
        {
            var input = CreateInput(new StudioBuildProfile("P", platform, false, false));

            var plan = BuildPlanner.Create(input).Plan;

            Assert.AreEqual($"C:/Work/Game/Builds/{folder}/1.2.3-b7", plan.LocationPath);
            Assert.AreEqual(plan.OutputDirectory, plan.LocationPath);
        }

        [Test]
        public void Create_NoScenes_Fails()
        {
            var input = CreateInput();
            input.BuildSettingsScenes = new List<string>();

            var result = BuildPlanner.Create(input);

            Assert.IsNull(result.Plan);
            StringAssert.Contains("scenes", result.Errors[0]);
        }

        [Test]
        public void Create_ProfileScenes_AreCheckedAndDeduplicated()
        {
            var profile = new StudioBuildProfile("P", StudioBuildPlatform.Windows64, false, false);
            SetScenes(profile, false, "Assets/A.unity", "Assets/A.unity", "Assets/B.unity");
            var input = CreateInput(profile);

            var plan = BuildPlanner.Create(input).Plan;

            CollectionAssert.AreEqual(new[] { "Assets/A.unity", "Assets/B.unity" }, plan.Scenes);
        }

        [Test]
        public void Create_ProfileSceneThatDoesNotExist_Fails()
        {
            var profile = new StudioBuildProfile("P", StudioBuildPlatform.Windows64, false, false);
            SetScenes(profile, false, "Assets/Missing.unity");
            var input = CreateInput(profile);
            input.SceneExists = _ => false;

            var result = BuildPlanner.Create(input);

            Assert.IsNull(result.Plan);
            StringAssert.Contains("does not exist", result.Errors[0]);
        }

        [Test]
        public void Create_ProfileSceneThatIsNotAScene_Fails()
        {
            var profile = new StudioBuildProfile("P", StudioBuildPlatform.Windows64, false, false);
            SetScenes(profile, false, "Assets/Readme.txt");

            Assert.IsNull(BuildPlanner.Create(CreateInput(profile)).Plan);
        }

        [TestCase("")]
        [TestCase("   ")]
        [TestCase("/Builds")]
        [TestCase("C:/Builds")]
        [TestCase("..")]
        [TestCase("Builds/../Other")]
        public void Create_InvalidOutputRoot_Fails(string outputRoot)
        {
            var input = CreateInput();
            input.OutputRoot = outputRoot;

            Assert.IsNull(BuildPlanner.Create(input).Plan);
        }

        [Test]
        public void Create_NestedOutputRoot_IsAccepted()
        {
            var input = CreateInput();
            input.OutputRoot = "Artifacts\\Builds\\";

            Assert.AreEqual("C:/Work/Game/Artifacts/Builds/Windows/1.2.3-b7", BuildPlanner.Create(input).Plan.OutputDirectory);
        }

        [Test]
        public void ParseDefines_SplitsAndDeduplicates()
        {
            var errors = new List<string>();

            var defines = BuildPlanner.ParseDefines("STUDIO_DEMO; CHEATS,STUDIO_DEMO  QA", errors);

            CollectionAssert.AreEqual(new[] { "STUDIO_DEMO", "CHEATS", "QA" }, defines);
            Assert.AreEqual(0, errors.Count);
        }

        [Test]
        public void ParseDefines_ReportsInvalidNames()
        {
            var errors = new List<string>();

            var defines = BuildPlanner.ParseDefines("GOOD;1BAD;with-dash", errors);

            CollectionAssert.AreEqual(new[] { "GOOD" }, defines);
            Assert.AreEqual(2, errors.Count);
        }

        [Test]
        public void Create_InvalidDefine_Fails()
        {
            var profile = new StudioBuildProfile("P", StudioBuildPlatform.Windows64, false, false);
            SetDefines(profile, "NOT-OK");

            Assert.IsNull(BuildPlanner.Create(CreateInput(profile)).Plan);
        }

        [Test]
        public void Create_ScriptDebuggingNeedsDevelopmentBuild()
        {
            var release = new StudioBuildProfile("R", StudioBuildPlatform.Windows64, false, false);
            SetField(release, "_scriptDebugging", true);
            var development = new StudioBuildProfile("D", StudioBuildPlatform.Windows64, true, false);

            Assert.IsFalse(BuildPlanner.Create(CreateInput(release)).Plan.ScriptDebugging);
            Assert.IsTrue(BuildPlanner.Create(CreateInput(development)).Plan.ScriptDebugging);
        }

        [TestCase("My Game", "My_Game")]
        [TestCase("  Café: Nights!  ", "Caf_Nights")]
        [TestCase("a/b\\c", "a_b_c")]
        [TestCase("", "Game")]
        [TestCase(null, "Game")]
        [TestCase("***", "Game")]
        [TestCase("Keep-This_Name1", "Keep-This_Name1")]
        public void SanitizeFileName_KeepsSafeCharacters(string input, string expected)
        {
            Assert.AreEqual(expected, BuildPlanner.SanitizeFileName(input));
        }

        private static void SetScenes(StudioBuildProfile profile, bool useBuildSettings, params string[] scenes)
        {
            SetField(profile, "_useBuildSettingsScenes", useBuildSettings);
            SetField(profile, "_scenes", new List<string>(scenes));
        }

        private static void SetDefines(StudioBuildProfile profile, string defines)
        {
            SetField(profile, "_scriptingDefines", defines);
        }

        private static void SetField(StudioBuildProfile profile, string name, object value)
        {
            typeof(StudioBuildProfile)
                .GetField(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .SetValue(profile, value);
        }
    }
}
