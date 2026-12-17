using System.Collections.Generic;
using NUnit.Framework;
using Studio.Runtime.Save;
using UnityEngine;

namespace Studio.Editor.Modules.SaveSystem.Tests
{
    public sealed class SaveableObjectTests
    {
        private readonly List<GameObject> _created = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (var gameObject in _created)
            {
                if (gameObject != null)
                {
                    Object.DestroyImmediate(gameObject);
                }
            }

            _created.Clear();
        }

        private GameObject Create(string name, string id, bool withTransform = false)
        {
            var gameObject = new GameObject(name);
            _created.Add(gameObject);
            var saveable = gameObject.AddComponent<Saveable>();
            saveable.AssignId(id);
            if (withTransform)
            {
                gameObject.AddComponent<SaveableTransform>();
            }

            return gameObject;
        }

        [Test]
        public void CaptureThenRestore_PutsTheTransformBack()
        {
            var gameObject = Create("Crate", "crate", withTransform: true);
            gameObject.transform.position = new Vector3(1f, 2f, 3f);
            gameObject.transform.localScale = new Vector3(2f, 2f, 2f);
            var saveable = gameObject.GetComponent<Saveable>();
            var problems = new List<string>();

            var entity = saveable.Capture(problems);
            gameObject.transform.position = Vector3.zero;
            gameObject.transform.localScale = Vector3.one;
            saveable.Restore(entity, problems);

            Assert.AreEqual(0, problems.Count);
            Assert.AreEqual("crate", entity.Id);
            Assert.AreEqual(1, entity.States.Count);
            Assert.AreEqual("transform", entity.States[0].Key);
            Assert.AreEqual(new Vector3(1f, 2f, 3f), gameObject.transform.position);
            Assert.AreEqual(new Vector3(2f, 2f, 2f), gameObject.transform.localScale);
        }

        [Test]
        public void Restore_BringsBackTheActiveState()
        {
            var gameObject = Create("Door", "door");
            var saveable = gameObject.GetComponent<Saveable>();
            var problems = new List<string>();

            gameObject.SetActive(false);
            var entity = saveable.Capture(problems);
            gameObject.SetActive(true);
            saveable.Restore(entity, problems);

            Assert.IsFalse(entity.Active);
            Assert.IsFalse(gameObject.activeSelf);
        }

        [Test]
        public void Restore_ReportsSavedDataWithNoComponentToTakeIt()
        {
            var gameObject = Create("Crate", "crate");
            var saveable = gameObject.GetComponent<Saveable>();
            var entity = new SaveEntity { Id = "crate" };
            entity.States.Add(new SaveBlock { Key = "inventory", Json = "{}" });
            var problems = new List<string>();

            saveable.Restore(entity, problems);

            Assert.AreEqual(1, problems.Count);
            StringAssert.Contains("inventory", problems[0]);
        }

        [Test]
        public void SceneEntityProvider_CapturesObjectsWithAUniqueIdAndReportsTheRest()
        {
            Create("Good", "unique-good");
            Create("NoId", string.Empty);
            Create("Twin A", "unique-twin");
            Create("Twin B", "unique-twin");
            var problems = new List<string>();

            var entities = new SceneEntityProvider().Capture(problems);

            var ids = entities.ConvertAll(entity => entity.Id);
            CollectionAssert.Contains(ids, "unique-good");
            Assert.AreEqual(1, ids.FindAll(id => id == "unique-twin").Count);
            Assert.GreaterOrEqual(problems.Count, 2);
        }

        [Test]
        public void SceneEntityProvider_RestoreReportsMissingObjects()
        {
            var gameObject = Create("Crate", "unique-crate", withTransform: true);
            gameObject.transform.position = new Vector3(4f, 5f, 6f);
            var provider = new SceneEntityProvider();
            var entities = provider.Capture(new List<string>());
            entities.Add(new SaveEntity { Id = "unique-ghost" });
            gameObject.transform.position = Vector3.zero;

            var report = provider.Restore(entities);

            CollectionAssert.Contains(report.MissingIds, "unique-ghost");
            Assert.AreEqual(new Vector3(4f, 5f, 6f), gameObject.transform.position);
            Assert.AreEqual(0, report.Problems.Count);
        }
    }
}
