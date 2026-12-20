using System.Collections.Generic;
using DoDA.Data;
using NUnit.Framework;

namespace DoDA.Gameplay.Tests
{
    /// <summary>EditMode tests for moving and rotating inventory entries: MoveCovering, CanMove and TryRotate.</summary>
    public class InventoryMoveTests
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

        private static ItemDefinition Make(string id, string cells, bool canRotate = true)
        {
            ItemCell[] parsed = ParseCells(cells);
            return new ItemDefinition(id, id, string.Empty, parsed, ItemShape.Width(parsed), ItemShape.Height(parsed),
                canRotate, 1, null, null, 0, new ItemSlot[0], null, 0);
        }

        [Test]
        public void MoveCovering_ATallPairMovesDownOneCellWhenTheCellBelowIsClicked()
        {
            Inventory inv = new Inventory(9);
            InventoryEntry entry;
            Assert.IsTrue(inv.TryPlace(Make("TALL", "0,0;0,1"), 1, 0, 0, 0, out entry));
            Assert.IsTrue(inv.TryMoveCovering(entry, 0, 2));
            Assert.AreEqual(0, entry.X);
            Assert.AreEqual(1, entry.Y);
        }

        [Test]
        public void MoveCovering_AnLShapeFindsTheAnchorThatFits()
        {
            Inventory inv = new Inventory(25);
            InventoryEntry l;
            InventoryEntry blocker;
            Assert.IsTrue(inv.TryPlace(Make("L", "0,0;0,1;1,1"), 1, 0, 0, 0, out l));
            Assert.IsTrue(inv.TryPlace(Make("BLOCK", "0,0"), 1, 0, 3, 3, out blocker));
            Assert.IsFalse(inv.CanMove(l, 2, 2));
            Assert.IsTrue(inv.TryMoveCovering(l, 2, 2));
            Assert.AreEqual(1, l.X);
            Assert.AreEqual(1, l.Y);
            bool covers = false;
            foreach (ItemCell c in inv.CellsOf(l))
            {
                if (c.X == 2 && c.Y == 2)
                {
                    covers = true;
                }
            }

            Assert.IsTrue(covers);
        }

        [Test]
        public void MoveCovering_RefusesAndKeepsThePositionWhenNothingFits()
        {
            Inventory inv = new Inventory(4);
            InventoryEntry bar;
            InventoryEntry a;
            InventoryEntry b;
            Assert.IsTrue(inv.TryPlace(Make("BAR", "0,0;1,0", false), 1, 0, 0, 0, out bar));
            Assert.IsTrue(inv.TryPlace(Make("A", "0,0"), 1, 0, 0, 1, out a));
            Assert.IsTrue(inv.TryPlace(Make("B", "0,0"), 1, 0, 1, 1, out b));
            Assert.IsFalse(inv.TryMoveCovering(bar, 0, 1));
            Assert.AreEqual(0, bar.X);
            Assert.AreEqual(0, bar.Y);
        }

        [Test]
        public void CanMove_ChecksWithoutChangingTheEntry()
        {
            Inventory inv = new Inventory(9);
            InventoryEntry a;
            InventoryEntry b;
            Assert.IsTrue(inv.TryPlace(Make("A", "0,0;1,0"), 1, 0, 0, 0, out a));
            Assert.IsTrue(inv.TryPlace(Make("B", "0,0"), 1, 0, 2, 1, out b));
            Assert.IsTrue(inv.CanMove(a, 0, 1));
            Assert.IsFalse(inv.CanMove(a, 1, 1));
            Assert.IsFalse(inv.CanMove(a, 2, 0));
            Assert.AreEqual(0, a.X);
            Assert.AreEqual(0, a.Y);
        }

        [Test]
        public void TryRotate_ShiftsToTheNearestPlacementWhenTheSameCornerIsBlocked()
        {
            Inventory inv = new Inventory(9);
            InventoryEntry bar;
            InventoryEntry blocker;
            Assert.IsTrue(inv.TryPlace(Make("BAR", "0,0;1,0"), 1, 0, 1, 0, out bar));
            Assert.IsTrue(inv.TryPlace(Make("BLOCK", "0,0"), 1, 0, 1, 1, out blocker));
            Assert.IsTrue(inv.TryRotate(bar));
            Assert.AreEqual(1, bar.Rotation);
            Assert.AreEqual(2, bar.X);
            Assert.AreEqual(0, bar.Y);
        }
    }
}