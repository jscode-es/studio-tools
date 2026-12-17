using System.Collections.Generic;
using NUnit.Framework;
using Studio.Runtime.Items;

namespace Studio.Editor.Modules.InventorySystem.Tests
{
    public sealed class InventoryModelTests
    {
        private sealed class TestItem : IItemInfo
        {
            public TestItem(string id, float weight, int maxStack, string equipSlot)
            {
                Id = id;
                Weight = weight;
                MaxStack = maxStack;
                EquipSlot = equipSlot;
            }

            public string Id { get; }

            public float Weight { get; }

            public int MaxStack { get; }

            public string EquipSlot { get; }
        }

        private Dictionary<string, IItemInfo> _items;

        [SetUp]
        public void SetUp()
        {
            _items = new Dictionary<string, IItemInfo>
            {
                { "potion", new TestItem("potion", 0.5f, 5, string.Empty) },
                { "arrow", new TestItem("arrow", 0.1f, 20, string.Empty) },
                { "sword", new TestItem("sword", 4f, 1, "Weapon") },
                { "axe", new TestItem("axe", 5f, 1, "Weapon") },
                { "helm", new TestItem("helm", 2f, 1, "Head") },
                { "gem", new TestItem("gem", 0f, 1, string.Empty) },
                { "ring", new TestItem("ring", 0.1f, 1, "Finger") }
            };
        }

        private InventoryModel Make(int slots, float maxWeight = 0f)
        {
            return new InventoryModel(id => _items.TryGetValue(id, out var info) ? info : null, slots, maxWeight, new[] { "Head", "Weapon" });
        }

        [Test]
        public void Add_FillsTheStackAndThenStartsAnother()
        {
            var model = Make(4);

            var added = model.Add("potion", 7);

            Assert.AreEqual(7, added);
            Assert.AreEqual(5, model.Stacks[0].Count);
            Assert.AreEqual(2, model.Stacks[1].Count);
            Assert.AreEqual(7, model.CountOf("potion"));
        }

        [Test]
        public void Add_TopsUpAnExistingStackFirst()
        {
            var model = Make(4);
            model.Add("potion", 3);

            model.Add("potion", 4);

            Assert.AreEqual(5, model.Stacks[0].Count);
            Assert.AreEqual(2, model.Stacks[1].Count);
        }

        [Test]
        public void Add_WithASlotLimit_StopsWhenTheBagIsFull()
        {
            var model = Make(2);

            var added = model.Add("sword", 3);

            Assert.AreEqual(2, added);
            Assert.AreEqual(2, model.CountOf("sword"));
            Assert.IsFalse(model.CanAdd("sword", 1));
        }

        [Test]
        public void Add_WithAWeightLimit_StopsAtTheLimit()
        {
            var model = Make(0, 2f);

            var added = model.Add("arrow", 50);

            Assert.AreEqual(20, added);
            Assert.AreEqual(2f, model.TotalWeight, 0.001f);
        }

        [Test]
        public void Add_ItemsWithNoWeight_IgnoreTheWeightLimit()
        {
            var model = Make(0, 1f);

            Assert.AreEqual(5, model.Add("gem", 5));
        }

        [Test]
        public void Add_AnUnknownItemOrANonPositiveAmount_AddsNothing()
        {
            var model = Make(4);

            Assert.AreEqual(0, model.Add("nothing", 1));
            Assert.AreEqual(0, model.Add("potion", 0));
            Assert.AreEqual(0, model.Add("potion", -3));
        }

        [Test]
        public void Add_RaisesChangedOnceAndOnlyWhenSomethingWasAdded()
        {
            var model = Make(4);
            var raised = 0;
            model.Changed += () => raised++;

            model.Add("potion", 12);
            model.Add("nothing", 1);

            Assert.AreEqual(1, raised);
        }

        [Test]
        public void WithoutASlotLimit_OnlyTheStacksThatExistAreKept()
        {
            var model = Make(0);

            model.Add("potion", 7);
            Assert.AreEqual(2, model.Stacks.Count);

            model.Remove("potion", 7);
            Assert.AreEqual(0, model.Stacks.Count);
        }

        [Test]
        public void Remove_TakesFromTheLastStacksFirst_AndReportsWhatWasTaken()
        {
            var model = Make(4);
            model.Add("potion", 7);

            var removed = model.Remove("potion", 3);

            Assert.AreEqual(3, removed);
            Assert.AreEqual(4, model.Stacks[0].Count);
            Assert.AreEqual(0, model.Stacks[1].Count);
            Assert.AreEqual(4, model.CountOf("potion"));
        }

        [Test]
        public void Remove_MoreThanThereIs_RemovesWhatThereIs()
        {
            var model = Make(4);
            model.Add("potion", 3);

            Assert.AreEqual(3, model.Remove("potion", 10));
            Assert.AreEqual(0, model.CountOf("potion"));
            Assert.IsTrue(model.Stacks[0].IsEmpty);
        }

        [Test]
        public void Equip_MovesTheItemOutOfTheBag()
        {
            var model = Make(4);
            model.Add("sword", 1);

            var equipped = model.Equip("sword", out var reason);

            Assert.IsTrue(equipped, reason);
            Assert.AreEqual("sword", model.GetEquipped("Weapon"));
            Assert.AreEqual(0, model.CountOf("sword"));
            Assert.IsTrue(model.IsEquipped("sword"));
        }

        [Test]
        public void Equip_SwapsTheItemThatWasThere()
        {
            var model = Make(4);
            model.Add("sword", 1);
            model.Add("axe", 1);
            model.Equip("sword", out _);

            var equipped = model.Equip("axe", out var reason);

            Assert.IsTrue(equipped, reason);
            Assert.AreEqual("axe", model.GetEquipped("Weapon"));
            Assert.AreEqual(1, model.CountOf("sword"));
        }

        [Test]
        public void Equip_RefusesWhatCannotBeEquipped()
        {
            var model = Make(4);
            model.Add("potion", 1);

            Assert.IsFalse(model.Equip("potion", out var reason));
            StringAssert.Contains("cannot be equipped", reason);
        }

        [Test]
        public void Equip_RefusesASlotThatTheInventoryDoesNotHave()
        {
            var model = Make(4);
            model.Add("ring", 1);

            Assert.IsFalse(model.Equip("ring", out var reason));
            StringAssert.Contains("Finger", reason);
            Assert.AreEqual(1, model.CountOf("ring"));
        }

        [Test]
        public void Equip_RefusesWhatIsNotInTheBag()
        {
            var model = Make(4);

            Assert.IsFalse(model.Equip("sword", out _));
        }

        [Test]
        public void Equip_IsCaseInsensitiveOnTheSlotName()
        {
            _items["bow"] = new TestItem("bow", 1f, 1, "weapon");
            var model = Make(4);
            model.Add("bow", 1);

            Assert.IsTrue(model.Equip("bow", out _));
            Assert.AreEqual("bow", model.GetEquipped("Weapon"));
        }

        [Test]
        public void Unequip_PutsTheItemBackInTheBag()
        {
            var model = Make(4);
            model.Add("sword", 1);
            model.Equip("sword", out _);

            Assert.IsTrue(model.Unequip("Weapon", out _));
            Assert.AreEqual(1, model.CountOf("sword"));
            Assert.AreEqual(string.Empty, model.GetEquipped("Weapon"));
        }

        [Test]
        public void Unequip_WithNoRoom_KeepsTheItemEquipped()
        {
            var model = Make(1);
            model.Add("sword", 1);
            model.Equip("sword", out _);
            model.Add("potion", 1);

            Assert.IsFalse(model.Unequip("Weapon", out var reason));
            StringAssert.Contains("room", reason);
            Assert.AreEqual("sword", model.GetEquipped("Weapon"));
        }

        [Test]
        public void Unequip_AnEmptySlot_Fails()
        {
            Assert.IsFalse(Make(4).Unequip("Head", out _));
        }

        [Test]
        public void TotalWeight_CountsTheBagAndTheEquipment()
        {
            var model = Make(4);
            model.Add("potion", 2);
            model.Add("sword", 1);
            model.Equip("sword", out _);

            Assert.AreEqual(5f, model.TotalWeight, 0.001f);
        }

        [Test]
        public void Move_ToAnEmptySlot_MovesTheStack()
        {
            var model = Make(4);
            model.Add("potion", 3);

            Assert.IsTrue(model.Move(0, 3));

            Assert.IsTrue(model.Stacks[0].IsEmpty);
            Assert.AreEqual(3, model.Stacks[3].Count);
        }

        [Test]
        public void Move_OntoTheSameItem_MergesUpToTheStackSize()
        {
            var model = Make(4);
            var snapshot = new InventorySnapshot();
            snapshot.Stacks.Add(new StackData { ItemId = "potion", Count = 3 });
            snapshot.Stacks.Add(new StackData { ItemId = "potion", Count = 4 });
            model.Restore(snapshot);

            Assert.IsTrue(model.Move(1, 0));

            Assert.AreEqual(5, model.Stacks[0].Count);
            Assert.AreEqual(2, model.Stacks[1].Count);
        }

        [Test]
        public void Move_OntoADifferentItem_SwapsThem()
        {
            var model = Make(4);
            model.Add("potion", 2);
            model.Add("gem", 1);

            Assert.IsTrue(model.Move(0, 1));

            Assert.AreEqual("gem", model.Stacks[0].ItemId);
            Assert.AreEqual("potion", model.Stacks[1].ItemId);
        }

        [Test]
        public void Move_FromAnEmptySlotOrOutOfRange_Fails()
        {
            var model = Make(4);

            Assert.IsFalse(model.Move(0, 1));
            Assert.IsFalse(model.Move(-1, 1));
            Assert.IsFalse(model.Move(0, 9));
        }

        [Test]
        public void Clear_EmptiesTheBagAndTheEquipment()
        {
            var model = Make(4);
            model.Add("sword", 1);
            model.Add("potion", 3);
            model.Equip("sword", out _);

            model.Clear();

            Assert.AreEqual(0, model.CountOf("potion"));
            Assert.AreEqual(string.Empty, model.GetEquipped("Weapon"));
            Assert.AreEqual(0f, model.TotalWeight, 0.001f);
        }

        [Test]
        public void Snapshot_RestoresTheSameInventory_KeepingSlotPositions()
        {
            var model = Make(5);
            model.Add("potion", 3);
            model.Add("gem", 1);
            model.Move(1, 4);
            model.Add("sword", 1);
            model.Equip("sword", out _);

            var snapshot = model.ToSnapshot();
            var copy = Make(5);
            var lost = copy.Restore(snapshot);

            Assert.AreEqual(0, lost);
            Assert.AreEqual("potion", copy.Stacks[0].ItemId);
            Assert.AreEqual(3, copy.Stacks[0].Count);
            Assert.AreEqual("gem", copy.Stacks[4].ItemId);
            Assert.AreEqual("sword", copy.GetEquipped("Weapon"));
        }

        [Test]
        public void Snapshot_SurvivesTheJsonRoundTrip()
        {
            var model = Make(0);
            model.Add("potion", 7);
            model.Add("sword", 1);
            model.Equip("sword", out _);

            var json = UnityEngine.JsonUtility.ToJson(model.ToSnapshot());
            var copy = Make(0);
            copy.Restore(UnityEngine.JsonUtility.FromJson<InventorySnapshot>(json));

            Assert.AreEqual(7, copy.CountOf("potion"));
            Assert.AreEqual("sword", copy.GetEquipped("Weapon"));
        }

        [Test]
        public void Restore_DropsItemsThatNoLongerExist_AndSaysHowMany()
        {
            var snapshot = new InventorySnapshot();
            snapshot.Stacks.Add(new StackData { ItemId = "potion", Count = 2 });
            snapshot.Stacks.Add(new StackData { ItemId = "removed_item", Count = 4 });
            snapshot.Equipped.Add(new EquippedData { Slot = "Weapon", ItemId = "gone_sword" });
            var model = Make(4);

            var lost = model.Restore(snapshot);

            Assert.AreEqual(5, lost);
            Assert.AreEqual(2, model.CountOf("potion"));
        }

        [Test]
        public void Restore_WithASmallerBag_DropsWhatDoesNotFit()
        {
            var big = Make(6);
            big.Add("sword", 1);
            big.Add("axe", 1);
            big.Add("helm", 1);
            var snapshot = big.ToSnapshot();
            var small = Make(2);

            var lost = small.Restore(snapshot);

            Assert.AreEqual(1, lost);
        }

        [Test]
        public void Restore_Null_EmptiesTheInventory()
        {
            var model = Make(4);
            model.Add("potion", 2);

            Assert.AreEqual(0, model.Restore(null));
            Assert.AreEqual(0, model.CountOf("potion"));
        }
    }
}
