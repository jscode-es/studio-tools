using NUnit.Framework;
using UnityEngine;

namespace Studio.Editor.Modules.CharacterSetup.Tests
{
    public sealed class CharacterChecksTests
    {
        [Test]
        public void HumanBones_AllMapped_NoIssues()
        {
            var issues = CharacterChecks.CheckHumanBones(new[] { "Hips", "Spine" }, new[] { "Spine", "Hips", "Head" });

            CollectionAssert.IsEmpty(issues);
        }

        [Test]
        public void HumanBones_Missing_IsOneErrorListingThem()
        {
            var issues = CharacterChecks.CheckHumanBones(new[] { "Hips", "Spine", "Head" }, new[] { "Hips" });

            Assert.AreEqual(1, issues.Count);
            Assert.AreEqual(IssueSeverity.Error, issues[0].Severity);
            StringAssert.Contains("Spine", issues[0].Message);
            StringAssert.Contains("Head", issues[0].Message);
            StringAssert.DoesNotContain("Hips", issues[0].Message);
        }

        [Test]
        public void Height_InsideTheRange_NoIssues()
        {
            CollectionAssert.IsEmpty(CharacterChecks.CheckHeight(1.8f, 1.2f, 2.4f));
        }

        [TestCase(0.02f)]
        [TestCase(100f)]
        public void Height_OutsideTheRange_Warns(float height)
        {
            var issues = CharacterChecks.CheckHeight(height, 1.2f, 2.4f);

            Assert.AreEqual(1, issues.Count);
            Assert.AreEqual(IssueSeverity.Warning, issues[0].Severity);
        }

        [Test]
        public void Height_Zero_SaysItCouldNotBeMeasured()
        {
            var issues = CharacterChecks.CheckHeight(0f, 1.2f, 2.4f);

            Assert.AreEqual(1, issues.Count);
            StringAssert.Contains("measured", issues[0].Message);
        }

        [Test]
        public void ClipLoop_AWalkThatDoesNotLoop_Warns()
        {
            var issues = CharacterChecks.CheckClipLoop("Walk", ClipRole.Walk, false);

            Assert.AreEqual(1, issues.Count);
            StringAssert.Contains("should loop", issues[0].Message);
        }

        [Test]
        public void ClipLoop_ADeathThatLoops_Warns()
        {
            var issues = CharacterChecks.CheckClipLoop("Death", ClipRole.Death, true);

            Assert.AreEqual(1, issues.Count);
            StringAssert.Contains("play once", issues[0].Message);
        }

        [Test]
        public void ClipLoop_CorrectOrUnknownRole_NoIssues()
        {
            CollectionAssert.IsEmpty(CharacterChecks.CheckClipLoop("Run", ClipRole.Run, true));
            CollectionAssert.IsEmpty(CharacterChecks.CheckClipLoop("Jump", ClipRole.Jump, false));
            CollectionAssert.IsEmpty(CharacterChecks.CheckClipLoop("Dance", ClipRole.Other, true));
        }

        [Test]
        public void BodyFit_ScalesTheCapsuleWithTheHeight()
        {
            var body = CharacterBodyFit.Fit(1.8f);

            Assert.AreEqual(1.8f, body.Height, 0.001f);
            Assert.AreEqual(0.36f, body.Radius, 0.001f);
            Assert.AreEqual(0.9f, body.Center.y, 0.001f);
            Assert.AreEqual(0.35f, body.StepHeight, 0.001f);
        }

        [Test]
        public void BodyFit_ASmallCharacterHasASmallerCapsuleAndStep()
        {
            var body = CharacterBodyFit.Fit(0.9f);

            Assert.AreEqual(0.9f, body.Height, 0.001f);
            Assert.Less(body.Radius, 0.36f);
            Assert.Less(body.Radius * 2f, body.Height);
            Assert.AreEqual(0.18f, body.StepHeight, 0.001f);
        }

        [Test]
        public void BodyFit_WithoutAHeight_UsesTheDefault()
        {
            var body = CharacterBodyFit.Fit(0f);

            Assert.AreEqual(CharacterBodyFit.DefaultHeight, body.Height, 0.001f);
        }

        [Test]
        public void BodyFit_AGiantStaysWithinTheRadiusLimit()
        {
            var body = CharacterBodyFit.Fit(10f);

            Assert.AreEqual(0.6f, body.Radius, 0.001f);
        }

        [Test]
        public void ProfileReader_RejectsAssetsThatAreNotAControllerProfile()
        {
            var other = ScriptableObject.CreateInstance<CharacterImportRules>();
            try
            {
                Assert.IsFalse(ControllerProfileReader.TryRead(other, out var walk, out var run, out var crouch));
                Assert.AreEqual(ControllerProfileReader.DefaultWalkSpeed, walk);
                Assert.AreEqual(ControllerProfileReader.DefaultRunSpeed, run);
                Assert.AreEqual(ControllerProfileReader.DefaultCrouchSpeed, crouch);
                Assert.IsFalse(ControllerProfileReader.TryRead(null, out _, out _, out _));
            }
            finally
            {
                Object.DestroyImmediate(other);
            }
        }
    }
}
