using System;
using System.Collections.Generic;
using NUnit.Framework;
using Studio.Editor.Core;

namespace Studio.Editor.Tests
{
    public sealed class StudioJsonTests
    {
        [Test]
        public void Write_HandlesTheBasicValues()
        {
            Assert.AreEqual("null", StudioJson.Write(null));
            Assert.AreEqual("true", StudioJson.Write(true));
            Assert.AreEqual("42", StudioJson.Write(42));
            Assert.AreEqual("\"hi\"", StudioJson.Write("hi"));
            Assert.AreEqual("\"Warnings\"", StudioJson.Write(StudioHealthStatus.Warnings));
        }

        [Test]
        public void Write_UsesTheInvariantCultureForNumbers()
        {
            var previous = System.Threading.Thread.CurrentThread.CurrentCulture;
            try
            {
                System.Threading.Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("es-ES");
                Assert.AreEqual("1.5", StudioJson.Write(1.5));
                Assert.AreEqual("0.25", StudioJson.Write(0.25f));
            }
            finally
            {
                System.Threading.Thread.CurrentThread.CurrentCulture = previous;
            }
        }

        [Test]
        public void Write_NotANumberBecomesNull()
        {
            Assert.AreEqual("null", StudioJson.Write(double.NaN));
            Assert.AreEqual("null", StudioJson.Write(float.PositiveInfinity));
        }

        [Test]
        public void Write_EscapesQuotesBackslashesAndControlCharacters()
        {
            Assert.AreEqual("\"a\\\"b\\\\c\\nd\\te\\u0001\"", StudioJson.Write("a\"b\\c\nd\te\u0001"));
        }

        [Test]
        public void Write_RecordKeepsTheOrderOfTheKeys()
        {
            var record = new StudioRecord().Add("b", 1).Add("a", 2);

            Assert.AreEqual("{\"b\":1,\"a\":2}", StudioJson.Write(record));
        }

        [Test]
        public void Write_ListsAndNestedValues()
        {
            var data = new StudioRecord().Add("items", new List<object> { 1, "two", new StudioRecord().Add("k", false) });

            Assert.AreEqual("{\"items\":[1,\"two\",{\"k\":false}]}", StudioJson.Write(data));
        }

        [Test]
        public void Write_EmptyContainers()
        {
            Assert.AreEqual("{}", StudioJson.Write(new StudioRecord()));
            Assert.AreEqual("[]", StudioJson.Write(new List<object>()));
        }
    }

    public sealed class StudioCommandArgsTests
    {
        private static Dictionary<string, string> Parse(string line)
        {
            Assert.IsTrue(StudioCommandArgs.TryParse(line, out var values, out var error), error);
            return values;
        }

        [Test]
        public void EmptyLine_HasNoArguments()
        {
            Assert.AreEqual(0, Parse(string.Empty).Count);
            Assert.AreEqual(0, Parse("   ").Count);
            Assert.AreEqual(0, Parse(null).Count);
        }

        [Test]
        public void NameValuePairs_AreRead()
        {
            var values = Parse("check=studio.scenes limit=5");

            Assert.AreEqual("studio.scenes", values["check"]);
            Assert.AreEqual("5", values["limit"]);
        }

        [Test]
        public void DoubleDashForms_AreRead()
        {
            var values = Parse("--query=tree --confirm");

            Assert.AreEqual("tree", values["query"]);
            Assert.AreEqual("true", values["confirm"]);
        }

        [Test]
        public void QuotedValues_KeepTheirSpacesAndEscapes()
        {
            var values = Parse("line=\"quest-start \\\"a b\\\"\" other=x");

            Assert.AreEqual("quest-start \"a b\"", values["line"]);
            Assert.AreEqual("x", values["other"]);
        }

        [Test]
        public void Names_IgnoreCaseAndTreatUnderscoreAsDash()
        {
            var values = Parse("Dry_Run=true");

            Assert.IsTrue(values.ContainsKey("dry-run"));
        }

        [Test]
        public void ABareWordWithoutValue_IsAnError()
        {
            Assert.IsFalse(StudioCommandArgs.TryParse("check", out _, out var error));
            StringAssert.Contains("check", error);
        }

        [Test]
        public void AMissingClosingQuote_IsAnError()
        {
            Assert.IsFalse(StudioCommandArgs.TryParse("line=\"open", out _, out var error));
            StringAssert.Contains("quote", error);
        }

        [Test]
        public void AnEmptyValue_IsAllowed()
        {
            Assert.AreEqual(string.Empty, Parse("filter=")["filter"]);
        }

        [TestCase("plain", "plain")]
        [TestCase("two words", "\"two words\"")]
        [TestCase("a\"b", "\"a\\\"b\"")]
        [TestCase("", "\"\"")]
        public void Quote_RoundTripsThroughTheParser(string value, string expected)
        {
            var quoted = StudioCommandArgs.Quote(value);

            Assert.AreEqual(expected, quoted);
            Assert.AreEqual(value, Parse("v=" + quoted)["v"]);
        }
    }

    public sealed class StudioCommandRequestTests
    {
        private static StudioCommandRequest Make(params string[] pairs)
        {
            var values = new Dictionary<string, string>();
            for (var i = 0; i < pairs.Length; i += 2)
            {
                values[pairs[i]] = pairs[i + 1];
            }

            return new StudioCommandRequest("x", values);
        }

        [Test]
        public void Readers_ReturnTheDefaultWhenMissing()
        {
            var request = Make();

            Assert.AreEqual("d", request.GetString("a", "d"));
            Assert.AreEqual(7, request.GetInt("a", 7));
            Assert.IsTrue(request.GetBool("a", true));
            Assert.IsFalse(request.Confirm);
            Assert.IsFalse(request.DryRun);
        }

        [Test]
        public void GetInt_ReadsWholeNumbersAndRejectsTheRest()
        {
            Assert.AreEqual(12, Make("n", "12").GetInt("n", 0));
            Assert.Throws<StudioCommandUsageException>(() => Make("n", "twelve").GetInt("n", 0));
        }

        [TestCase("true", true)]
        [TestCase("YES", true)]
        [TestCase("1", true)]
        [TestCase("false", false)]
        [TestCase("off", false)]
        public void GetBool_AcceptsTheUsualWords(string text, bool expected)
        {
            Assert.AreEqual(expected, Make("f", text).GetBool("f", !expected));
        }

        [Test]
        public void GetBool_RejectsOtherWords()
        {
            Assert.Throws<StudioCommandUsageException>(() => Make("f", "maybe").GetBool("f", false));
        }

        [Test]
        public void ConfirmAndDryRun_ReadTheirFlags()
        {
            var request = Make("confirm", "true", "dry-run", "true");

            Assert.IsTrue(request.Confirm);
            Assert.IsTrue(request.DryRun);
        }
    }

    public sealed class StudioCommandsTests
    {
        private sealed class FakeCommand : IStudioCommand
        {
            private readonly Func<StudioCommandRequest, StudioCommandResult> _run;

            public FakeCommand(string id, StudioCommandEffect effect, Func<StudioCommandRequest, StudioCommandResult> run, params StudioCommandArgument[] arguments)
            {
                Id = id;
                Effect = effect;
                _run = run;
                Arguments = arguments;
            }

            public string Id { get; }

            public string Description => "Fake";

            public StudioCommandEffect Effect { get; }

            public IReadOnlyList<StudioCommandArgument> Arguments { get; }

            public int Runs { get; private set; }

            public StudioCommandResult Execute(StudioCommandRequest request)
            {
                Runs++;
                return _run(request);
            }
        }

        private static StudioCommandResult Ok(StudioCommandRequest request) => StudioCommandResult.Ok("done");

        [TestCase("health.run", true)]
        [TestCase("search", true)]
        [TestCase("a.b-c_d.e1", true)]
        [TestCase("", false)]
        [TestCase("Health.Run", false)]
        [TestCase(".run", false)]
        [TestCase("run.", false)]
        [TestCase("a..b", false)]
        [TestCase("a b", false)]
        public void IsValidId_FollowsTheRules(string id, bool expected)
        {
            Assert.AreEqual(expected, StudioCommands.IsValidId(id));
        }

        [Test]
        public void Run_UnknownCommandIsNotFoundAndSuggestsNearOnes()
        {
            var commands = new List<IStudioCommand> { new FakeCommand("health.run", StudioCommandEffect.ReadOnly, Ok) };

            var result = StudioCommands.Run(commands, "health", string.Empty);

            Assert.AreEqual(StudioCommandStatus.NotFound, result.Status);
            StringAssert.Contains("health.run", result.Message);
        }

        [Test]
        public void Run_FindsTheCommandIgnoringCase()
        {
            var command = new FakeCommand("health.run", StudioCommandEffect.ReadOnly, Ok);

            var result = StudioCommands.Run(new List<IStudioCommand> { command }, "Health.Run", string.Empty);

            Assert.IsTrue(result.Success);
            Assert.AreEqual(1, command.Runs);
        }

        [Test]
        public void Run_ABadArgumentLineIsInvalidUsageAndTheCommandDoesNotRun()
        {
            var command = new FakeCommand("x", StudioCommandEffect.ReadOnly, Ok);

            var result = StudioCommands.Run(new List<IStudioCommand> { command }, "x", "oops");

            Assert.AreEqual(StudioCommandStatus.InvalidUsage, result.Status);
            Assert.AreEqual(0, command.Runs);
        }

        [Test]
        public void Run_MissingRequiredArgumentsAreListed()
        {
            var command = new FakeCommand("x", StudioCommandEffect.ReadOnly, Ok, new StudioCommandArgument("check", "c", true));

            var result = StudioCommands.Run(new List<IStudioCommand> { command }, "x", string.Empty);

            Assert.AreEqual(StudioCommandStatus.InvalidUsage, result.Status);
            StringAssert.Contains("check", result.Message);
            Assert.AreEqual(0, command.Runs);
        }

        [Test]
        public void Run_UnknownArgumentsAreRefused()
        {
            var command = new FakeCommand("x", StudioCommandEffect.ReadOnly, Ok);

            var result = StudioCommands.Run(new List<IStudioCommand> { command }, "x", "typo=1");

            Assert.AreEqual(StudioCommandStatus.InvalidUsage, result.Status);
            StringAssert.Contains("typo", result.Message);
        }

        [Test]
        public void Run_ConfirmAndDryRunAreAlwaysKnown()
        {
            var command = new FakeCommand("x", StudioCommandEffect.Additive, Ok);

            Assert.IsTrue(StudioCommands.Run(new List<IStudioCommand> { command }, "x", "--confirm --dry-run").Success);
        }

        [Test]
        public void Run_ADestructiveCommandNeedsConfirmOrDryRun()
        {
            var command = new FakeCommand("wipe", StudioCommandEffect.Destructive, Ok);
            var commands = new List<IStudioCommand> { command };

            Assert.AreEqual(StudioCommandStatus.InvalidUsage, StudioCommands.Run(commands, "wipe", string.Empty).Status);
            Assert.AreEqual(0, command.Runs);

            Assert.IsTrue(StudioCommands.Run(commands, "wipe", "confirm=true").Success);
            Assert.IsTrue(StudioCommands.Run(commands, "wipe", "dry-run=true").Success);
            Assert.AreEqual(2, command.Runs);
        }

        [Test]
        public void Run_ConfirmFalseDoesNotCount()
        {
            var command = new FakeCommand("wipe", StudioCommandEffect.Destructive, Ok);

            var result = StudioCommands.Run(new List<IStudioCommand> { command }, "wipe", "confirm=false");

            Assert.AreEqual(StudioCommandStatus.InvalidUsage, result.Status);
        }

        [Test]
        public void Run_ACommandThatReadsABadValueGivesAUsageError()
        {
            var command = new FakeCommand("x", StudioCommandEffect.ReadOnly, request =>
            {
                request.GetInt("limit", 1);
                return StudioCommandResult.Ok("done");
            }, new StudioCommandArgument("limit", "n"));

            var result = StudioCommands.Run(new List<IStudioCommand> { command }, "x", "limit=many");

            Assert.AreEqual(StudioCommandStatus.InvalidUsage, result.Status);
            StringAssert.Contains("limit", result.Message);
        }

        [Test]
        public void Run_AnExceptionBecomesAFailureInsteadOfEscaping()
        {
            var command = new FakeCommand("boom", StudioCommandEffect.ReadOnly, _ => throw new InvalidOperationException("kaput"));

            UnityEngine.TestTools.LogAssert.Expect(UnityEngine.LogType.Error, new System.Text.RegularExpressions.Regex("Command 'boom' failed"));
            UnityEngine.TestTools.LogAssert.Expect(UnityEngine.LogType.Exception, new System.Text.RegularExpressions.Regex("kaput"));
            var result = StudioCommands.Run(new List<IStudioCommand> { command }, "boom", string.Empty);

            Assert.AreEqual(StudioCommandStatus.Failed, result.Status);
            StringAssert.Contains("kaput", result.Message);
        }

        [Test]
        public void Run_ANullResultBecomesAFailure()
        {
            var command = new FakeCommand("nothing", StudioCommandEffect.ReadOnly, _ => null);

            Assert.AreEqual(StudioCommandStatus.Failed, StudioCommands.Run(new List<IStudioCommand> { command }, "nothing", string.Empty).Status);
        }

        [Test]
        public void Result_ToJsonHasStatusMessageAndData()
        {
            var result = StudioCommandResult.Fail("bad", new StudioRecord().Add("n", 2));

            Assert.AreEqual("{\"success\":false,\"status\":\"Failed\",\"message\":\"bad\",\"data\":{\"n\":2}}", result.ToJson());
        }

        [Test]
        public void Describe_ListsTheArgumentsAndTheDestructiveFlags()
        {
            var command = new FakeCommand("wipe", StudioCommandEffect.Destructive, Ok, new StudioCommandArgument("what", "The thing.", true));

            var text = StudioCommands.Describe(command);

            StringAssert.Contains("wipe", text);
            StringAssert.Contains("what (required)", text);
            StringAssert.Contains("confirm", text);
            StringAssert.Contains("dry-run", text);
        }
    }

    public sealed class StudioBatchTests
    {
        [Test]
        public void TryRead_FindsTheThreeFlags()
        {
            var line = new[] { "Unity.exe", "-batchmode", "-studio-command", "health.run", "-studio-args", "check=a b", "-studio-output", "out/r.json", "-quit" };

            Assert.IsTrue(StudioBatch.TryRead(line, out var id, out var args, out var output));
            Assert.AreEqual("health.run", id);
            Assert.AreEqual("check=a b", args);
            Assert.AreEqual("out/r.json", output);
        }

        [Test]
        public void TryRead_NeedsTheCommand()
        {
            Assert.IsFalse(StudioBatch.TryRead(new[] { "Unity.exe", "-batchmode" }, out _, out _, out _));
            Assert.IsFalse(StudioBatch.TryRead(new[] { "Unity.exe", "-studio-command" }, out _, out _, out _));
            Assert.IsFalse(StudioBatch.TryRead(null, out _, out _, out _));
        }

        [Test]
        public void ExitCodes_MatchTheStatuses()
        {
            Assert.AreEqual(0, StudioBatch.ExitCodeOf(StudioCommandStatus.Success));
            Assert.AreEqual(1, StudioBatch.ExitCodeOf(StudioCommandStatus.Failed));
            Assert.AreEqual(2, StudioBatch.ExitCodeOf(StudioCommandStatus.InvalidUsage));
            Assert.AreEqual(3, StudioBatch.ExitCodeOf(StudioCommandStatus.NotFound));
        }
    }

    public sealed class StudioHealthReportTests
    {
        private sealed class FakeCheck : IStudioPreflightCheck
        {
            private readonly StudioPreflightResult _result;

            public FakeCheck(string id, int errors, int warnings)
            {
                Id = id;
                _result = new StudioPreflightResult(errors, warnings, id + " summary");
            }

            public string Id { get; }

            public string Title => Id;

            public int Order => 0;

            public StudioPreflightResult Run(Action<float> reportProgress) => _result;
        }

        [Test]
        public void Report_IsSuccessfulWhenNothingFails()
        {
            var runner = new StudioHealthRunner(new IStudioPreflightCheck[] { new FakeCheck("a", 0, 0), new FakeCheck("b", 0, 2) });

            StudioHealthRunCommand.Run(runner);
            var result = StudioHealthRunCommand.Report(runner);

            Assert.IsTrue(result.Success);
            StringAssert.Contains("\"id\":\"b\"", result.ToJson());
            StringAssert.Contains("\"status\":\"Warnings\"", result.ToJson());
        }

        [Test]
        public void Report_FailsWhenACheckFails()
        {
            var runner = new StudioHealthRunner(new IStudioPreflightCheck[] { new FakeCheck("a", 1, 0) });

            StudioHealthRunCommand.Run(runner);
            var result = StudioHealthRunCommand.Report(runner);

            Assert.AreEqual(StudioCommandStatus.Failed, result.Status);
            StringAssert.Contains("\"failed\":1", result.ToJson());
        }
    }
}
