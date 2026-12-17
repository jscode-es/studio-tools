using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Studio.Runtime.Diagnostics;

namespace Studio.Editor.Modules.DebugConsole.Tests
{
    public sealed class DebugConsoleServiceTests
    {
        private DebugConsoleService _service;

        [SetUp]
        public void SetUp()
        {
            var registry = new CommandRegistry();
            CommandDiscovery.Discover(new[] { typeof(FixtureCommands) }, registry, null);
            _service = new DebugConsoleService(registry, new ConsoleLogBuffer(200), () => 1.5f);
        }

        private List<ConsoleLogEntry> Lines()
        {
            var result = new List<ConsoleLogEntry>();
            _service.Buffer.Query(new ConsoleFilter(), 1000, result);
            return result;
        }

        [Test]
        public void Execute_EchoesTheLineAndPrintsTheResult()
        {
            _service.Execute("echo hello");

            var lines = Lines();
            Assert.AreEqual(2, lines.Count);
            Assert.AreEqual("> echo hello", lines[0].Message);
            Assert.AreEqual("hello", lines[1].Message);
            Assert.AreEqual(ConsoleLogLevel.Log, lines[1].Level);
            Assert.AreEqual(1.5f, lines[1].Time);
        }

        [Test]
        public void Execute_CommandNamesIgnoreCase()
        {
            _service.Execute("ECHO hi");

            Assert.AreEqual("hi", Lines().Last().Message);
        }

        [Test]
        public void Execute_FailedCommand_PrintsAnError()
        {
            _service.Execute("add abc");

            Assert.AreEqual(ConsoleLogLevel.Error, Lines().Last().Level);
        }

        [Test]
        public void Execute_UnknownCommand_SuggestsSimilarOnes()
        {
            _service.Execute("ech");

            var last = Lines().Last();
            Assert.AreEqual(ConsoleLogLevel.Error, last.Level);
            StringAssert.Contains("Did you mean: echo", last.Message);
        }

        [Test]
        public void Execute_UnknownCommandWithoutMatches_PointsToHelp()
        {
            _service.Execute("zzz");

            StringAssert.Contains("help", Lines().Last().Message);
        }

        [Test]
        public void Execute_OpenQuote_PrintsAnError()
        {
            _service.Execute("echo \"oops");

            var last = Lines().Last();
            Assert.AreEqual(ConsoleLogLevel.Error, last.Level);
            StringAssert.Contains("quote", last.Message);
        }

        [Test]
        public void Execute_EmptyQuotedName_PrintsAnError()
        {
            _service.Execute("\"\"");

            Assert.AreEqual(ConsoleLogLevel.Error, Lines().Last().Level);
        }

        [TestCase("")]
        [TestCase("   ")]
        [TestCase(null)]
        public void Execute_BlankLine_DoesNothing(string line)
        {
            _service.Execute(line);

            Assert.AreEqual(0, _service.Buffer.Count);
            Assert.AreEqual(0, _service.History.Count);
        }

        [Test]
        public void Execute_Help_ListsEveryCommand()
        {
            _service.Execute("help");

            var text = Lines().Last().Message;
            StringAssert.Contains("echo", text);
            StringAssert.Contains("add <int a> [int b]", text);
            StringAssert.Contains("Echoes the text.", text);
            StringAssert.Contains("clear", text);
        }

        [Test]
        public void Execute_HelpForACommand_ShowsItsUsage()
        {
            _service.Execute("help add");

            StringAssert.Contains("add <int a> [int b]", Lines().Last().Message);
        }

        [Test]
        public void Execute_HelpForAnUnknownCommand_PrintsAnError()
        {
            _service.Execute("help nothing");

            Assert.AreEqual(ConsoleLogLevel.Error, Lines().Last().Level);
        }

        [Test]
        public void Execute_Clear_EmptiesTheConsole()
        {
            _service.Execute("echo one");
            _service.Execute("clear");

            Assert.AreEqual(0, _service.Buffer.Count);
        }

        [Test]
        public void Execute_RemembersTheLineInTheHistory()
        {
            _service.Execute("echo one");
            _service.Execute("noop");

            Assert.AreEqual("noop", _service.History.Previous());
            Assert.AreEqual("echo one", _service.History.Previous());
        }

        [Test]
        public void Complete_UniqueMatch_FinishesTheName()
        {
            Assert.AreEqual("echo ", _service.Complete("ec"));
            Assert.AreEqual("help ", _service.Complete("h"));
            Assert.AreEqual("clear ", _service.Complete("cl"));
        }

        [Test]
        public void Complete_SeveralMatches_ExtendsToTheSharedPrefixAndListsThem()
        {
            // Two commands that start with "s": scale and scene.
            _service.Registry.TryRegister(
                new CommandInfo("scene", string.Empty, typeof(FixtureCommands).GetMethod(nameof(FixtureCommands.NoOp))),
                out _);

            var completed = _service.Complete("s");

            Assert.AreEqual("sc", completed);
            StringAssert.Contains("scale", Lines().Last().Message);
            StringAssert.Contains("scene", Lines().Last().Message);
        }

        [Test]
        public void Complete_NoMatchOrArgumentsAlreadyTyped_LeavesTheLine()
        {
            Assert.AreEqual("zzz", _service.Complete("zzz"));
            Assert.AreEqual("echo he", _service.Complete("echo he"));
            Assert.AreEqual(string.Empty, _service.Complete(string.Empty));
            Assert.AreEqual(string.Empty, _service.Complete(null));
        }

        [Test]
        public void Constructor_NullArguments_Throw()
        {
            Assert.Throws<System.ArgumentNullException>(() => new DebugConsoleService(null, new ConsoleLogBuffer(100)));
            Assert.Throws<System.ArgumentNullException>(() => new DebugConsoleService(new CommandRegistry(), null));
        }
    }
}
