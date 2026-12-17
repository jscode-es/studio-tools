using System.Collections.Generic;
using NUnit.Framework;
using Studio.Runtime.Items;
using UnityEngine;

namespace Studio.Editor.Modules.InventorySystem.Tests
{
    public sealed class ItemIdRulesTests
    {
        [TestCase("iron_sword", true)]
        [TestCase("potion-2", true)]
        [TestCase("a", true)]
        [TestCase("", false)]
        [TestCase(null, false)]
        [TestCase("Iron_Sword", false)]
        [TestCase("iron sword", false)]
        [TestCase("espada\u00F1a", false)]
        public void IsValid_FollowsTheRules(string id, bool expected)
        {
            Assert.AreEqual(expected, ItemIdRules.IsValid(id));
        }

        [TestCase("Iron Sword", "iron_sword")]
        [TestCase("  Health Potion  ", "health_potion")]
        [TestCase("Sword +2 (rare)", "sword_2_rare")]
        [TestCase("---", "")]
        [TestCase(null, "")]
        public void FromName_MakesAValidId(string name, string expected)
        {
            var id = ItemIdRules.FromName(name);

            Assert.AreEqual(expected, id);
            Assert.IsTrue(id.Length == 0 || ItemIdRules.IsValid(id));
        }

        [Test]
        public void Normalise_TrimsAndLowercases()
        {
            Assert.AreEqual("iron_sword", ItemIdRules.Normalise("  Iron_Sword "));
            Assert.AreEqual(string.Empty, ItemIdRules.Normalise(null));
        }
    }

    public sealed class ItemFactoryTests
    {
        [Test]
        public void UniqueId_UsesTheNameWhenFree()
        {
            Assert.AreEqual("iron_sword", ItemFactory.UniqueId("Iron Sword", new string[0]));
        }

        [Test]
        public void UniqueId_NumbersTheRepeatedOnes()
        {
            var used = new[] { "iron_sword", "iron_sword_2" };

            Assert.AreEqual("iron_sword_3", ItemFactory.UniqueId("Iron Sword", used));
        }

        [Test]
        public void UniqueId_IgnoresCaseWhenComparing()
        {
            Assert.AreEqual("potion_2", ItemFactory.UniqueId("Potion", new[] { "POTION" }));
        }

        [Test]
        public void UniqueId_FallsBackToItemForAnUnusableName()
        {
            Assert.AreEqual("item", ItemFactory.UniqueId("???", new string[0]));
        }
    }

    public sealed class ItemDatabaseTests
    {
        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            for (var i = 0; i < _created.Count; i++)
            {
                if (_created[i] != null)
                {
                    Object.DestroyImmediate(_created[i]);
                }
            }

            _created.Clear();
        }

        private ItemDefinition MakeItem(string id, string displayName = "Item", float weight = 1f, int maxStack = 1, string equipSlot = "")
        {
            var item = ScriptableObject.CreateInstance<ItemDefinition>();
            item.Configure(id, displayName, weight, maxStack, equipSlot);
            _created.Add(item);
            return item;
        }

        private ItemDatabase MakeDatabase(params ItemDefinition[] items)
        {
            var database = ScriptableObject.CreateInstance<ItemDatabase>();
            _created.Add(database);
            foreach (var item in items)
            {
                database.Add(item);
            }

            return database;
        }

        [Test]
        public void TryGet_FindsAnItemById()
        {
            var sword = MakeItem("sword");
            var database = MakeDatabase(sword, MakeItem("axe"));

            Assert.AreSame(sword, database.TryGet("sword"));
            Assert.IsNull(database.TryGet("nothing"));
            Assert.IsNull(database.TryGet(string.Empty));
        }

        [Test]
        public void Add_IgnoresTheSameItemTwice_AndNull()
        {
            var sword = MakeItem("sword");
            var database = MakeDatabase(sword);

            Assert.IsFalse(database.Add(sword));
            Assert.IsFalse(database.Add(null));
            Assert.AreEqual(1, database.Count);
        }

        [Test]
        public void TryGet_SeesItemsAddedAfterTheFirstLookup()
        {
            var database = MakeDatabase(MakeItem("sword"));
            Assert.IsNull(database.TryGet("axe"));

            database.Add(MakeItem("axe"));

            Assert.IsNotNull(database.TryGet("axe"));
        }

        [Test]
        public void Definition_ClampsItsValues()
        {
            var item = MakeItem("rock", "Rock", -3f, 0, null);

            Assert.AreEqual(0f, item.Weight);
            Assert.AreEqual(1, item.MaxStack);
            Assert.IsFalse(item.Stackable);
            Assert.IsFalse(item.Equippable);
        }

        [Test]
        public void DisplayName_FallsBackToTheId()
        {
            Assert.AreEqual("rock", MakeItem("rock", string.Empty).DisplayName);
        }

        [Test]
        public void Checks_ReportsEmptyInvalidAndRepeatedIds()
        {
            var empty = MakeItem(string.Empty, "Empty");
            var invalid = MakeItem("Bad Id", "Invalid");
            var first = MakeItem("same", "First");
            var second = MakeItem("same", "Second");

            var issues = ItemChecks.Evaluate(new[] { empty, invalid, first, second });

            Assert.IsTrue(issues[empty].Exists(issue => issue.Severity == ItemIssueSeverity.Error));
            Assert.IsTrue(issues[invalid].Exists(issue => issue.Severity == ItemIssueSeverity.Error));
            Assert.IsTrue(issues[first].Exists(issue => issue.Message.Contains("also used")));
            Assert.IsTrue(issues[second].Exists(issue => issue.Message.Contains("also used")));
        }

        [Test]
        public void Checks_ReportsMissingNamesAndIcons()
        {
            var item = MakeItem("rock", string.Empty);

            var issues = ItemChecks.Evaluate(new[] { item });

            Assert.IsTrue(issues[item].Exists(issue => issue.Message.Contains("display name")));
            Assert.IsTrue(issues[item].Exists(issue => issue.Message.Contains("icon")));
            Assert.IsTrue(ItemChecks.HasProblems(issues[item]));
        }

        [Test]
        public void Checks_WarnsAboutEquipmentThatStacks()
        {
            var item = MakeItem("ring", "Ring", 0.1f, 5, "Finger");

            var issues = ItemChecks.Evaluate(new[] { item });

            Assert.IsTrue(issues[item].Exists(issue => issue.Message.Contains("stacks")));
        }

        [Test]
        public void Checks_SkipsEmptyEntries_AndCountsThem()
        {
            var item = MakeItem("rock", "Rock");
            var list = new List<ItemDefinition> { null, item, null };

            var issues = ItemChecks.Evaluate(list);

            Assert.AreEqual(2, ItemChecks.CountMissing(list));
            Assert.IsTrue(issues.ContainsKey(item));
            Assert.AreEqual(1, issues.Count);
        }

        [Test]
        public void Worst_ReturnsTheMostSevere()
        {
            var issues = new List<ItemIssue>
            {
                new ItemIssue(ItemIssueSeverity.Info, "a"),
                new ItemIssue(ItemIssueSeverity.Error, "b"),
                new ItemIssue(ItemIssueSeverity.Warning, "c")
            };

            Assert.AreEqual(ItemIssueSeverity.Error, ItemChecks.Worst(issues));
        }
    }

    public sealed class InventoryComponentTests
    {
        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            for (var i = _created.Count - 1; i >= 0; i--)
            {
                if (_created[i] != null)
                {
                    Object.DestroyImmediate(_created[i]);
                }
            }

            _created.Clear();
        }

        private ItemDefinition MakeItem(string id, float weight, int maxStack, string equipSlot = "")
        {
            var item = ScriptableObject.CreateInstance<ItemDefinition>();
            item.Configure(id, id, weight, maxStack, equipSlot);
            _created.Add(item);
            return item;
        }

        private Inventory MakeInventory(ItemDatabase database, int slots, params Inventory.StartingItem[] starting)
        {
            var go = new GameObject("Inventory");
            go.SetActive(false);
            _created.Add(go);
            var inventory = go.AddComponent<Inventory>();
            var serialized = new UnityEditor.SerializedObject(inventory);
            serialized.FindProperty("_database").objectReferenceValue = database;
            serialized.FindProperty("_slotCount").intValue = slots;
            var list = serialized.FindProperty("_startingItems");
            list.arraySize = starting.Length;
            for (var i = 0; i < starting.Length; i++)
            {
                var element = list.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("Item").objectReferenceValue = starting[i].Item;
                element.FindPropertyRelative("Count").intValue = starting[i].Count;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            return inventory;
        }

        private ItemDatabase MakeDatabase(params ItemDefinition[] items)
        {
            var database = ScriptableObject.CreateInstance<ItemDatabase>();
            _created.Add(database);
            foreach (var item in items)
            {
                database.Add(item);
            }

            return database;
        }

        [Test]
        public void Add_ByDefinition_PutsItInTheBag()
        {
            var potion = MakeItem("potion", 0.5f, 5);
            var inventory = MakeInventory(MakeDatabase(potion), 4);

            var added = inventory.Add(potion, 7);

            Assert.AreEqual(7, added);
            Assert.AreEqual(7, inventory.CountOf(potion));
            Assert.IsTrue(inventory.Has(potion, 7));
        }

        [Test]
        public void Add_ById_NeedsTheItemInTheDatabase()
        {
            var potion = MakeItem("potion", 0.5f, 5);
            var inventory = MakeInventory(MakeDatabase(potion), 4);

            Assert.AreEqual(2, inventory.Add("potion", 2));
            Assert.AreEqual(0, inventory.Add("unknown", 2));
        }

        [Test]
        public void Add_AnItemOutsideTheDatabase_StillWorksByDefinition()
        {
            var gem = MakeItem("gem", 0f, 1);
            var inventory = MakeInventory(MakeDatabase(), 4);

            Assert.AreEqual(1, inventory.Add(gem, 1));
            Assert.AreEqual(1, inventory.CountOf(gem));
        }

        [Test]
        public void StartingItems_AreInTheBagFromTheStart()
        {
            var potion = MakeItem("potion", 0.5f, 5);
            var inventory = MakeInventory(MakeDatabase(potion), 4, new Inventory.StartingItem { Item = potion, Count = 3 });

            Assert.AreEqual(3, inventory.CountOf(potion));
        }

        [Test]
        public void CanAdd_RespectsTheSlotLimit()
        {
            var sword = MakeItem("sword", 4f, 1);
            var inventory = MakeInventory(MakeDatabase(sword), 1);

            Assert.IsTrue(inventory.CanAdd(sword, 1));
            inventory.Add(sword, 1);
            Assert.IsFalse(inventory.CanAdd(sword, 1));
        }

        [Test]
        public void Equip_ThroughTheComponent_Works()
        {
            var sword = MakeItem("sword", 4f, 1, "Weapon");
            var inventory = MakeInventory(MakeDatabase(sword), 4);
            inventory.Add(sword, 1);

            Assert.IsTrue(inventory.Equip(sword, out var reason), reason);
            Assert.AreEqual("sword", inventory.Model.GetEquipped("Weapon"));
        }

        [Test]
        public void Changed_IsRaisedWhenTheContentsChange()
        {
            var potion = MakeItem("potion", 0.5f, 5);
            var inventory = MakeInventory(MakeDatabase(potion), 4);
            var raised = 0;
            inventory.Changed += () => raised++;

            inventory.Add(potion, 2);
            inventory.Remove(potion, 1);

            Assert.AreEqual(2, raised);
        }

        [Test]
        public void Restore_ThroughTheComponent_ReturnsWhatWasLost()
        {
            var potion = MakeItem("potion", 0.5f, 5);
            var inventory = MakeInventory(MakeDatabase(potion), 4);
            var snapshot = new InventorySnapshot();
            snapshot.Stacks.Add(new StackData { ItemId = "potion", Count = 2 });
            snapshot.Stacks.Add(new StackData { ItemId = "deleted", Count = 3 });

            var lost = inventory.Restore(snapshot);

            Assert.AreEqual(3, lost);
            Assert.AreEqual(2, inventory.CountOf(potion));
        }
    }
}
