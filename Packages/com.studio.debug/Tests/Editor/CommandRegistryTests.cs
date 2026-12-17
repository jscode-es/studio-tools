using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Studio.Runtime.Diagnostics;

namespace Studio.Editor.Modules.DebugConsole.Tests
{
    public sealed class CommandRegistryTests
    {
        private static CommandRegistry DiscoverFixtures(List<string> problems = null)
        {
            var registry = new CommandRegistry();
            CommandDiscovery.Discover(new[] { typeof(FixtureCommands) }, registry, problems == null ? (Action<string>)null : problems.Add);
            return registry;
        }

        [Test]
        public void Discover_RegistersValidCommands()
        {
            var problems = new List<string>();

            var registry = DiscoverFixtures(problems);

            Assert.AreEqual(0, problems.Count, string.Join("\n", problems));
            CollectionAssert.AreEquivalent(
                new[] { "add", "DefaultNamed", "echo", "fail", "level", "noop", "scale" },
                registry.GetAll().Select(command => command.Name));
        }

        [Test]
        public void Discover_KeepsDescriptionAndSource()
        {
            var echo = DiscoverFixtures().Find("echo");

            Assert.AreEqual("Echoes the text.", echo.Description);
            StringAssert.Contains("FixtureCommands", echo.Source);
        }

        [Test]
        public void Discover_RejectsInvalidCommandsAndSaysWhy()
        {
            var problems = new List<string>();
            var registry = new CommandRegistry();

            CommandDiscovery.Discover(new[] { typeof(BadFixtureCommands) }, registry, problems.Add);

            Assert.AreEqual(0, registry.Count);
            Assert.AreEqual(3, problems.Count);
        }

        [Test]
        public void Discover_DuplicateNamesIgnoreCase_KeepsOneAndReports()
        {
            var problems = new List<string>();
            var registry = new CommandRegistry();

            CommandDiscovery.Discover(new[] { typeof(DuplicateFixtureA), typeof(DuplicateFixtureB) }, registry, problems.Add);

            Assert.AreEqual(1, registry.Count);
            Assert.AreEqual(1, problems.Count);
            StringAssert.Contains("repeats", problems[0]);
        }

        [Test]
        public void Discover_InstanceMethod_IsReported()
        {
            var problems = new List<string>();
            var registry = new CommandRegistry();

            CommandDiscovery.Discover(new[] { typeof(InstanceFixture) }, registry, problems.Add);

            Assert.AreEqual(0, registry.Count);
            Assert.AreEqual(1, problems.Count);
            StringAssert.Contains("static", problems[0]);
        }

        [Test]
        public void Discover_NullReporter_DoesNotThrow()
        {
            Assert.DoesNotThrow(() => CommandDiscovery.Discover(
                new[] { typeof(BadFixtureCommands), typeof(InstanceFixture) }, new CommandRegistry(), null));
        }

        [Test]
        public void Find_IgnoresCase()
        {
            Assert.IsNotNull(DiscoverFixtures().Find("ECHO"));
            Assert.IsNull(DiscoverFixtures().Find("missing"));
            Assert.IsNull(DiscoverFixtures().Find(null));
        }

        [Test]
        public void Suggest_ReturnsSortedMatches()
        {
            var registry = DiscoverFixtures();

            CollectionAssert.AreEqual(new[] { "fail" }, registry.Suggest("fa"));
            CollectionAssert.AreEqual(new[] { "DefaultNamed" }, registry.Suggest("def"));
            Assert.AreEqual(registry.Count, registry.Suggest(string.Empty).Count);
            Assert.AreEqual(0, registry.Suggest("zzz").Count);
        }

        [TestCase("noop", true)]
        [TestCase("a.b-c_1", true)]
        [TestCase("", false)]
        [TestCase(null, false)]
        [TestCase("two words", false)]
        [TestCase("quote\"", false)]
        public void IsValidName_AcceptsSimpleNames(string name, bool expected)
        {
            Assert.AreEqual(expected, CommandRegistry.IsValidName(name));
        }

        [Test]
        public void CommonPrefix_FindsTheSharedStart()
        {
            Assert.AreEqual("sc", CommandRegistry.CommonPrefix(new[] { "scale", "scene" }));
            Assert.AreEqual("scale", CommandRegistry.CommonPrefix(new[] { "scale" }));
            Assert.AreEqual(string.Empty, CommandRegistry.CommonPrefix(new[] { "a", "b" }));
            Assert.AreEqual(string.Empty, CommandRegistry.CommonPrefix(new string[0]));
            Assert.AreEqual(string.Empty, CommandRegistry.CommonPrefix(null));
        }

        [Test]
        public void Usage_ShowsRequiredAndOptionalParameters()
        {
            var registry = DiscoverFixtures();

            Assert.AreEqual("add <int a> [int b]", registry.Find("add").Usage);
            Assert.AreEqual("level [Easy|Normal|Hard difficulty]", registry.Find("level").Usage);
            Assert.AreEqual("noop", registry.Find("noop").Usage);
        }

        [Test]
        public void IsSkipped_FiltersSystemAndTestAssemblies()
        {
            Assert.IsTrue(CommandDiscovery.IsSkipped("UnityEngine.CoreModule"));
            Assert.IsTrue(CommandDiscovery.IsSkipped("System.Core"));
            Assert.IsTrue(CommandDiscovery.IsSkipped("MyGame.Tests"));
            Assert.IsFalse(CommandDiscovery.IsSkipped("Assembly-CSharp"));
            Assert.IsFalse(CommandDiscovery.IsSkipped("Studio.Runtime.Diagnostics"));
        }
    }
}
