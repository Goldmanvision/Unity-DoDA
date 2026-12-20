using System;
using System.Collections.Generic;
using System.Linq;
using DoDA.Data;
using NUnit.Framework;

namespace DoDA.Gameplay.Tests
{
    /// <summary>EditMode tests for Inventory: rotating shapes, add, place, move, rotate, remove, auto stack, auto sort and set capacity.</summary>
    public class InventoryTests
    {
        private static ItemCell[] ParseCells(string text)
        {
            List<ItemCell> cells = new List<ItemCell>();
            foreach (string token in text.Split(';'))
            {
                string[] parts = token.Split(',');
                cells.Add(new ItemCell(int.Parse(parts[0]), int.Parse(parts[1])));
            }

            return cells.ToArray();
        }

        private static ItemDefinition Make(string id, string cells, bool canRotate = true, int stackLimit = 1)
        {
            ItemCell[] parsed = ParseCells(cells);
            return new ItemDefinition(id, id, string.Empty, parsed, ItemShape.Width(parsed), ItemShape.Height(parsed),
                canRotate, stackLimit, null, null, 0, new ItemSlot[0], null, 0);
        }

        private static string Flatten(ItemCell[] cells)
        {
            return string.Join(";", cells.Select(c => c.X + "," + c.Y).ToArray());
        }

        private static string Layout(Inventory inv)
        {
            return string.Join("|", inv.Entries
                .OrderBy(e => e.Item.Id, StringComparer.Ordinal)
                .Select(e => e.Item.Id + "@" + e.X + "," + e.Y + "/" + e.Rotation)
                .ToArray());
        }

        // Item shapes

        [Test]
        public void Rotate_FourQuarterTurnsGiveTheOriginalShape()
        {
            ItemCell[] l = ParseCells("0,0;0,1;1,1");
            Assert.AreEqual(Flatten(ItemShape.Rotate(l, 0)), Flatten(ItemShape.Rotate(l, 4)));
        }

        [Test]
        public void Rotate_NegativeTurnsEqualTheMatchingPositiveTurns()
        {
            ItemCell[] l = ParseCells("0,0;0,1;1,1");
            Assert.AreEqual(Flatten(ItemShape.Rotate(l, 3)), Flatten(ItemShape.Rotate(l, -1)));
        }

        [Test]
        public void Rotate_ATallPairBecomesAWidePair()
        {
            ItemCell[] rotated = ItemShape.Rotate(ParseCells("0,0;0,1"), 1);
            Assert.AreEqual("0,0;1,0", Flatten(rotated));
            Assert.AreEqual(2, ItemShape.Width(rotated));
            Assert.AreEqual(1, ItemShape.Height(rotated));
        }

        [Test]
        public void Rotate_MovesTheShapeToTheTopLeftCorner()
        {
            ItemCell[] rotated = ItemShape.Rotate(ParseCells("3,4;4,4"), 0);
            Assert.AreEqual("0,0;1,0", Flatten(rotated));
        }

        // Adding

        [Test]
        public void Add_PlacesTheFirstItemsAtTheTopLeftEnabledCells()
        {
            Inventory inv = new Inventory(4);
            ItemDefinition item = Make("ITEM_A", "0,0");
            Assert.AreEqual(0, inv.Add(item, 1));
            Assert.AreEqual(0, inv.Add(item, 1));
            Assert.AreEqual(2, inv.Entries.Count);
            Assert.AreEqual(0, inv.Entries[0].X);
            Assert.AreEqual(0, inv.Entries[0].Y);
            Assert.AreEqual(1, inv.Entries[1].X);
            Assert.AreEqual(0, inv.Entries[1].Y);
        }

        [Test]
        public void Add_NeverUsesDisabledCells()
        {
            Inventory inv = new Inventory(8);
            int leftover = 0;
            for (int i = 0; i < 9; i++)
            {
                leftover += inv.Add(Make("ITEM_" + i, "0,0"), 1);
            }

            Assert.AreEqual(1, leftover);
            Assert.AreEqual(8, inv.Entries.Count);
            Assert.IsFalse(inv.Entries.Any(e => e.X == 0 && e.Y == 2));
        }

        [Test]
        public void Add_TopsUpAnExistingStackFirst()
        {
            Inventory inv = new Inventory(9);
            ItemDefinition item = Make("ITEM_A", "0,0", true, 5);
            Assert.AreEqual(0, inv.Add(item, 3));
            Assert.AreEqual(0, inv.Add(item, 4));
            Assert.AreEqual(2, inv.Entries.Count);
            Assert.AreEqual(5, inv.Entries[0].Count);
            Assert.AreEqual(2, inv.Entries[1].Count);
            Assert.AreEqual(7, inv.TotalCount("ITEM_A"));
        }

        [Test]
        public void Add_SplitsIntoStacksAtTheStackLimit()
        {
            Inventory inv = new Inventory(9);
            Assert.AreEqual(0, inv.Add(Make("ITEM_A", "0,0", true, 5), 12));
            Assert.AreEqual(3, inv.Entries.Count);
            Assert.AreEqual(5, inv.Entries[0].Count);
            Assert.AreEqual(5, inv.Entries[1].Count);
            Assert.AreEqual(2, inv.Entries[2].Count);
        }

        [Test]
        public void Add_ReturnsWhatDoesNotFit()
        {
            Inventory inv = new Inventory(2);
            Assert.AreEqual(1, inv.Add(Make("ITEM_A", "0,0"), 3));
            Assert.AreEqual(2, inv.TotalCount("ITEM_A"));
        }

        [Test]
        public void Add_RotatesAnItemThatNeedsIt()
        {
            Inventory inv = new Inventory(2);
            Assert.AreEqual(0, inv.Add(Make("TALL", "0,0;0,1", true), 1));
            Assert.AreEqual(1, inv.Entries[0].Rotation);
        }

        [Test]
        public void Add_DoesNotRotateAnItemThatCannot()
        {
            Inventory inv = new Inventory(2);
            Assert.AreEqual(1, inv.Add(Make("TALL", "0,0;0,1", false), 1));
            Assert.AreEqual(0, inv.Entries.Count);
        }

        [Test]
        public void Add_NullItemThrows()
        {
            Assert.Throws<ArgumentNullException>(() => new Inventory(4).Add(null, 1));
        }

        [Test]
        public void Add_ZeroOrNegativeCountAddsNothing()
        {
            Inventory inv = new Inventory(4);
            Assert.AreEqual(0, inv.Add(Make("ITEM_A", "0,0"), 0));
            Assert.AreEqual(0, inv.Add(Make("ITEM_A", "0,0"), -2));
            Assert.AreEqual(0, inv.Entries.Count);
        }

        // Placing, moving, rotating, removing

        [Test]
        public void TryPlace_RejectsOverlapOutOfBoundsAndDisabledCells()
        {
            Inventory inv = new Inventory(4);
            InventoryEntry entry;
            ItemDefinition item = Make("ITEM_A", "0,0");
            Assert.IsTrue(inv.TryPlace(item, 1, 0, 1, 1, out entry));
            Assert.IsFalse(inv.TryPlace(Make("ITEM_B", "0,0"), 1, 0, 1, 1, out entry));
            Assert.IsFalse(inv.TryPlace(Make("ITEM_C", "0,0"), 1, 0, 2, 0, out entry));
            Inventory partial = new Inventory(8);
            Assert.IsFalse(partial.TryPlace(Make("ITEM_D", "0,0"), 1, 0, 0, 2, out entry));
        }

        [Test]
        public void TryPlace_RejectsABadCountAndAnIllegalRotation()
        {
            Inventory inv = new Inventory(9);
            InventoryEntry entry;
            ItemDefinition stackable = Make("ITEM_A", "0,0", true, 3);
            Assert.IsFalse(inv.TryPlace(stackable, 4, 0, 0, 0, out entry));
            Assert.IsFalse(inv.TryPlace(stackable, 0, 0, 0, 0, out entry));
            Assert.IsFalse(inv.TryPlace(Make("ITEM_B", "0,0;1,0", false), 1, 1, 0, 0, out entry));
        }

        [Test]
        public void TryMove_MovesToAFreeCellAndRefusesAnOccupiedOne()
        {
            Inventory inv = new Inventory(4);
            InventoryEntry first;
            InventoryEntry second;
            Assert.IsTrue(inv.TryPlace(Make("ITEM_A", "0,0"), 1, 0, 0, 0, out first));
            Assert.IsTrue(inv.TryPlace(Make("ITEM_B", "0,0"), 1, 0, 0, 1, out second));
            Assert.IsFalse(inv.TryMove(first, 0, 1));
            Assert.AreEqual(0, first.X);
            Assert.IsTrue(inv.TryMove(first, 1, 1));
            Assert.AreEqual(1, first.X);
            Assert.AreEqual(1, first.Y);
        }

        [Test]
        public void TryRotate_TurnsInPlaceWhenThereIsRoom()
        {
            Inventory inv = new Inventory(9);
            InventoryEntry entry;
            Assert.IsTrue(inv.TryPlace(Make("ITEM_A", "0,0;1,0"), 1, 0, 0, 0, out entry));
            Assert.IsTrue(inv.TryRotate(entry));
            Assert.AreEqual(1, entry.Rotation);
            Assert.AreEqual("0,0;0,1", Flatten(inv.CellsOf(entry)));
        }

        [Test]
        public void TryRotate_RefusesWhenTheTurnedShapeDoesNotFit()
        {
            Inventory inv = new Inventory(2);
            InventoryEntry entry;
            Assert.IsTrue(inv.TryPlace(Make("ITEM_A", "0,0;1,0"), 1, 0, 0, 0, out entry));
            Assert.IsFalse(inv.TryRotate(entry));
            Assert.AreEqual(0, entry.Rotation);
        }

        [Test]
        public void TryRotate_RefusesAnItemThatCannotRotate()
        {
            Inventory inv = new Inventory(9);
            InventoryEntry entry;
            Assert.IsTrue(inv.TryPlace(Make("ITEM_A", "0,0;1,0", false), 1, 0, 0, 0, out entry));
            Assert.IsFalse(inv.TryRotate(entry));
        }

        [Test]
        public void Remove_TakesTheEntryOut()
        {
            Inventory inv = new Inventory(4);
            InventoryEntry entry;
            Assert.IsTrue(inv.TryPlace(Make("ITEM_A", "0,0"), 1, 0, 0, 0, out entry));
            Assert.IsTrue(inv.Remove(entry));
            Assert.IsFalse(inv.Remove(entry));
            Assert.IsFalse(inv.Remove(null));
            Assert.AreEqual(0, inv.Entries.Count);
        }

        // Auto-stack and auto-sort

        [Test]
        public void AutoStack_FillsEarlierStacksFirst()
        {
            Inventory inv = new Inventory(9);
            ItemDefinition item = Make("ITEM_A", "0,0", true, 5);
            InventoryEntry a;
            InventoryEntry b;
            Assert.IsTrue(inv.TryPlace(item, 3, 0, 0, 0, out a));
            Assert.IsTrue(inv.TryPlace(item, 4, 0, 1, 0, out b));
            inv.AutoStack();
            Assert.AreEqual(2, inv.Entries.Count);
            Assert.AreEqual(5, inv.Entries[0].Count);
            Assert.AreEqual(2, inv.Entries[1].Count);
        }

        [Test]
        public void AutoStack_RemovesStacksThatBecomeEmpty()
        {
            Inventory inv = new Inventory(9);
            ItemDefinition item = Make("ITEM_A", "0,0", true, 5);
            InventoryEntry a;
            InventoryEntry b;
            Assert.IsTrue(inv.TryPlace(item, 3, 0, 0, 0, out a));
            Assert.IsTrue(inv.TryPlace(item, 2, 0, 1, 0, out b));
            inv.AutoStack();
            Assert.AreEqual(1, inv.Entries.Count);
            Assert.AreEqual(5, inv.Entries[0].Count);
        }

        [Test]
        public void AutoSort_PutsTheLargestFootprintFirst()
        {
            Inventory inv = new Inventory(9);
            Inventory unused = inv;
            Assert.AreEqual(0, inv.Add(Make("ITEM_B", "0,0"), 1));
            Assert.AreEqual(0, inv.Add(Make("ITEM_A", "0,0;1,0"), 1));
            Assert.AreEqual(0, inv.AutoSort().Count);
            InventoryEntry a = unused.Entries.First(e => e.Item.Id == "ITEM_A");
            InventoryEntry b = unused.Entries.First(e => e.Item.Id == "ITEM_B");
            Assert.AreEqual(0, a.X);
            Assert.AreEqual(0, a.Y);
            Assert.AreEqual(0, a.Rotation);
            Assert.AreEqual(2, b.X);
            Assert.AreEqual(0, b.Y);
        }

        [Test]
        public void AutoSort_GivesTheSameLayoutWhateverTheAddOrder()
        {
            ItemDefinition a = Make("A", "0,0;1,0");
            ItemDefinition b = Make("B", "0,0");
            ItemDefinition c = Make("C", "0,0;0,1");
            Inventory first = new Inventory(9);
            first.Add(a, 1);
            first.Add(b, 1);
            first.Add(c, 1);
            Inventory second = new Inventory(9);
            second.Add(c, 1);
            second.Add(b, 1);
            second.Add(a, 1);
            first.AutoSort();
            second.AutoSort();
            Assert.AreEqual(Layout(first), Layout(second));
        }

        [Test]
        public void AutoSort_StacksFirstAndReturnsWhatDoesNotFit()
        {
            Inventory inv = new Inventory(1);
            ItemDefinition stackable = Make("ITEM_A", "0,0", true, 5);
            InventoryEntry entry;
            Assert.IsTrue(inv.TryPlace(stackable, 2, 0, 0, 0, out entry));
            Assert.AreEqual(0, inv.Add(stackable, 2));
            Assert.AreEqual(0, inv.AutoSort().Count);
            Assert.AreEqual(1, inv.Entries.Count);
            Assert.AreEqual(4, inv.Entries[0].Count);
        }

        // Capacity changes

        [Test]
        public void SetCapacity_Growth_KeepsEntriesThatStillFit()
        {
            Inventory inv = new Inventory(4);
            InventoryEntry entry;
            Assert.IsTrue(inv.TryPlace(Make("ITEM_A", "0,0"), 1, 0, 0, 0, out entry));
            Assert.AreEqual(0, inv.SetCapacity(9).Count);
            Assert.AreEqual(0, entry.X);
            Assert.AreEqual(0, entry.Y);
            Assert.AreEqual(9, inv.Capacity);
        }

        [Test]
        public void SetCapacity_Shrink_ReturnsTheItemsThatDoNotFit()
        {
            Inventory inv = new Inventory(9);
            for (int i = 0; i < 9; i++)
            {
                Assert.AreEqual(0, inv.Add(Make("ITEM_" + i, "0,0"), 1));
            }

            List<InventoryEntry> overflow = inv.SetCapacity(4);
            Assert.AreEqual(5, overflow.Count);
            Assert.AreEqual(4, inv.Entries.Count);
        }

        [Test]
        public void SetCapacity_Shrink_RepacksBeforeDroppingAnything()
        {
            Inventory inv = new Inventory(9);
            InventoryEntry a;
            InventoryEntry b;
            InventoryEntry c;
            Assert.IsTrue(inv.TryPlace(Make("I1", "0,0"), 1, 0, 2, 2, out a));
            Assert.IsTrue(inv.TryPlace(Make("I2", "0,0"), 1, 0, 2, 1, out b));
            Assert.IsTrue(inv.TryPlace(Make("I3", "0,0"), 1, 0, 0, 0, out c));
            List<InventoryEntry> overflow = inv.SetCapacity(4);
            Assert.AreEqual(0, overflow.Count);
            Assert.AreEqual(3, inv.Entries.Count);
            foreach (InventoryEntry e in inv.Entries)
            {
                Assert.IsTrue(inv.Layout.IsEnabled(e.X, e.Y));
            }
        }

        [Test]
        public void SetCapacity_ToZero_ReturnsEverything()
        {
            Inventory inv = new Inventory(4);
            inv.Add(Make("ITEM_A", "0,0"), 1);
            inv.Add(Make("ITEM_B", "0,0"), 1);
            Assert.AreEqual(2, inv.SetCapacity(0).Count);
            Assert.AreEqual(0, inv.Entries.Count);
        }

        [Test]
        public void SetCapacity_Shrink_DropsTheSmallestFootprintsAndLastIdsFirst()
        {
            Inventory inv = new Inventory(4);
            inv.Add(Make("A", "0,0;1,0"), 1);
            inv.Add(Make("B", "0,0"), 1);
            inv.Add(Make("C", "0,0"), 1);
            List<InventoryEntry> overflow = inv.SetCapacity(3);
            CollectionAssert.AreEqual(new[] { "C" }, overflow.Select(e => e.Item.Id).ToArray());
            Assert.AreEqual(2, inv.Entries.Count);
            Assert.IsTrue(inv.Entries.Any(e => e.Item.Id == "A"));
            Assert.IsTrue(inv.Entries.Any(e => e.Item.Id == "B"));
        }
    }
}