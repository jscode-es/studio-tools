using System;
using NUnit.Framework;
using Studio.Runtime.Diagnostics;

namespace Studio.Editor.Modules.DebugConsole.Tests
{
    public sealed class CommandParsingTests
    {
        [Test]
        public void Tokenize_SplitsOnWhitespace()
        {
            Assert.IsTrue(CommandTokenizer.TryTokenize("  give   sword\t3 ", out var tokens, out _));

            CollectionAssert.AreEqual(new[] { "give", "sword", "3" }, tokens);
        }

        [Test]
        public void Tokenize_QuotesGroupWords()
        {
            Assert.IsTrue(CommandTokenizer.TryTokenize("say \"hello big world\" now", out var tokens, out _));

            CollectionAssert.AreEqual(new[] { "say", "hello big world", "now" }, tokens);
        }

        [Test]
        public void Tokenize_EmptyQuotesAreAnEmptyToken()
        {
            Assert.IsTrue(CommandTokenizer.TryTokenize("set name \"\"", out var tokens, out _));

            CollectionAssert.AreEqual(new[] { "set", "name", string.Empty }, tokens);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("    ")]
        public void Tokenize_BlankLine_GivesNoTokens(string line)
        {
            Assert.IsTrue(CommandTokenizer.TryTokenize(line, out var tokens, out _));

            Assert.AreEqual(0, tokens.Count);
        }

        [Test]
        public void Tokenize_OpenQuote_Fails()
        {
            Assert.IsFalse(CommandTokenizer.TryTokenize("say \"oops", out var tokens, out var error));

            Assert.AreEqual(0, tokens.Count);
            StringAssert.Contains("quote", error);
        }

        [Test]
        public void Convert_Numbers_UseInvariantCulture()
        {
            Assert.IsTrue(CommandValueConverter.TryConvert("1.5", typeof(float), out var single, out _));
            Assert.IsTrue(CommandValueConverter.TryConvert("-2.25", typeof(double), out var number, out _));
            Assert.IsTrue(CommandValueConverter.TryConvert("42", typeof(int), out var integer, out _));
            Assert.IsTrue(CommandValueConverter.TryConvert("9000000000", typeof(long), out var big, out _));

            Assert.AreEqual(1.5f, (float)single);
            Assert.AreEqual(-2.25d, (double)number);
            Assert.AreEqual(42, (int)integer);
            Assert.AreEqual(9000000000L, (long)big);
        }

        [TestCase("abc", typeof(int))]
        [TestCase("1.5", typeof(int))]
        [TestCase("1,5", typeof(float))]
        [TestCase("NaN", typeof(float))]
        [TestCase("Infinity", typeof(double))]
        [TestCase("maybe", typeof(bool))]
        [TestCase("Impossible", typeof(FixtureDifficulty))]
        [TestCase("7", typeof(FixtureDifficulty))]
        public void Convert_InvalidText_Fails(string text, Type type)
        {
            Assert.IsFalse(CommandValueConverter.TryConvert(text, type, out var value, out var error));

            Assert.IsNull(value);
            Assert.IsNotEmpty(error);
        }

        [TestCase("true", true)]
        [TestCase("ON", true)]
        [TestCase("1", true)]
        [TestCase("yes", true)]
        [TestCase("false", false)]
        [TestCase("Off", false)]
        [TestCase("0", false)]
        [TestCase("no", false)]
        public void Convert_Bool_AcceptsCommonWords(string text, bool expected)
        {
            Assert.IsTrue(CommandValueConverter.TryConvert(text, typeof(bool), out var value, out _));

            Assert.AreEqual(expected, (bool)value);
        }

        [Test]
        public void Convert_Enum_IgnoresCase()
        {
            Assert.IsTrue(CommandValueConverter.TryConvert("hArD", typeof(FixtureDifficulty), out var value, out _));

            Assert.AreEqual(FixtureDifficulty.Hard, (FixtureDifficulty)value);
        }

        [Test]
        public void IsSupported_ListsTheSupportedTypes()
        {
            Assert.IsTrue(CommandValueConverter.IsSupported(typeof(string)));
            Assert.IsTrue(CommandValueConverter.IsSupported(typeof(FixtureDifficulty)));
            Assert.IsFalse(CommandValueConverter.IsSupported(typeof(UnityEngine.Vector3)));
            Assert.IsFalse(CommandValueConverter.IsSupported(typeof(object)));
        }
    }
}
