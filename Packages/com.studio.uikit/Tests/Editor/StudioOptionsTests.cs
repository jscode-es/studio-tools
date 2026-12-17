using System.Collections.Generic;
using NUnit.Framework;
using Studio.Runtime.UIKit;

namespace Studio.Editor.Modules.UiKit.Tests
{
    public sealed class StudioOptionsDataTests
    {
        [Test]
        public void Defaults_AreInRange()
        {
            var data = StudioOptionsData.Defaults();
            var copy = data.Clone();

            copy.Sanitize();

            Assert.AreEqual(data.masterVolume, copy.masterVolume);
            Assert.AreEqual(data.sensitivity, copy.sensitivity);
            Assert.AreEqual(-1, copy.qualityLevel);
            Assert.AreEqual(string.Empty, copy.language);
        }

        [Test]
        public void Sanitize_ClampsVolumesAndSensitivity()
        {
            var data = new StudioOptionsData { masterVolume = 3f, musicVolume = -1f, sfxVolume = 0.5f, sensitivity = 100f };

            data.Sanitize();

            Assert.AreEqual(1f, data.masterVolume);
            Assert.AreEqual(0f, data.musicVolume);
            Assert.AreEqual(0.5f, data.sfxVolume);
            Assert.AreEqual(StudioOptionsData.MaxSensitivity, data.sensitivity);
        }

        [Test]
        public void Sanitize_ReplacesBadNumbersWithTheDefaults()
        {
            var data = new StudioOptionsData { masterVolume = float.NaN, sensitivity = float.PositiveInfinity };

            data.Sanitize();

            Assert.AreEqual(1f, data.masterVolume);
            Assert.AreEqual(1f, data.sensitivity);
        }

        [Test]
        public void Sanitize_DropsAHalfDefinedResolution()
        {
            var data = new StudioOptionsData { width = 1920, height = 0, qualityLevel = -7, language = null };

            data.Sanitize();

            Assert.AreEqual(0, data.width);
            Assert.AreEqual(0, data.height);
            Assert.AreEqual(-1, data.qualityLevel);
            Assert.AreEqual(string.Empty, data.language);
        }

        [Test]
        public void Json_RoundTripsEveryValue()
        {
            var data = new StudioOptionsData
            {
                masterVolume = 0.25f,
                musicVolume = 0.5f,
                sfxVolume = 0.75f,
                fullscreen = false,
                width = 1280,
                height = 720,
                qualityLevel = 2,
                vsync = false,
                language = "es",
                subtitles = false,
                sensitivity = 2f,
                invertY = true,
            };

            var read = StudioOptionsData.FromJson(data.ToJson());

            Assert.AreEqual(0.25f, read.masterVolume);
            Assert.AreEqual(0.5f, read.musicVolume);
            Assert.AreEqual(0.75f, read.sfxVolume);
            Assert.IsFalse(read.fullscreen);
            Assert.AreEqual(1280, read.width);
            Assert.AreEqual(720, read.height);
            Assert.AreEqual(2, read.qualityLevel);
            Assert.IsFalse(read.vsync);
            Assert.AreEqual("es", read.language);
            Assert.IsFalse(read.subtitles);
            Assert.AreEqual(2f, read.sensitivity);
            Assert.IsTrue(read.invertY);
        }

        [Test]
        public void FromJson_GivesTheDefaultsForEmptyOrDamagedText()
        {
            Assert.AreEqual(1f, StudioOptionsData.FromJson(null).masterVolume);
            Assert.AreEqual(1f, StudioOptionsData.FromJson("   ").masterVolume);
            Assert.AreEqual(1f, StudioOptionsData.FromJson("{ not json").masterVolume);
        }

        [Test]
        public void FromJson_KeepsTheDefaultOfAMissingValue()
        {
            var read = StudioOptionsData.FromJson("{\"masterVolume\":0.3}");

            Assert.AreEqual(0.3f, read.masterVolume, 0.0001f);
            Assert.AreEqual(0.8f, read.musicVolume, 0.0001f);
            Assert.IsTrue(read.subtitles);
        }

        [Test]
        public void Clone_IsIndependent()
        {
            var data = StudioOptionsData.Defaults();
            var copy = data.Clone();

            copy.masterVolume = 0.1f;

            Assert.AreEqual(1f, data.masterVolume);
        }
    }

    public sealed class ResolutionListTests
    {
        [Test]
        public void Build_RemovesDuplicatesAndInvalidSizes()
        {
            var list = ResolutionList.Build(
                new[] { new ScreenSize(1920, 1080), new ScreenSize(1920, 1080), new ScreenSize(0, 0), new ScreenSize(1280, 720) },
                new ScreenSize(1280, 720));

            Assert.AreEqual(2, list.Count);
        }

        [Test]
        public void Build_SortsFromSmallestToLargest()
        {
            var list = ResolutionList.Build(
                new[] { new ScreenSize(2560, 1440), new ScreenSize(1280, 720), new ScreenSize(1920, 1080) },
                new ScreenSize(1280, 720));

            Assert.AreEqual(1280, list[0].Width);
            Assert.AreEqual(1920, list[1].Width);
            Assert.AreEqual(2560, list[2].Width);
        }

        [Test]
        public void Build_IncludesTheCurrentSize()
        {
            var list = ResolutionList.Build(new[] { new ScreenSize(1920, 1080) }, new ScreenSize(1000, 600));

            Assert.AreEqual(2, list.Count);
            Assert.GreaterOrEqual(ResolutionList.IndexOf(list, new ScreenSize(1000, 600)), 0);
        }

        [Test]
        public void Build_AcceptsNoSizes()
        {
            Assert.AreEqual(0, ResolutionList.Build(null, new ScreenSize(0, 0)).Count);
        }

        [Test]
        public void IndexOf_ReturnsMinusOneWhenMissing()
        {
            var list = new List<ScreenSize> { new ScreenSize(800, 600) };

            Assert.AreEqual(-1, ResolutionList.IndexOf(list, new ScreenSize(1, 1)));
            Assert.AreEqual(-1, ResolutionList.IndexOf(null, new ScreenSize(800, 600)));
            Assert.AreEqual("800 x 600", list[0].Label);
        }
    }

    public sealed class StudioOptionsTests
    {
        private sealed class MemoryStore : IOptionsStore
        {
            public string Text;
            public int Flushes;

            public bool Exists => Text != null;

            public string Read() => Text ?? string.Empty;

            public void Write(string json) => Text = json;

            public void Flush() => Flushes++;
        }

        private sealed class RecordingBridge : IOptionsBridge
        {
            public int Calls;
            public StudioOptionsData Last;

            public void Apply(StudioOptionsData data)
            {
                Calls++;
                Last = data.Clone();
            }
        }

        private sealed class FailingBridge : IOptionsBridge
        {
            public void Apply(StudioOptionsData data)
            {
                throw new System.InvalidOperationException("boom");
            }
        }

        private MemoryStore _store;

        [SetUp]
        public void SetUp()
        {
            StudioOptions.ResetState();
            StudioOptions.ApplyToUnity = false;
            _store = new MemoryStore();
            StudioOptions.Store = _store;
        }

        [TearDown]
        public void TearDown()
        {
            StudioOptions.ResetState();
        }

        [Test]
        public void Data_StartsAsTheDefaultsWhenNothingWasSaved()
        {
            Assert.IsFalse(StudioOptions.HasSavedOptions);
            Assert.AreEqual(1f, StudioOptions.Data.masterVolume);
        }

        [Test]
        public void Update_AppliesStoresAndNotifies()
        {
            var bridge = new RecordingBridge();
            StudioOptions.AddBridge(bridge);
            var notified = 0;
            StudioOptions.Changed += _ => notified++;

            StudioOptions.Update(data => data.musicVolume = 0.2f);

            Assert.AreEqual(1, bridge.Calls);
            Assert.AreEqual(0.2f, bridge.Last.musicVolume, 0.0001f);
            Assert.AreEqual(1, notified);
            Assert.IsTrue(StudioOptions.HasSavedOptions);
            StringAssert.Contains("musicVolume", _store.Text);
        }

        [Test]
        public void Update_KeepsTheValuesValid()
        {
            StudioOptions.Update(data => data.masterVolume = 9f);

            Assert.AreEqual(1f, StudioOptions.Data.masterVolume);
        }

        [Test]
        public void Update_WithoutAnEditDoesNothing()
        {
            StudioOptions.Update(null);

            Assert.IsFalse(StudioOptions.HasSavedOptions);
        }

        [Test]
        public void Options_AreReadBackFromTheStore()
        {
            StudioOptions.Update(data => data.sensitivity = 2.5f);
            var text = _store.Text;

            StudioOptions.ResetState();
            StudioOptions.ApplyToUnity = false;
            _store = new MemoryStore { Text = text };
            StudioOptions.Store = _store;

            Assert.AreEqual(2.5f, StudioOptions.Data.sensitivity, 0.0001f);
        }

        [Test]
        public void AddBridge_AppliesTheSavedOptionsRightAway()
        {
            StudioOptions.Update(data => data.sfxVolume = 0.4f);
            var bridge = new RecordingBridge();

            StudioOptions.AddBridge(bridge);

            Assert.AreEqual(1, bridge.Calls);
            Assert.AreEqual(0.4f, bridge.Last.sfxVolume, 0.0001f);
        }

        [Test]
        public void AddBridge_IgnoresTheSameBridgeTwice()
        {
            var bridge = new RecordingBridge();
            StudioOptions.AddBridge(bridge);
            StudioOptions.AddBridge(bridge);

            StudioOptions.Apply();

            Assert.AreEqual(1, bridge.Calls);
        }

        [Test]
        public void RemoveBridge_StopsTheCalls()
        {
            var bridge = new RecordingBridge();
            StudioOptions.AddBridge(bridge);
            StudioOptions.RemoveBridge(bridge);

            StudioOptions.Update(data => data.invertY = true);

            Assert.AreEqual(0, bridge.Calls);
        }

        [Test]
        public void ABridgeThatFails_DoesNotStopTheOthers()
        {
            var bridge = new RecordingBridge();
            StudioOptions.AddBridge(new FailingBridge());
            StudioOptions.AddBridge(bridge);

            UnityEngine.TestTools.LogAssert.Expect(UnityEngine.LogType.Warning, new System.Text.RegularExpressions.Regex("options bridge failed"));
            StudioOptions.Update(data => data.subtitles = false);

            Assert.AreEqual(1, bridge.Calls);
            Assert.IsFalse(bridge.Last.subtitles);
        }

        [Test]
        public void ResetToDefaults_PutsEveryChoiceBack()
        {
            StudioOptions.Update(data =>
            {
                data.masterVolume = 0.1f;
                data.vsync = false;
                data.language = "fr";
                data.invertY = true;
            });

            StudioOptions.ResetToDefaults();

            var data1 = StudioOptions.Data;
            Assert.AreEqual(1f, data1.masterVolume);
            Assert.IsTrue(data1.vsync);
            Assert.AreEqual(string.Empty, data1.language);
            Assert.IsFalse(data1.invertY);
        }

        [Test]
        public void NotifyLanguage_RecordsTheLanguageWithoutApplyingIt()
        {
            var bridge = new RecordingBridge();
            StudioOptions.AddBridge(bridge);

            StudioOptions.NotifyLanguage("de");

            Assert.AreEqual("de", StudioOptions.Data.language);
            Assert.AreEqual(0, bridge.Calls);
        }

        [Test]
        public void NotifyLanguage_WithTheSameLanguageDoesNotNotify()
        {
            StudioOptions.NotifyLanguage("de");
            var notified = 0;
            StudioOptions.Changed += _ => notified++;

            StudioOptions.NotifyLanguage("de");

            Assert.AreEqual(0, notified);
        }

        [Test]
        public void Flush_WritesToTheDiskOnlyAfterAChange()
        {
            StudioOptions.Flush();
            Assert.AreEqual(0, _store.Flushes);

            StudioOptions.Update(data => data.fullscreen = false);
            StudioOptions.Flush();
            StudioOptions.Flush();

            Assert.AreEqual(1, _store.Flushes);
        }
    }
}
