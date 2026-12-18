using System.Collections.Generic;
using System.Threading;
using NUnit.Framework;
using Studio.Runtime.Diagnostics;
using UnityEngine;

namespace Studio.Editor.Modules.DebugConsole.Tests
{
    public sealed class ConsoleModelTests
    {
        private static ConsoleLogEntry Entry(ConsoleLogLevel level, string message) =>
            new ConsoleLogEntry(level, message, string.Empty, 0f);

        [Test]
        public void Buffer_CapacityIsClamped()
        {
            Assert.AreEqual(ConsoleLogBuffer.MinCapacity, new ConsoleLogBuffer(1).Capacity);
            Assert.AreEqual(ConsoleLogBuffer.MaxCapacity, new ConsoleLogBuffer(int.MaxValue).Capacity);
            Assert.AreEqual(500, new ConsoleLogBuffer(500).Capacity);
        }

        [Test]
        public void Buffer_DropsTheOldestBeyondCapacityAndKeepsCountsRight()
        {
            var buffer = new ConsoleLogBuffer(ConsoleLogBuffer.MinCapacity);
            for (var i = 0; i < ConsoleLogBuffer.MinCapacity; i++)
            {
                buffer.Add(Entry(ConsoleLogLevel.Error, "old " + i));
            }

            for (var i = 0; i < 10; i++)
            {
                buffer.Add(Entry(ConsoleLogLevel.Log, "new " + i));
            }

            Assert.AreEqual(ConsoleLogBuffer.MinCapacity, buffer.Count);
            Assert.AreEqual(ConsoleLogBuffer.MinCapacity - 10, buffer.CountOf(ConsoleLogLevel.Error));
            Assert.AreEqual(10, buffer.CountOf(ConsoleLogLevel.Log));
            Assert.AreEqual(0, buffer.CountOf(ConsoleLogLevel.Warning));
        }

        [Test]
        public void Buffer_VersionChangesOnAddAndClear()
        {
            var buffer = new ConsoleLogBuffer(100);
            var start = buffer.Version;

            buffer.Add(Entry(ConsoleLogLevel.Log, "a"));
            var afterAdd = buffer.Version;
            buffer.Clear();

            Assert.AreNotEqual(start, afterAdd);
            Assert.AreNotEqual(afterAdd, buffer.Version);
            Assert.AreEqual(0, buffer.Count);
            Assert.AreEqual(0, buffer.CountOf(ConsoleLogLevel.Log));
        }

        [Test]
        public void Buffer_QueryReturnsTheNewestMatchesOldestFirst()
        {
            var buffer = new ConsoleLogBuffer(100);
            for (var i = 0; i < 10; i++)
            {
                buffer.Add(Entry(i % 2 == 0 ? ConsoleLogLevel.Log : ConsoleLogLevel.Warning, "line " + i));
            }

            var result = new List<ConsoleLogEntry>();
            buffer.Query(new ConsoleFilter { ShowWarnings = false }, 3, result);

            Assert.AreEqual(3, result.Count);
            Assert.AreEqual("line 4", result[0].Message);
            Assert.AreEqual("line 8", result[2].Message);
        }

        [Test]
        public void Buffer_QueryWithZeroMaxIsEmpty()
        {
            var buffer = new ConsoleLogBuffer(100);
            buffer.Add(Entry(ConsoleLogLevel.Log, "a"));
            var result = new List<ConsoleLogEntry> { Entry(ConsoleLogLevel.Log, "stale") };

            buffer.Query(new ConsoleFilter(), 0, result);

            Assert.AreEqual(0, result.Count);
        }

        [Test]
        public void Buffer_AcceptsLogsFromOtherThreads()
        {
            var buffer = new ConsoleLogBuffer(10000);
            var threads = new List<Thread>();
            for (var t = 0; t < 4; t++)
            {
                var thread = new Thread(() =>
                {
                    for (var i = 0; i < 500; i++)
                    {
                        buffer.Add(Entry(ConsoleLogLevel.Log, "x"));
                    }
                });
                threads.Add(thread);
                thread.Start();
            }

            foreach (var thread in threads)
            {
                thread.Join();
            }

            Assert.AreEqual(2000, buffer.Count);
            Assert.AreEqual(2000, buffer.CountOf(ConsoleLogLevel.Log));
        }

        [Test]
        public void Filter_ByLevelAndText()
        {
            var filter = new ConsoleFilter { ShowLogs = false, Text = "BOSS" };

            Assert.IsFalse(filter.Matches(Entry(ConsoleLogLevel.Log, "boss spawned")));
            Assert.IsTrue(filter.Matches(Entry(ConsoleLogLevel.Warning, "Boss is angry")));
            Assert.IsFalse(filter.Matches(Entry(ConsoleLogLevel.Warning, "player died")));
            Assert.IsTrue(new ConsoleFilter().Matches(Entry(ConsoleLogLevel.Error, "anything")));
        }

        [TestCase(LogType.Log, ConsoleLogLevel.Log)]
        [TestCase(LogType.Warning, ConsoleLogLevel.Warning)]
        [TestCase(LogType.Error, ConsoleLogLevel.Error)]
        [TestCase(LogType.Assert, ConsoleLogLevel.Error)]
        [TestCase(LogType.Exception, ConsoleLogLevel.Error)]
        public void LevelFrom_MapsUnityLogTypes(LogType type, ConsoleLogLevel expected)
        {
            Assert.AreEqual(expected, ConsoleLogEntry.LevelFrom(type));
        }

        [Test]
        public void Entry_NullTextBecomesEmpty()
        {
            var entry = new ConsoleLogEntry(ConsoleLogLevel.Log, null, null, 0f);

            Assert.AreEqual(string.Empty, entry.Message);
            Assert.AreEqual(string.Empty, entry.StackTrace);
        }

        [Test]
        public void History_NavigatesLikeAShell()
        {
            var history = new ConsoleHistory();
            history.Add("one");
            history.Add("two");
            history.Add("three");

            Assert.AreEqual("three", history.Previous());
            Assert.AreEqual("two", history.Previous());
            Assert.AreEqual("one", history.Previous());
            Assert.AreEqual("one", history.Previous());
            Assert.AreEqual("two", history.Next());
            Assert.AreEqual("three", history.Next());
            Assert.AreEqual(string.Empty, history.Next());
        }

        [Test]
        public void History_IgnoresBlankAndRepeatedLinesAndRespectsCapacity()
        {
            var history = new ConsoleHistory(2);
            history.Add("  ");
            history.Add("a");
            history.Add("a");
            history.Add("b");
            history.Add("c");

            Assert.AreEqual(2, history.Count);
            Assert.AreEqual("c", history.Previous());
            Assert.AreEqual("b", history.Previous());
        }

        [Test]
        public void History_WhenEmptyReturnsNull()
        {
            var history = new ConsoleHistory();

            Assert.IsNull(history.Previous());
            Assert.IsNull(history.Next());
        }

        [Test]
        public void FrameStats_AveragesAndTracksTheWorstFrame()
        {
            var stats = new FrameStats(4);
            stats.Add(0.010f);
            stats.Add(0.010f);
            stats.Add(0.030f);

            Assert.AreEqual(3, stats.SampleCount);
            Assert.AreEqual(16.67f, stats.AverageFrameMilliseconds, 0.01f);
            Assert.AreEqual(30f, stats.WorstFrameMilliseconds, 0.001f);
            Assert.AreEqual(60f, stats.AverageFps, 0.1f);
        }

        [Test]
        public void FrameStats_OnlyKeepsTheLatestWindow()
        {
            var stats = new FrameStats(2);
            stats.Add(0.100f);
            stats.Add(0.010f);
            stats.Add(0.010f);

            Assert.AreEqual(2, stats.SampleCount);
            Assert.AreEqual(10f, stats.WorstFrameMilliseconds, 0.001f);
        }

        [Test]
        public void FrameStats_IgnoresInvalidSamplesAndResets()
        {
            var stats = new FrameStats();
            stats.Add(0f);
            stats.Add(-1f);
            stats.Add(float.NaN);
            Assert.AreEqual(0, stats.SampleCount);
            Assert.AreEqual(0f, stats.AverageFps);

            stats.Add(0.02f);
            stats.Reset();
            Assert.AreEqual(0, stats.SampleCount);
        }

        [Test]
        public void ToggleKey_MatchesTheKeyCode()
        {
            Assert.IsTrue(ConsoleToggleKey.Matches(KeyCode.BackQuote, KeyCode.BackQuote, '\0'));
            Assert.IsTrue(ConsoleToggleKey.Matches(KeyCode.F1, KeyCode.F1, '\0'));
            Assert.IsFalse(ConsoleToggleKey.Matches(KeyCode.BackQuote, KeyCode.A, 'a'));
        }

        [Test]
        public void ToggleKey_BackQuoteAlsoMatchesTheTypedCharacterWithoutAKeyCode()
        {
            Assert.IsTrue(ConsoleToggleKey.Matches(KeyCode.BackQuote, KeyCode.None, '\u00BA'));
            Assert.IsTrue(ConsoleToggleKey.Matches(KeyCode.BackQuote, KeyCode.None, '`'));
            Assert.IsFalse(ConsoleToggleKey.Matches(KeyCode.BackQuote, KeyCode.None, 'a'));
        }

        [Test]
        public void ToggleKey_OtherKeysIgnoreTheCharacterAndNoneNeverMatches()
        {
            Assert.IsFalse(ConsoleToggleKey.Matches(KeyCode.F1, KeyCode.None, '\u00BA'));
            Assert.IsFalse(ConsoleToggleKey.Matches(KeyCode.None, KeyCode.None, '\u00BA'));
            Assert.IsFalse(ConsoleToggleKey.Matches(KeyCode.None, KeyCode.BackQuote, '`'));
        }

        [Test]
        public void FrameStats_RejectsAnEmptyWindow()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new FrameStats(0));
        }

        [Test]
        public void Settings_DefaultsKeepTheConsoleUsableWithoutAnAsset()
        {
            var settings = ScriptableObject.CreateInstance<DebugConsoleSettings>();
            try
            {
                Assert.IsTrue(settings.Enabled);
                Assert.AreEqual(KeyCode.BackQuote, settings.ToggleKey);
                Assert.AreEqual(1000, settings.LogCapacity);
                Assert.AreEqual(0.5f, settings.HeightPercent);
                Assert.IsFalse(settings.ShowOverlayWhenClosed);
                Assert.GreaterOrEqual(settings.EffectiveUiScale, 1f);
            }
            finally
            {
                Object.DestroyImmediate(settings);
            }
        }
    }
}
