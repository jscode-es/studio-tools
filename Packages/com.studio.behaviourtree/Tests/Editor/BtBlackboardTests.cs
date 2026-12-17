using NUnit.Framework;
using Studio.Runtime.AI.BehaviourTree;
using UnityEngine;

namespace Studio.Editor.Modules.BehaviourTree.Tests
{
    public sealed class BtBlackboardTests
    {
        [Test]
        public void ValuesRoundTrip()
        {
            var blackboard = new Blackboard();
            blackboard.SetBool("alerted", true);
            blackboard.SetInt("ammo", 7);
            blackboard.SetFloat("speed", 2.5f);
            blackboard.SetVector3("home", new Vector3(1f, 2f, 3f));

            Assert.IsTrue(blackboard.GetBool("alerted"));
            Assert.AreEqual(7, blackboard.GetInt("ammo"));
            Assert.AreEqual(2.5f, blackboard.GetFloat("speed"), 0.0001f);
            Assert.AreEqual(new Vector3(1f, 2f, 3f), blackboard.GetVector3("home"));
        }

        [Test]
        public void MissingKeys_GiveTheFallback()
        {
            var blackboard = new Blackboard();

            Assert.IsFalse(blackboard.Has("x"));
            Assert.IsFalse(blackboard.GetBool("x"));
            Assert.IsTrue(blackboard.GetBool("x", true));
            Assert.AreEqual(9, blackboard.GetInt("x", 9));
            Assert.AreEqual(Vector3.up, blackboard.GetVector3("x", Vector3.up));
            Assert.IsNull(blackboard.GetObject<Transform>("x"));
            Assert.IsFalse(blackboard.Has(null));
            Assert.IsFalse(blackboard.Has(string.Empty));
        }

        [Test]
        public void EmptyKeys_AreIgnoredWhenWriting()
        {
            var blackboard = new Blackboard();

            blackboard.SetBool(null, true);
            blackboard.SetBool(string.Empty, true);

            Assert.AreEqual(0, blackboard.Count);
        }

        [Test]
        public void ANullObject_CountsAsEmpty()
        {
            var blackboard = new Blackboard();

            blackboard.SetObject("target", null);

            Assert.IsFalse(blackboard.Has("target"));
        }

        [Test]
        public void TryGetPosition_ReadsVectorsAndSceneObjects()
        {
            var blackboard = new Blackboard();
            var gameObject = new GameObject("BlackboardTest");
            try
            {
                gameObject.transform.position = new Vector3(4f, 5f, 6f);
                blackboard.SetVector3("point", new Vector3(1f, 0f, 1f));
                blackboard.SetObject("transform", gameObject.transform);
                blackboard.SetObject("gameObject", gameObject);

                Assert.IsTrue(blackboard.TryGetPosition("point", out var point));
                Assert.AreEqual(new Vector3(1f, 0f, 1f), point);
                Assert.IsTrue(blackboard.TryGetPosition("transform", out var fromTransform));
                Assert.AreEqual(new Vector3(4f, 5f, 6f), fromTransform);
                Assert.IsTrue(blackboard.TryGetPosition("gameObject", out var fromObject));
                Assert.AreEqual(new Vector3(4f, 5f, 6f), fromObject);
            }
            finally
            {
                Object.DestroyImmediate(gameObject);
            }

            Assert.IsFalse(blackboard.TryGetPosition("transform", out _));
            Assert.IsFalse(blackboard.Has("transform"));
        }

        [Test]
        public void TryGetPosition_FailsForNumbersAndMissingKeys()
        {
            var blackboard = new Blackboard();
            blackboard.SetFloat("speed", 3f);

            Assert.IsFalse(blackboard.TryGetPosition("speed", out _));
            Assert.IsFalse(blackboard.TryGetPosition("nope", out _));
        }

        [Test]
        public void Remove_ForgetsTheKey()
        {
            var blackboard = new Blackboard();
            blackboard.SetBool("a", true);

            Assert.IsTrue(blackboard.Remove("a"));
            Assert.IsFalse(blackboard.Has("a"));
            Assert.IsFalse(blackboard.Remove("a"));
        }

        [Test]
        public void FromEntries_LoadsTheDeclaredValues_AndSkipsUnnamedOnes()
        {
            var entries = new[]
            {
                new BlackboardEntry { Name = "alerted", Type = BlackboardValueType.Bool, BoolValue = true },
                new BlackboardEntry { Name = "ammo", Type = BlackboardValueType.Int, IntValue = 12 },
                new BlackboardEntry { Name = "home", Type = BlackboardValueType.Vector3, VectorValue = Vector3.one },
                new BlackboardEntry { Name = string.Empty, Type = BlackboardValueType.Float, FloatValue = 1f },
                null,
            };

            var blackboard = Blackboard.FromEntries(entries);

            Assert.AreEqual(3, blackboard.Count);
            Assert.IsTrue(blackboard.GetBool("alerted"));
            Assert.AreEqual(12, blackboard.GetInt("ammo"));
            Assert.AreEqual(Vector3.one, blackboard.GetVector3("home"));
        }

        [Test]
        public void FromEntries_AcceptsNull()
        {
            Assert.AreEqual(0, Blackboard.FromEntries(null).Count);
        }

        [Test]
        public void Describe_ShowsTheValue()
        {
            var blackboard = new Blackboard();
            blackboard.SetBool("a", true);
            blackboard.SetInt("b", 4);

            Assert.AreEqual("true", blackboard.Describe("a"));
            Assert.AreEqual("4", blackboard.Describe("b"));
            Assert.AreEqual("(not set)", blackboard.Describe("c"));
        }
    }
}
