using System.Linq;
using NUnit.Framework;
using Studio.Editor.Core;
using Studio.Runtime.GameFeel;
using UnityEngine;

namespace Studio.Editor.Modules.GameFeelTools.Tests
{
    public sealed class ShakeMathTests
    {
        [Test]
        public void AddTrauma_StaysBetweenZeroAndOne()
        {
            Assert.AreEqual(0.7f, ShakeMath.AddTrauma(0.5f, 0.2f), 0.0001f);
            Assert.AreEqual(1f, ShakeMath.AddTrauma(0.9f, 0.5f), 0.0001f);
            Assert.AreEqual(0.5f, ShakeMath.AddTrauma(0.5f, -1f), 0.0001f);
        }

        [Test]
        public void Decay_FallsAtAFixedRateAndStopsAtZero()
        {
            Assert.AreEqual(0.25f, ShakeMath.Decay(1f, 1.5f, 0.5f), 0.0001f);
            Assert.AreEqual(0f, ShakeMath.Decay(0.1f, 1.5f, 1f), 0.0001f);
            Assert.AreEqual(0.8f, ShakeMath.Decay(0.8f, 1.5f, 0f), 0.0001f);
        }

        [Test]
        public void Strength_GrowsWithThePowerOfTheTrauma()
        {
            Assert.AreEqual(0.25f, ShakeMath.Strength(0.5f, 2f), 0.0001f);
            Assert.AreEqual(1f, ShakeMath.Strength(1f, 3f), 0.0001f);
            Assert.AreEqual(0f, ShakeMath.Strength(0f, 2f), 0.0001f);
        }

        [Test]
        public void Strength_ClampsTheTraumaAndTheExponent()
        {
            Assert.AreEqual(1f, ShakeMath.Strength(5f, 2f), 0.0001f);
            Assert.AreEqual(0.5f, ShakeMath.Strength(0.5f, 0.2f), 0.0001f);
        }

        [Test]
        public void Noise_StaysBetweenMinusOneAndOne()
        {
            for (var i = 0; i < 200; i++)
            {
                var value = ShakeMath.Noise(i * 0.137f, 18f, i % 6, 3);
                Assert.GreaterOrEqual(value, -1f);
                Assert.LessOrEqual(value, 1f);
            }
        }

        [Test]
        public void Noise_IsRepeatableAndDiffersBetweenChannels()
        {
            Assert.AreEqual(ShakeMath.Noise(1.3f, 18f, 0, 0), ShakeMath.Noise(1.3f, 18f, 0, 0), 0f);

            var different = false;
            for (var i = 1; i < 20 && !different; i++)
            {
                different = !Mathf.Approximately(ShakeMath.Noise(i * 0.31f, 18f, 0, 0), ShakeMath.Noise(i * 0.31f, 18f, 1, 0));
            }

            Assert.IsTrue(different);
        }

        [Test]
        public void Evaluate_WithoutTraumaIsNotShaking()
        {
            var sample = ShakeMath.Evaluate(0f, 2f, 1f, 18f, Vector3.one, Vector3.one * 10f, 0);

            Assert.AreEqual(Vector3.zero, sample.Position);
            Assert.AreEqual(Vector3.zero, sample.EulerAngles);
        }

        [Test]
        public void Evaluate_NeverExceedsTheMaximums()
        {
            var maxOffset = new Vector3(0.3f, 0.2f, 0.1f);
            var maxAngle = new Vector3(2f, 3f, 4f);

            for (var i = 0; i < 100; i++)
            {
                var sample = ShakeMath.Evaluate(1f, 2f, i * 0.05f, 18f, maxOffset, maxAngle, 7);

                Assert.LessOrEqual(Mathf.Abs(sample.Position.x), maxOffset.x + 0.0001f);
                Assert.LessOrEqual(Mathf.Abs(sample.Position.y), maxOffset.y + 0.0001f);
                Assert.LessOrEqual(Mathf.Abs(sample.Position.z), maxOffset.z + 0.0001f);
                Assert.LessOrEqual(Mathf.Abs(sample.EulerAngles.x), maxAngle.x + 0.0001f);
                Assert.LessOrEqual(Mathf.Abs(sample.EulerAngles.y), maxAngle.y + 0.0001f);
                Assert.LessOrEqual(Mathf.Abs(sample.EulerAngles.z), maxAngle.z + 0.0001f);
            }
        }

        [Test]
        public void Evaluate_ASmallTraumaMovesLessThanABigOne()
        {
            var small = 0f;
            var big = 0f;
            for (var i = 0; i < 100; i++)
            {
                small += ShakeMath.Evaluate(0.2f, 2f, i * 0.05f, 18f, Vector3.one, Vector3.zero, 1).Position.magnitude;
                big += ShakeMath.Evaluate(0.9f, 2f, i * 0.05f, 18f, Vector3.one, Vector3.zero, 1).Position.magnitude;
            }

            Assert.Less(small * 5f, big);
        }
    }

    public sealed class HitStopTimerTests
    {
        [Test]
        public void StartsIdle()
        {
            var timer = new HitStopTimer();

            Assert.IsFalse(timer.IsActive);
            Assert.IsFalse(timer.Tick(1f));
        }

        [Test]
        public void Begin_RunsForTheDurationAndReportsTheEndOnce()
        {
            var timer = new HitStopTimer();
            timer.Begin(0.1f, 0f);

            Assert.IsTrue(timer.IsActive);
            Assert.AreEqual(0f, timer.Scale, 0f);
            Assert.IsFalse(timer.Tick(0.06f));
            Assert.IsTrue(timer.Tick(0.06f));
            Assert.IsFalse(timer.IsActive);
            Assert.IsFalse(timer.Tick(0.06f));
        }

        [Test]
        public void Begin_IgnoresZeroOrNegativeDurations()
        {
            var timer = new HitStopTimer();

            timer.Begin(0f, 0f);
            timer.Begin(-1f, 0f);

            Assert.IsFalse(timer.IsActive);
        }

        [Test]
        public void Begin_WhileActiveKeepsTheLongerTimeAndTheSlowerSpeed()
        {
            var timer = new HitStopTimer();
            timer.Begin(0.1f, 0.5f);
            timer.Tick(0.05f);

            timer.Begin(0.2f, 0.2f);

            Assert.AreEqual(0.2f, timer.Remaining, 0.0001f);
            Assert.AreEqual(0.2f, timer.Scale, 0.0001f);
        }

        [Test]
        public void Begin_WhileActiveNeverShortensIt()
        {
            var timer = new HitStopTimer();
            timer.Begin(0.2f, 0f);

            timer.Begin(0.05f, 0.8f);

            Assert.AreEqual(0.2f, timer.Remaining, 0.0001f);
            Assert.AreEqual(0f, timer.Scale, 0.0001f);
        }

        [Test]
        public void Begin_ClampsTheSpeedBetweenZeroAndOne()
        {
            var timer = new HitStopTimer();
            timer.Begin(0.1f, 3f);

            Assert.AreEqual(1f, timer.Scale, 0f);
        }

        [Test]
        public void Cancel_StopsItWithoutReportingAnEnd()
        {
            var timer = new HitStopTimer();
            timer.Begin(0.1f, 0f);

            timer.Cancel();

            Assert.IsFalse(timer.IsActive);
            Assert.IsFalse(timer.Tick(1f));
        }

        [Test]
        public void ANegativeDeltaDoesNotExtendIt()
        {
            var timer = new HitStopTimer();
            timer.Begin(0.1f, 0f);

            timer.Tick(-5f);

            Assert.AreEqual(0.1f, timer.Remaining, 0.0001f);
        }
    }

    public sealed class GameFeelPresetTests
    {
        [Test]
        public void Configure_ClampsTheValues()
        {
            var preset = ScriptableObject.CreateInstance<GameFeelPreset>();
            try
            {
                preset.Configure(5f, -1f, 3f);

                Assert.AreEqual(1f, preset.Shake, 0f);
                Assert.AreEqual(0f, preset.HitStopDuration, 0f);
                Assert.AreEqual(1f, preset.HitStopTimeScale, 0f);
            }
            finally
            {
                Object.DestroyImmediate(preset);
            }
        }

        [Test]
        public void Play_WithNoPresetOrNoShakerDoesNothing()
        {
            Assert.DoesNotThrow(() => GameFeel.Play(null));
            Assert.DoesNotThrow(() => GameFeel.Shake(0.5f));
        }

        [Test]
        public void TheExamplePresets_HaveUniqueNamesAndSaneValues()
        {
            var names = GameFeelSetup.Examples.Select(example => example.name).ToArray();

            Assert.AreEqual(names.Length, names.Distinct().Count());
            foreach (var example in GameFeelSetup.Examples)
            {
                Assert.GreaterOrEqual(example.shake, 0f);
                Assert.LessOrEqual(example.shake, 1f);
                Assert.LessOrEqual(example.stop, 0.7f);
                Assert.IsTrue(example.shake > 0f || example.stop > 0f, example.name + " does nothing");
            }
        }
    }

    public sealed class GameFeelChecksTests
    {
        [Test]
        public void AGoodShaker_HasNoMessages()
        {
            var report = new StudioInspectorReport();

            GameFeelChecks.EvaluateShaker(report, new Vector3(0.2f, 0.2f, 0.1f), new Vector3(2f, 2f, 3f), 1.5f);

            Assert.AreEqual(0, report.Count);
        }

        [Test]
        public void AShakerThatCannotMove_Warns()
        {
            var report = new StudioInspectorReport();

            GameFeelChecks.EvaluateShaker(report, Vector3.zero, Vector3.zero, 1.5f);

            Assert.IsTrue(report.HasProblems);
        }

        [Test]
        public void ASlowDecay_IsOnlyInformation()
        {
            var report = new StudioInspectorReport();

            GameFeelChecks.EvaluateShaker(report, Vector3.one, Vector3.one, 0.1f);

            Assert.AreEqual(1, report.Count);
            Assert.IsFalse(report.HasProblems);
        }

        [Test]
        public void APresetThatDoesNothing_SaysSo()
        {
            var report = new StudioInspectorReport();

            GameFeelChecks.EvaluatePreset(report, 0f, 0f, 0f);

            Assert.AreEqual(1, report.Count);
        }

        [Test]
        public void ALongHitStop_Warns()
        {
            var report = new StudioInspectorReport();

            GameFeelChecks.EvaluatePreset(report, 0.3f, 0.5f, 0f);

            Assert.IsTrue(report.HasProblems);
        }

        [Test]
        public void AHitStopAtFullSpeed_SaysItHasNoEffect()
        {
            var report = new StudioInspectorReport();

            GameFeelChecks.EvaluatePreset(report, 0.3f, 0.1f, 1f);

            Assert.AreEqual(1, report.Count);
        }
    }
}
