using System.Collections.Generic;
using NUnit.Framework;
using Studio.Runtime.Diagnostics;

namespace Studio.Editor.Modules.DebugConsole.Tests
{
    public sealed class CommandInvokerTests
    {
        private CommandRegistry _registry;

        [SetUp]
        public void SetUp()
        {
            _registry = new CommandRegistry();
            CommandDiscovery.Discover(new[] { typeof(FixtureCommands) }, _registry, null);
        }

        private CommandResult Run(string name, params string[] arguments)
        {
            return CommandInvoker.Invoke(_registry.Find(name), arguments);
        }

        [Test]
        public void Invoke_ReturnsTheMethodResult()
        {
            var result = Run("echo", "hello");

            Assert.IsTrue(result.Success);
            Assert.AreEqual("hello", result.Message);
        }

        [Test]
        public void Invoke_VoidMethod_ReportsOk()
        {
            var result = Run("noop");

            Assert.IsTrue(result.Success);
            Assert.AreEqual("OK", result.Message);
        }

        [Test]
        public void Invoke_ConvertsArguments()
        {
            Assert.AreEqual("12", Run("add", "5", "7").Message);
            Assert.AreEqual("2.5", Run("scale", "2.5").Message);
            Assert.AreEqual("Hard", Run("level", "hard").Message);
        }

        [Test]
        public void Invoke_OptionalParametersUseTheirDefaults()
        {
            Assert.AreEqual("15", Run("add", "5").Message);
            Assert.AreEqual("Normal", Run("level").Message);
        }

        [Test]
        public void Invoke_MissingRequiredArgument_ShowsUsage()
        {
            var result = Run("add");

            Assert.IsFalse(result.Success);
            StringAssert.Contains("Usage: add <int a> [int b]", result.Message);
        }

        [Test]
        public void Invoke_TooManyArguments_ShowsUsage()
        {
            var result = Run("add", "1", "2", "3");

            Assert.IsFalse(result.Success);
            StringAssert.Contains("Usage:", result.Message);
        }

        [Test]
        public void Invoke_BadArgument_NamesTheParameter()
        {
            var result = Run("add", "abc");

            Assert.IsFalse(result.Success);
            StringAssert.Contains("'a'", result.Message);
            StringAssert.Contains("not a whole number", result.Message);
        }

        [Test]
        public void Invoke_ThrowingCommand_ReportsTheErrorWithoutThrowing()
        {
            var result = Run("fail");

            Assert.IsFalse(result.Success);
            StringAssert.Contains("InvalidOperationException", result.Message);
            StringAssert.Contains("nope", result.Message);
        }

        [Test]
        public void Invoke_NullArguments_ActAsNone()
        {
            Assert.IsTrue(CommandInvoker.Invoke(_registry.Find("noop"), null).Success);
        }

        [Test]
        public void Invoke_NullCommand_Throws()
        {
            Assert.Throws<System.ArgumentNullException>(() => CommandInvoker.Invoke(null, new List<string>()));
        }
    }
}
