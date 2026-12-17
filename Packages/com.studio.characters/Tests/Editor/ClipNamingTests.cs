using NUnit.Framework;

namespace Studio.Editor.Modules.CharacterSetup.Tests
{
    public sealed class ClipNamingTests
    {
        [TestCase("Idle", "Idle")]
        [TestCase("Idle_01", "Idle")]
        [TestCase("idle01", "Idle")]
        [TestCase("Walk_Forward", "Walk")]
        [TestCase("WalkForward", "Walk")]
        [TestCase("Hero@Run", "Run")]
        [TestCase("Armature|Jump", "Jump")]
        [TestCase("Jogging", "Run")]
        [TestCase("Sprint", "Run")]
        [TestCase("Crouch", "CrouchIdle")]
        [TestCase("Crouch_Idle", "CrouchIdle")]
        [TestCase("CrouchedWalk", "CrouchWalk")]
        [TestCase("Sneak Walking", "CrouchWalk")]
        [TestCase("Falling_Loop", "Fall")]
        [TestCase("Landing", "Land")]
        [TestCase("Punch_Left", "Attack")]
        [TestCase("Take_Damage", "Hit")]
        [TestCase("Death_Backward", "Death")]
        [TestCase("Door_Open", "Interact")]
        [TestCase("Dance", "Other")]
        [TestCase("", "Other")]
        public void Detect_FindsTheRoleFromTheWordsInTheName(string clipName, string expectedRole)
        {
            Assert.AreEqual(expectedRole, ClipRoleDetector.Detect(clipName).ToString());
        }

        [Test]
        public void Split_SeparatesWordsCamelCaseDigitsAndSymbols()
        {
            CollectionAssert.AreEqual(new[] { "Walk", "Forward", "02" }, NameTokens.Split("WalkForward_02"));
            CollectionAssert.AreEqual(new[] { "walk", "forward", "02" }, NameTokens.Split("walk forward 02"));
            CollectionAssert.AreEqual(new[] { "XML", "File" }, NameTokens.Split("XMLFile"));
            CollectionAssert.IsEmpty(NameTokens.Split("___"));
            CollectionAssert.IsEmpty(NameTokens.Split(null));
        }

        [TestCase("walk forward", "Hero.fbx", "Walk_Forward")]
        [TestCase("Idle01", "Hero.fbx", "Idle_01")]
        [TestCase("WALK", "Hero.fbx", "Walk")]
        [TestCase("Hero@Run", "Hero.fbx", "Run")]
        [TestCase("Armature|Jump Start", "Hero.fbx", "Jump_Start")]
        public void Clean_FollowsTheStudioConvention(string clipName, string fileName, string expected)
        {
            Assert.AreEqual(expected, ClipNamer.Clean(clipName, fileName));
        }

        [TestCase("mixamo.com", "Walking.fbx", "Walking")]
        [TestCase("Take 001", "Hero@Idle.fbx", "Idle")]
        [TestCase("take001", "Run_Fast.fbx", "Run_Fast")]
        [TestCase("", "Jump.fbx", "Jump")]
        [TestCase("Default Take", "Land.fbx", "Land")]
        [TestCase("Armature|mixamo.com", "Sprint.fbx", "Sprint")]
        public void Clean_UsesTheFileNameWhenTheClipNameSaysNothing(string clipName, string fileName, string expected)
        {
            Assert.AreEqual(expected, ClipNamer.Clean(clipName, fileName));
        }

        [Test]
        public void Clean_NeverReturnsAnEmptyName()
        {
            Assert.AreEqual("Clip", ClipNamer.Clean("", ""));
            Assert.AreEqual("Clip", ClipNamer.Clean("___", "---.fbx"));
        }

        [Test]
        public void MakeUnique_NumbersTheRepeats()
        {
            var result = ClipNamer.MakeUnique(new[] { "Idle", "Walk", "Idle", "Idle" });

            CollectionAssert.AreEqual(new[] { "Idle", "Walk", "Idle_2", "Idle_3" }, result);
        }

        [Test]
        public void MakeUnique_IgnoresCase()
        {
            var result = ClipNamer.MakeUnique(new[] { "Idle", "idle" });

            CollectionAssert.AreEqual(new[] { "Idle", "idle_2" }, result);
        }

        [Test]
        public void ExpectedLoop_LocomotionLoopsAndActionsDoNot()
        {
            Assert.IsTrue(ClipRoles.ExpectedLoop(ClipRole.Idle).Value);
            Assert.IsTrue(ClipRoles.ExpectedLoop(ClipRole.Run).Value);
            Assert.IsTrue(ClipRoles.ExpectedLoop(ClipRole.Fall).Value);
            Assert.IsFalse(ClipRoles.ExpectedLoop(ClipRole.Jump).Value);
            Assert.IsFalse(ClipRoles.ExpectedLoop(ClipRole.Death).Value);
            Assert.IsNull(ClipRoles.ExpectedLoop(ClipRole.Other));
        }

        [Test]
        public void IsAction_OnlyForTheTriggerRoles()
        {
            Assert.IsTrue(ClipRoles.IsAction(ClipRole.Attack));
            Assert.IsTrue(ClipRoles.IsAction(ClipRole.Interact));
            Assert.IsFalse(ClipRoles.IsAction(ClipRole.Idle));
            Assert.IsFalse(ClipRoles.IsAction(ClipRole.Jump));
        }
    }
}
