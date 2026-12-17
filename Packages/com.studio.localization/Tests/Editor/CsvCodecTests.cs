using NUnit.Framework;

namespace Studio.Editor.Modules.Localization.Tests
{
    public sealed class CsvCodecTests
    {
        [Test]
        public void Parse_SplitsRowsAndFields()
        {
            var rows = CsvCodec.Parse("Key,en,es\r\nhello,Hello,Hola\nbye,Bye,Adios\n", ',');

            Assert.AreEqual(3, rows.Count);
            CollectionAssert.AreEqual(new[] { "Key", "en", "es" }, rows[0]);
            CollectionAssert.AreEqual(new[] { "bye", "Bye", "Adios" }, rows[2]);
        }

        [Test]
        public void Parse_KeepsCommasQuotesAndLineBreaksInsideQuotedFields()
        {
            var rows = CsvCodec.Parse("k,\"a, \"\"b\"\"\nc\"\n", ',');

            Assert.AreEqual(1, rows.Count);
            Assert.AreEqual("a, \"b\"\nc", rows[0][1]);
        }

        [Test]
        public void Parse_SkipsABomAndEmptyLines()
        {
            var rows = CsvCodec.Parse("\uFEFFKey,en\n\n\nhello,Hello", ',');

            Assert.AreEqual(2, rows.Count);
            Assert.AreEqual("Key", rows[0][0]);
        }

        [Test]
        public void Parse_KeepsEmptyFields()
        {
            var rows = CsvCodec.Parse("a,,c\n", ',');

            CollectionAssert.AreEqual(new[] { "a", string.Empty, "c" }, rows[0]);
        }

        [Test]
        public void DetectDelimiter_FindsSemicolonsAndTabs()
        {
            Assert.AreEqual(';', CsvCodec.DetectDelimiter("Key;en;es\nhello;Hello;Hola"));
            Assert.AreEqual('\t', CsvCodec.DetectDelimiter("Key\ten\tes\n"));
            Assert.AreEqual(',', CsvCodec.DetectDelimiter("Key,en,es\n"));
            Assert.AreEqual(',', CsvCodec.DetectDelimiter(string.Empty));
        }

        [Test]
        public void DetectDelimiter_IgnoresDelimitersInsideQuotes()
        {
            Assert.AreEqual(',', CsvCodec.DetectDelimiter("\"a;b;c\",d\n"));
        }

        [Test]
        public void Write_QuotesOnlyWhatNeedsIt()
        {
            var rows = new System.Collections.Generic.List<System.Collections.Generic.IReadOnlyList<string>>
            {
                new[] { "plain", "with,comma", "with \"quote\"", "two\nlines", " padded" }
            };

            var text = CsvCodec.Write(rows, ',');

            Assert.AreEqual("plain,\"with,comma\",\"with \"\"quote\"\"\",\"two\nlines\",\" padded\"\r\n", text);
        }

        [Test]
        public void WriteThenParse_RoundTrips()
        {
            var original = new System.Collections.Generic.List<System.Collections.Generic.IReadOnlyList<string>>
            {
                new[] { "Key", "es" },
                new[] { "a;b", "Hola; \"mundo\"\ncon salto" }
            };

            var parsed = CsvCodec.Parse(CsvCodec.Write(original, ';'), ';');

            Assert.AreEqual(2, parsed.Count);
            Assert.AreEqual("a;b", parsed[1][0]);
            Assert.AreEqual("Hola; \"mundo\"\ncon salto", parsed[1][1]);
        }
    }
}
