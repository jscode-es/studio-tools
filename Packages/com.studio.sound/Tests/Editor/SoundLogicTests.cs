using System.Collections.Generic;
using NUnit.Framework;
using Studio.Runtime.Sound;

namespace Studio.Editor.Modules.SoundEvents.Tests
{
    public sealed class SoundClipPickerTests
    {
        [Test]
        public void Next_WithoutClips_ReturnsMinusOne()
        {
            Assert.AreEqual(-1, SoundClipPicker.Next(0, -1, true, 0.5f));
        }

        [Test]
        public void Next_UsesTheWholeRange()
        {
            Assert.AreEqual(0, SoundClipPicker.Next(4, -1, false, 0f));
            Assert.AreEqual(3, SoundClipPicker.Next(4, -1, false, 0.999f));
            Assert.AreEqual(3, SoundClipPicker.Next(4, -1, false, 5f), "A value out of range is clamped.");
            Assert.AreEqual(0, SoundClipPicker.Next(4, -1, false, -1f));
        }

        [Test]
        public void Next_AvoidRepeat_NeverReturnsTheLastIndex()
        {
            for (var last = 0; last < 4; last++)
            {
                for (var step = 0; step < 100; step++)
                {
                    var index = SoundClipPicker.Next(4, last, true, step / 100f);
                    Assert.AreNotEqual(last, index);
                    Assert.That(index, Is.InRange(0, 3));
                }
            }
        }

        [Test]
        public void Next_AvoidRepeat_CanReachEveryOtherIndex()
        {
            var seen = new HashSet<int>();
            for (var step = 0; step < 100; step++)
            {
                seen.Add(SoundClipPicker.Next(4, 1, true, step / 100f));
            }

            CollectionAssert.AreEquivalent(new[] { 0, 2, 3 }, seen);
        }

        [Test]
        public void Next_SingleClip_AlwaysPlaysIt()
        {
            Assert.AreEqual(0, SoundClipPicker.Next(1, 0, true, 0.7f));
        }
    }

    public sealed class SoundRangeTests
    {
        [Test]
        public void Evaluate_InterpolatesAndClamps()
        {
            var range = new SoundRange(0.5f, 1.5f);

            Assert.AreEqual(0.5f, range.Evaluate(0f), 0.0001f);
            Assert.AreEqual(1f, range.Evaluate(0.5f), 0.0001f);
            Assert.AreEqual(1.5f, range.Evaluate(2f), 0.0001f);
            Assert.AreEqual(0.5f, range.Evaluate(-1f), 0.0001f);
        }

        [Test]
        public void Fixed_HasNoSpread()
        {
            var range = SoundRange.Fixed(0.8f);

            Assert.AreEqual(0.8f, range.Evaluate(0.3f), 0.0001f);
        }

        [Test]
        public void Clamped_KeepsBothEndsInsideAndOrdered()
        {
            var clamped = new SoundRange(-1f, 5f).Clamped(0f, 1f);
            var inverted = new SoundRange(0.8f, 0.2f).Clamped(0f, 1f);

            Assert.AreEqual(0f, clamped.Min);
            Assert.AreEqual(1f, clamped.Max);
            Assert.LessOrEqual(inverted.Min, inverted.Max);
        }
    }

    public sealed class BusVolumesTests
    {
        [Test]
        public void Effective_IsMasterTimesBus()
        {
            var volumes = new BusVolumes();
            volumes.SetMaster(0.5f);
            volumes.SetBus(SoundBus.Music, 0.5f);

            Assert.AreEqual(0.25f, volumes.Effective(SoundBus.Music), 0.0001f);
            Assert.AreEqual(0.5f, volumes.Effective(SoundBus.Sfx), 0.0001f);
        }

        [Test]
        public void Mute_SilencesOnlyThatBus()
        {
            var volumes = new BusVolumes();
            volumes.SetMuted(SoundBus.Ui, true);

            Assert.AreEqual(0f, volumes.Effective(SoundBus.Ui));
            Assert.AreEqual(1f, volumes.Effective(SoundBus.Sfx));
            Assert.IsTrue(volumes.IsMuted(SoundBus.Ui));
        }

        [Test]
        public void MasterMute_SilencesEverything()
        {
            var volumes = new BusVolumes();
            volumes.SetMasterMuted(true);

            foreach (SoundBus bus in System.Enum.GetValues(typeof(SoundBus)))
            {
                Assert.AreEqual(0f, volumes.Effective(bus));
            }
        }

        [Test]
        public void Volumes_AreClamped()
        {
            var volumes = new BusVolumes();
            volumes.SetBus(SoundBus.Sfx, 4f);
            volumes.SetMaster(-2f);
            volumes.SetBus(SoundBus.Music, float.NaN);

            Assert.AreEqual(1f, volumes.GetBus(SoundBus.Sfx));
            Assert.AreEqual(0f, volumes.Master);
            Assert.AreEqual(0f, volumes.GetBus(SoundBus.Music));
        }

        [Test]
        public void Changes_RaiseTheEvent()
        {
            var volumes = new BusVolumes();
            var raised = 0;
            volumes.Changed += () => raised++;

            volumes.SetMaster(0.2f);
            volumes.SetBus(SoundBus.Sfx, 0.2f);
            volumes.SetMuted(SoundBus.Sfx, true);
            volumes.SetMasterMuted(true);

            Assert.AreEqual(4, raised);
        }
    }

    public sealed class VoiceStealingTests
    {
        [Test]
        public void Choose_WithoutVoices_ReturnsMinusOne()
        {
            Assert.AreEqual(-1, VoiceStealing.Choose(new List<VoiceSnapshot>(), 128));
        }

        [Test]
        public void Choose_TakesTheLeastImportantVoice()
        {
            var voices = new List<VoiceSnapshot>
            {
                new VoiceSnapshot(10, 1f, 5f),
                new VoiceSnapshot(200, 1f, 1f),
                new VoiceSnapshot(100, 1f, 9f),
            };

            Assert.AreEqual(1, VoiceStealing.Choose(voices, 128));
        }

        [Test]
        public void Choose_SamePriority_TakesTheQuietestThenTheOldest()
        {
            var quietest = new List<VoiceSnapshot>
            {
                new VoiceSnapshot(128, 0.9f, 1f),
                new VoiceSnapshot(128, 0.2f, 1f),
            };
            var oldest = new List<VoiceSnapshot>
            {
                new VoiceSnapshot(128, 0.5f, 1f),
                new VoiceSnapshot(128, 0.5f, 9f),
            };

            Assert.AreEqual(1, VoiceStealing.Choose(quietest, 128));
            Assert.AreEqual(1, VoiceStealing.Choose(oldest, 128));
        }

        [Test]
        public void Choose_NeverStealsAMoreImportantVoice()
        {
            var voices = new List<VoiceSnapshot>
            {
                new VoiceSnapshot(0, 1f, 5f),
                new VoiceSnapshot(50, 1f, 5f),
            };

            Assert.AreEqual(-1, VoiceStealing.Choose(voices, 100), "The new sound is less important than everything playing.");
            Assert.AreEqual(1, VoiceStealing.Choose(voices, 50), "Equal importance may replace.");
        }
    }

    public sealed class CrossfadeTests
    {
        [Test]
        public void Crossfade_GoesFromOutgoingToIncoming()
        {
            var fade = new Crossfade(2f);

            Assert.AreEqual(1f, fade.OutgoingVolume, 0.0001f);
            Assert.AreEqual(0f, fade.IncomingVolume, 0.0001f);
            Assert.IsFalse(fade.IsDone);

            fade.Advance(1f);
            Assert.AreEqual(0.5f, fade.Progress, 0.0001f);
            Assert.AreEqual(0.7071f, fade.OutgoingVolume, 0.001f);
            Assert.AreEqual(0.7071f, fade.IncomingVolume, 0.001f);

            fade.Advance(5f);
            Assert.IsTrue(fade.IsDone);
            Assert.AreEqual(0f, fade.OutgoingVolume, 0.0001f);
            Assert.AreEqual(1f, fade.IncomingVolume, 0.0001f);
        }

        [Test]
        public void Crossfade_WithoutDuration_IsInstant()
        {
            var fade = new Crossfade(0f);

            Assert.IsTrue(fade.IsDone);
            Assert.AreEqual(1f, fade.IncomingVolume, 0.0001f);
        }

        [Test]
        public void Crossfade_IgnoresNegativeTime()
        {
            var fade = new Crossfade(1f);
            fade.Advance(-3f);

            Assert.AreEqual(0f, fade.Progress);
        }

        [Test]
        public void Crossfade_KeepsConstantPower()
        {
            var fade = new Crossfade(4f);
            for (var i = 0; i < 8; i++)
            {
                var power = (fade.OutgoingVolume * fade.OutgoingVolume) + (fade.IncomingVolume * fade.IncomingVolume);
                Assert.AreEqual(1f, power, 0.001f);
                fade.Advance(0.5f);
            }
        }
    }

    public sealed class PlayCooldownTests
    {
        [Test]
        public void TryPlay_BlocksUntilTheCooldownPasses()
        {
            var cooldown = new PlayCooldown<string>();

            Assert.IsTrue(cooldown.TryPlay("step", 10f, 0.5f));
            Assert.IsFalse(cooldown.TryPlay("step", 10.4f, 0.5f));
            Assert.IsTrue(cooldown.TryPlay("step", 10.5f, 0.5f));
        }

        [Test]
        public void TryPlay_KeysAreIndependent()
        {
            var cooldown = new PlayCooldown<string>();

            Assert.IsTrue(cooldown.TryPlay("a", 1f, 5f));
            Assert.IsTrue(cooldown.TryPlay("b", 1f, 5f));
        }

        [Test]
        public void TryPlay_ZeroCooldown_AlwaysAllows()
        {
            var cooldown = new PlayCooldown<string>();

            Assert.IsTrue(cooldown.TryPlay("a", 1f, 0f));
            Assert.IsTrue(cooldown.TryPlay("a", 1f, 0f));
        }

        [Test]
        public void Clear_ForgetsEverything()
        {
            var cooldown = new PlayCooldown<string>();
            cooldown.TryPlay("a", 1f, 5f);

            cooldown.Clear();

            Assert.IsTrue(cooldown.TryPlay("a", 1.1f, 5f));
        }
    }
}
