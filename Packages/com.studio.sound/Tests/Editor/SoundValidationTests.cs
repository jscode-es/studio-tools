using System.Collections.Generic;
using NUnit.Framework;
using Studio.Runtime.Sound;

namespace Studio.Editor.Modules.SoundEvents.Tests
{
    public sealed class SoundValidatorTests
    {
        private static SoundEventInfo Event(SoundBus bus, params SoundClipInfo[] clips)
        {
            var info = new SoundEventInfo("SE_Test", "Assets/SE_Test.asset", bus);
            info.Clips.AddRange(clips);
            return info;
        }

        private static SoundClipInfo Clip(string name, int channels = 1, float length = 1f, SoundLoadType load = SoundLoadType.CompressedInMemory, bool mono = false)
        {
            return new SoundClipInfo(name, "Assets/Audio/" + name + ".wav", channels, length, load, mono);
        }

        private static List<SoundIssue> Validate(SoundEventInfo info) => SoundValidator.Validate(new[] { info });

        private static SoundIssue Find(List<SoundIssue> issues, string rule)
        {
            return issues.Find(issue => issue.RuleId == rule);
        }

        [Test]
        public void EventWithoutClips_IsAnError()
        {
            var issues = Validate(Event(SoundBus.Sfx));

            Assert.AreEqual(1, issues.Count);
            Assert.AreEqual(SoundSeverity.Error, issues[0].Severity);
            Assert.AreEqual("no-clips", issues[0].RuleId);
        }

        [Test]
        public void EmptySlots_AreAWarning()
        {
            var info = Event(SoundBus.Sfx, Clip("a"));
            info.EmptySlots = 2;

            var issue = Find(Validate(info), "empty-slot");

            Assert.IsNotNull(issue);
            Assert.AreEqual(SoundSeverity.Warning, issue.Severity);
        }

        [Test]
        public void MusicOrAmbience_LongClipNotStreaming_SuggestsStreaming()
        {
            foreach (var bus in new[] { SoundBus.Music, SoundBus.Ambience })
            {
                var issue = Find(Validate(Event(bus, Clip("theme", 2, 120f, SoundLoadType.DecompressOnLoad))), "long-not-streaming");

                Assert.IsNotNull(issue, bus.ToString());
                Assert.AreEqual(SoundFixKind.SetStreaming, issue.Fix);
                Assert.IsTrue(issue.IsFixable);
            }
        }

        [Test]
        public void MusicAlreadyStreaming_IsFine()
        {
            var issues = Validate(Event(SoundBus.Music, Clip("theme", 2, 120f, SoundLoadType.Streaming)));

            Assert.AreEqual(0, issues.Count);
        }

        [Test]
        public void ShortMusicJingle_DoesNotNeedStreaming()
        {
            var issues = Validate(Event(SoundBus.Music, Clip("sting", 2, 3f, SoundLoadType.DecompressOnLoad)));

            Assert.IsNull(Find(issues, "long-not-streaming"));
        }

        [Test]
        public void ShortSfxStreaming_SuggestsCompressedInMemory()
        {
            var issue = Find(Validate(Event(SoundBus.Sfx, Clip("click", 1, 0.3f, SoundLoadType.Streaming))), "short-streaming");

            Assert.IsNotNull(issue);
            Assert.AreEqual(SoundFixKind.SetCompressedInMemory, issue.Fix);
        }

        [Test]
        public void LongSfxStreaming_IsAllowed()
        {
            var issues = Validate(Event(SoundBus.Sfx, Clip("engine", 1, 40f, SoundLoadType.Streaming)));

            Assert.IsNull(Find(issues, "short-streaming"));
        }

        [Test]
        public void StereoSfx_SuggestsMono()
        {
            var issue = Find(Validate(Event(SoundBus.Sfx, Clip("hit", 2))), "sfx-stereo");

            Assert.IsNotNull(issue);
            Assert.AreEqual(SoundFixKind.ForceToMono, issue.Fix);
        }

        [Test]
        public void StereoSfx_AlreadyForcedToMono_IsFine()
        {
            var issues = Validate(Event(SoundBus.Sfx, Clip("hit", 2, mono: true)));

            Assert.IsNull(Find(issues, "sfx-stereo"));
        }

        [Test]
        public void StereoMusicAndUi_AreNotFlagged()
        {
            Assert.IsNull(Find(Validate(Event(SoundBus.Music, Clip("theme", 2, 2f))), "sfx-stereo"));
            Assert.IsNull(Find(Validate(Event(SoundBus.Ui, Clip("click", 2, 0.2f))), "sfx-stereo"));
        }

        [Test]
        public void TheSameClipTwiceInOneEvent_IsReportedOnce()
        {
            var clip = Clip("hit", 2);

            var issues = Validate(Event(SoundBus.Sfx, clip, clip));

            Assert.AreEqual(1, issues.FindAll(issue => issue.RuleId == "sfx-stereo").Count);
        }

        [Test]
        public void ClipWithoutAssetPath_CannotBeFixed()
        {
            var clip = new SoundClipInfo("generated", null, 2, 1f, SoundLoadType.CompressedInMemory, false);

            var issue = Find(Validate(Event(SoundBus.Sfx, clip)), "sfx-stereo");

            Assert.IsNotNull(issue);
            Assert.IsFalse(issue.IsFixable);
        }

        [Test]
        public void Issues_AreOrderedBySeverityThenPath()
        {
            var warning = Event(SoundBus.Sfx, Clip("hit", 2));
            var error = new SoundEventInfo("SE_Empty", "Assets/SE_Empty.asset", SoundBus.Sfx);

            var issues = SoundValidator.Validate(new[] { warning, error });

            Assert.AreEqual(SoundSeverity.Error, issues[0].Severity);
            Assert.AreEqual(SoundSeverity.Warning, issues[1].Severity);
        }
    }

    public sealed class SoundFixerTests
    {
        private sealed class FakeOperations : ISoundFixOperations
        {
            public readonly List<string> Calls = new List<string>();

            public string FailOn;

            public bool Apply(string clipPath, SoundFixKind kind, out string error)
            {
                Calls.Add(clipPath + "|" + kind);
                error = clipPath == FailOn ? "boom" : null;
                return error == null;
            }
        }

        private static SoundIssue Issue(string clip, SoundFixKind fix)
        {
            return new SoundIssue(SoundSeverity.Warning, "rule", "Assets/SE.asset", "SE", "message", clip, fix);
        }

        [Test]
        public void Apply_SameChangeToSameClip_RunsOnce()
        {
            var operations = new FakeOperations();

            var result = SoundFixer.Apply(
                new[] { Issue("a.wav", SoundFixKind.ForceToMono), Issue("a.wav", SoundFixKind.ForceToMono), Issue("a.wav", SoundFixKind.SetStreaming) },
                operations);

            Assert.AreEqual(2, result.Applied);
            Assert.AreEqual(2, operations.Calls.Count);
        }

        [Test]
        public void Apply_SkipsIssuesWithoutAFix()
        {
            var operations = new FakeOperations();

            var result = SoundFixer.Apply(
                new[] { Issue("a.wav", SoundFixKind.None), Issue(null, SoundFixKind.ForceToMono) },
                operations);

            Assert.AreEqual(0, result.Applied);
            Assert.AreEqual(0, operations.Calls.Count);
        }

        [Test]
        public void Apply_ReportsFailuresAndKeepsGoing()
        {
            var operations = new FakeOperations { FailOn = "bad.wav" };

            var result = SoundFixer.Apply(
                new[] { Issue("bad.wav", SoundFixKind.ForceToMono), Issue("good.wav", SoundFixKind.ForceToMono) },
                operations);

            Assert.AreEqual(1, result.Applied);
            Assert.AreEqual(1, result.Errors.Count);
            StringAssert.Contains("bad.wav", result.Errors[0]);
        }
    }

    public sealed class SoundNamingTests
    {
        [TestCase("footstep_01", "footstep")]
        [TestCase("footstep-02", "footstep")]
        [TestCase("footstep 3", "footstep")]
        [TestCase("footstep12", "footstep")]
        [TestCase("explosion", "explosion")]
        [TestCase("01", "01")]
        [TestCase("", "")]
        public void GroupName_StripsTheVariationNumber(string clip, string expected)
        {
            Assert.AreEqual(expected, SoundNaming.GroupName(clip));
        }

        [Test]
        public void Group_PutsVariationsTogetherAndKeepsTheOrder()
        {
            var groups = SoundNaming.Group(new[] { "step_01", "jump", "step_02", "Step_03" });

            Assert.AreEqual(2, groups.Count);
            Assert.AreEqual("step", groups[0].Key);
            CollectionAssert.AreEqual(new[] { "step_01", "step_02", "Step_03" }, groups[0].Value);
            Assert.AreEqual("jump", groups[1].Key);
        }

        [TestCase("Assets/Audio/Music/theme.wav", SoundBus.Music)]
        [TestCase("Assets/Audio/Ambience/wind.wav", SoundBus.Ambience)]
        [TestCase("Assets/Audio/UI/click.wav", SoundBus.Ui)]
        [TestCase("Assets/Audio/Sfx/hit.wav", SoundBus.Sfx)]
        [TestCase("Assets/Anything/else.wav", SoundBus.Sfx)]
        [TestCase("", SoundBus.Sfx)]
        public void GuessBus_UsesTheFolderName(string path, SoundBus expected)
        {
            Assert.AreEqual(expected, SoundNaming.GuessBus(path));
        }

        [Test]
        public void LoopsByDefault_OnlyForMusicAndAmbience()
        {
            Assert.IsTrue(SoundNaming.LoopsByDefault(SoundBus.Music));
            Assert.IsTrue(SoundNaming.LoopsByDefault(SoundBus.Ambience));
            Assert.IsFalse(SoundNaming.LoopsByDefault(SoundBus.Sfx));
            Assert.IsFalse(SoundNaming.LoopsByDefault(SoundBus.Ui));
        }

        [Test]
        public void EventAssetName_IsPrefixedAndHasNoSpaces()
        {
            Assert.AreEqual("SE_Door_Open", SoundNaming.EventAssetName("Door Open"));
            Assert.AreEqual("SE_Sound", SoundNaming.EventAssetName("  "));
        }
    }
}
