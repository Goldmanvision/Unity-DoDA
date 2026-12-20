using System.Collections.Generic;
using DoDA.Data;
using NUnit.Framework;

namespace DoDA.Gameplay.Tests
{
    /// <summary>EditMode tests for Loadout: slot keys, wearing and unequipping items, the capacity of worn items, previews, cloning and the total weight.</summary>
    public class LoadoutTests
    {
        private static ItemDefinition Make(string id, string cellText, string wornCategory, string beltSub, int capacity, bool canRotate = true)
        {
            List<ItemCell> list = new List<ItemCell>();
            foreach (string token in cellText.Split(';'))
            {
                string[] parts = token.Split(',');
                list.Add(new ItemCell(int.Parse(parts[0]), int.Parse(parts[1])));
            }

            ItemCell[] cells = list.ToArray();
            return new ItemDefinition(id, id, string.Empty, cells, ItemShape.Width(cells), ItemShape.Height(cells),
                canRotate, 1, wornCategory, beltSub, capacity, new ItemSlot[0], null, 0);
        }

        private static ItemDefinition Jacket(string id = "JACKET", int capacity = 6)
        {
            return Make(id, "0,0;1,0;0,1;1,1", "CLOTHING", null, capacity);
        }

        private static ItemDefinition Single(string id)
        {
            return Make(id, "0,0", null, null, 0);
        }

        [Test]
        public void SlotKey_UsesTheWornCategoryThenTheBeltSubcategory()
        {
            Assert.AreEqual("CLOTHING", Loadout.SlotKeyOf(Jacket()));
            Assert.AreEqual("BELT:POUCH", Loadout.SlotKeyOf(Make("POUCH", "0,0;1,0", null, "POUCH", 4)));
            Assert.AreEqual("BELT", Loadout.SlotKeyOf(Make("BELT", "0,0;1,0;2,0", "BELT", null, 2)));
            Assert.IsNull(Loadout.SlotKeyOf(Single("BANDAGE")));
        }

        [Test]
        public void Wear_TakesTheItemOutOfTheGridAndAddsItsCapacity()
        {
            Loadout lo = new Loadout(4);
            lo.Grid.Add(Jacket(), 1);
            LoadoutResult r = lo.Wear(lo.Grid.Entries[0]);
            Assert.IsTrue(r.Ok);
            Assert.AreEqual(0, r.Dropped.Count);
            Assert.AreEqual(0, lo.Grid.Entries.Count);
            Assert.AreEqual(10, lo.Grid.Capacity);
            Assert.AreEqual(10, lo.TotalCapacity);
            Assert.AreEqual("JACKET", lo.WornIn("CLOTHING").Id);
        }

        [Test]
        public void Wear_RefusesAnItemThatCannotBeWorn()
        {
            Loadout lo = new Loadout(4);
            lo.Grid.Add(Single("BANDAGE"), 1);
            LoadoutResult r = lo.Wear(lo.Grid.Entries[0]);
            Assert.IsFalse(r.Ok);
            Assert.AreEqual(1, lo.Grid.Entries.Count);
            Assert.AreEqual(4, lo.Grid.Capacity);
        }

        [Test]
        public void Unequip_PutsTheItemBackAndRemovesTheCapacity()
        {
            Loadout lo = new Loadout(4);
            lo.Grid.Add(Jacket(), 1);
            lo.Wear(lo.Grid.Entries[0]);
            LoadoutResult r = lo.Unequip("CLOTHING");
            Assert.IsTrue(r.Ok);
            Assert.AreEqual(0, r.Dropped.Count);
            Assert.IsNull(lo.WornIn("CLOTHING"));
            Assert.AreEqual(4, lo.Grid.Capacity);
            Assert.AreEqual(1, lo.Grid.Entries.Count);
            Assert.AreEqual("JACKET", lo.Grid.Entries[0].Item.Id);
        }

        [Test]
        public void Unequip_ReportsTheItemsThatNoLongerFitAndKeepsTheBigOnes()
        {
            Loadout lo = new Loadout(4);
            lo.Grid.Add(Jacket(), 1);
            lo.Wear(lo.Grid.Entries[0]);
            for (int i = 0; i < 6; i++)
            {
                Assert.AreEqual(0, lo.Grid.Add(Single("ITEM_" + i), 1));
            }

            LoadoutResult preview = lo.PreviewUnequip("CLOTHING");
            Assert.AreEqual(6, preview.Dropped.Count);
            Assert.AreEqual(6, lo.Grid.Entries.Count);
            Assert.AreEqual("JACKET", lo.WornIn("CLOTHING").Id);

            LoadoutResult r = lo.Unequip("CLOTHING");
            Assert.AreEqual(6, r.Dropped.Count);
            Assert.AreEqual(1, lo.Grid.Entries.Count);
            Assert.AreEqual("JACKET", lo.Grid.Entries[0].Item.Id);
            Assert.AreEqual(4, lo.Grid.Capacity);
        }

        [Test]
        public void Wear_IntoAnOccupiedSlotSwapsTheOldItemBackIntoTheGrid()
        {
            Loadout lo = new Loadout(6);
            ItemDefinition a = Jacket("JACKET_A", 6);
            ItemDefinition b = Make("JACKET_B", "0,0", "CLOTHING", null, 2);
            lo.Grid.Add(a, 1);
            lo.Grid.Add(b, 1);
            InventoryEntry entryA = lo.Grid.Entries[0];
            InventoryEntry entryB = lo.Grid.Entries[1];
            Assert.IsTrue(lo.Wear(entryA).Ok);
            Assert.AreEqual(12, lo.TotalCapacity);
            LoadoutResult r = lo.Wear(lo.Grid.Entries[0]);
            Assert.IsTrue(r.Ok);
            Assert.AreEqual(0, r.Dropped.Count);
            Assert.AreEqual("JACKET_B", lo.WornIn("CLOTHING").Id);
            Assert.AreEqual(8, lo.TotalCapacity);
            Assert.AreEqual(1, lo.Grid.Entries.Count);
            Assert.AreEqual("JACKET_A", lo.Grid.Entries[0].Item.Id);
        }

        [Test]
        public void Preview_DoesNotChangeTheLoadout()
        {
            Loadout lo = new Loadout(4);
            lo.Grid.Add(Jacket(), 1);
            LoadoutResult r = lo.PreviewWear(lo.Grid.Entries[0]);
            Assert.IsTrue(r.Ok);
            Assert.AreEqual(1, lo.Grid.Entries.Count);
            Assert.IsNull(lo.WornIn("CLOTHING"));
            Assert.AreEqual(4, lo.Grid.Capacity);
        }

        [Test]
        public void SetBaseCapacity_ReportsWhatDoesNotFit()
        {
            Loadout lo = new Loadout(4);
            for (int i = 0; i < 4; i++)
            {
                lo.Grid.Add(Single("ITEM_" + i), 1);
            }

            LoadoutResult preview = lo.PreviewBaseCapacity(2);
            Assert.AreEqual(2, preview.Dropped.Count);
            Assert.AreEqual(4, lo.Grid.Entries.Count);
            LoadoutResult r = lo.SetBaseCapacity(2);
            Assert.AreEqual(2, r.Dropped.Count);
            Assert.AreEqual(2, lo.Grid.Entries.Count);
            Assert.AreEqual(2, lo.Grid.Capacity);
        }

        [Test]
        public void Wear_KeepsTheLayoutWhenEveryEntryStillFits()
        {
            Loadout lo = new Loadout(4);
            InventoryEntry placed;
            Assert.IsTrue(lo.Grid.TryPlace(Single("ITEM"), 1, 0, 0, 0, out placed));
            lo.Grid.Add(Make("BELT", "0,0", "BELT", null, 2), 1);
            InventoryEntry belt = lo.Grid.Entries[1];
            Assert.IsTrue(lo.Wear(belt).Ok);
            Assert.AreEqual(6, lo.Grid.Capacity);
            Assert.AreEqual(1, lo.Grid.Entries.Count);
            Assert.AreEqual(0, lo.Grid.Entries[0].X);
            Assert.AreEqual(0, lo.Grid.Entries[0].Y);
        }

        [Test]
        public void Clone_IsIndependentOfTheOriginal()
        {
            Loadout lo = new Loadout(4);
            lo.Grid.Add(Jacket(), 1);
            Loadout copy = lo.Clone();
            copy.Wear(copy.Grid.Entries[0]);
            Assert.AreEqual(1, lo.Grid.Entries.Count);
            Assert.IsNull(lo.WornIn("CLOTHING"));
            Assert.AreEqual("JACKET", copy.WornIn("CLOTHING").Id);
        }

        [Test]
        public void TotalWeightKg_SumsGridAndWornItems()
        {
            ItemCell[] one = new ItemCell[] { new ItemCell(0, 0) };
            ItemDefinition jacket = new ItemDefinition("W_JACKET", "W_JACKET", string.Empty, one, 1, 1, false, 1, "CLOTHING", null, 4, new ItemSlot[0], null, 0, 1.5f);
            ItemDefinition pill = new ItemDefinition("W_PILL", "W_PILL", string.Empty, one, 1, 1, false, 5, null, null, 0, new ItemSlot[0], null, 0, 0.25f);
            Loadout loadout = new Loadout(4);
            loadout.Grid.Add(pill, 3);
            Assert.AreEqual(0.75f, loadout.TotalWeightKg, 0.0001f);
            loadout.Grid.Add(jacket, 1);
            InventoryEntry entry = null;
            foreach (InventoryEntry e in loadout.Grid.Entries)
            {
                if (e.Item.Id == "W_JACKET")
                {
                    entry = e;
                }
            }

            Assert.IsNotNull(entry);
            LoadoutResult r = loadout.Wear(entry);
            Assert.IsTrue(r.Ok, r.Message);
            Assert.AreEqual(2.25f, loadout.TotalWeightKg, 0.0001f);
        }
    }
}