using System.Collections.Generic;
using DoDA.Data;
using NUnit.Framework;

namespace DoDA.Gameplay.Tests
{
    /// <summary>EditMode tests for VaseReturn: the vase grids and their starting pieces, take out and place, the piece states, rejected pieces and the 3D slot assignment.</summary>
    public class VaseReturnTests
    {
        private static ItemDefinition Rose(string id, int width, int height, string evidence)
        {
            List<ItemCell> cells = new List<ItemCell>();
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    cells.Add(new ItemCell(x, y));
                }
            }

            return new ItemDefinition(id, id, string.Empty, cells.ToArray(), width, height, true, 1, null, null, 0, new ItemSlot[0], null, 0, 0.5f, evidence);
        }

        private static VaseReturn Drives()
        {
            return VaseReturn.Create("table", "Table",
                new List<ItemDefinition> { Rose("HD", 2, 3, "EVI_HD"), Rose("HD", 2, 3, "EVI_HD"), Rose("HD", 2, 3, "EVI_HD") },
                new List<string> { "A1", "A2", "A3" });
        }

        private static VaseReturn Binders()
        {
            return VaseReturn.Create("desk", "Desk",
                new List<ItemDefinition> { Rose("BN", 3, 4, "EVI_BN"), Rose("BN", 3, 4, "EVI_BN"), Rose("BN", 3, 4, "EVI_BN") },
                new List<string> { "B1", "B2", "B3" });
        }

        private static InventoryEntry EntryFor(Inventory inv, ItemDefinition item)
        {
            foreach (InventoryEntry e in inv.Entries)
            {
                if (ReferenceEquals(e.Item, item))
                {
                    return e;
                }
            }

            return null;
        }

        private static InventoryEntry Upright(Inventory inv, InventoryEntry entry)
        {
            for (int i = 0; i < 4 && entry.Rotation != 0; i++)
            {
                inv.TryRotate(entry);
            }

            return entry;
        }

        [Test]
        public void CreateRect_EnablesEveryCell()
        {
            InventoryGridLayout layout = InventoryGridLayout.CreateRect(6, 3);
            Assert.AreEqual(6, layout.Width);
            Assert.AreEqual(3, layout.Rows);
            Assert.AreEqual(18, layout.Capacity);
            for (int y = 0; y < 3; y++)
            {
                for (int x = 0; x < 6; x++)
                {
                    Assert.IsTrue(layout.IsEnabled(x, y));
                }
            }

            Assert.IsFalse(layout.IsEnabled(6, 0));
            Assert.IsFalse(layout.IsEnabled(0, 3));
        }

        [Test]
        public void RectInventory_HoldsFootprintsSideBySideAndRejectsOverlap()
        {
            Inventory inv = new Inventory(InventoryGridLayout.CreateRect(6, 3));
            InventoryEntry e;
            Assert.IsTrue(inv.TryPlace(Rose("HD", 2, 3, "E"), 1, 0, 4, 0, out e));
            Assert.IsFalse(inv.TryPlace(Rose("HD", 2, 3, "E"), 1, 0, 5, 0, out e));
            Assert.IsTrue(inv.TryPlace(Rose("HD", 2, 3, "E"), 1, 0, 0, 0, out e));
        }

        [Test]
        public void Drives_GridIsSixByThree_AndEveryPieceStartsRight()
        {
            VaseReturn v = Drives();
            RoseReturnBook book = new RoseReturnBook(new List<VaseReturn> { v });
            Assert.AreEqual(6, v.Grid.Layout.Width);
            Assert.AreEqual(3, v.Grid.Layout.Rows);
            Assert.AreEqual(3, v.LocationCount);
            Assert.AreEqual(0, v.Pieces[0].TargetX);
            Assert.AreEqual(2, v.Pieces[1].TargetX);
            Assert.AreEqual(4, v.Pieces[2].TargetX);
            ReturnCounts c = book.Count(new Inventory(20));
            Assert.AreEqual(3, c.Right);
            Assert.AreEqual(3, c.Total);
        }

        [Test]
        public void Binders_GridIsNineByFour_AndEveryPieceStartsRight()
        {
            VaseReturn v = Binders();
            RoseReturnBook book = new RoseReturnBook(new List<VaseReturn> { v });
            Assert.AreEqual(9, v.Grid.Layout.Width);
            Assert.AreEqual(4, v.Grid.Layout.Rows);
            Assert.AreEqual(3, book.Count(new Inventory(20)).Right);
        }

        [Test]
        public void TakeOut_MovesThePieceToCarried_AndFreesItsLocation()
        {
            VaseReturn v = Drives();
            RoseReturnBook book = new RoseReturnBook(new List<VaseReturn> { v });
            Inventory carried = new Inventory(42);
            string msg;
            Assert.IsTrue(v.TakeFromLocation(1, carried, out msg));
            Assert.IsNull(v.OccupantAt(1));
            Assert.AreEqual(PieceState.Carried, book.StateOf(v.Pieces[1], carried));
            Assert.AreEqual(2, book.Count(carried).Right);
        }

        [Test]
        public void PlacingBackAtTheExactFootprint_IsRight()
        {
            VaseReturn v = Drives();
            RoseReturnBook book = new RoseReturnBook(new List<VaseReturn> { v });
            Inventory carried = new Inventory(42);
            string msg;
            Assert.IsTrue(v.TakeFromLocation(1, carried, out msg));
            InventoryEntry entry = Upright(carried, EntryFor(carried, v.Pieces[1].Item));
            Assert.IsTrue(v.Place(entry, carried, 2, 0, out msg));
            Assert.AreEqual(PieceState.Right, book.StateOf(v.Pieces[1], carried));
            Assert.AreEqual(1, v.LocationOf(v.Pieces[1].Item));
        }

        [Test]
        public void SwappedPieces_AreBothMisplaced()
        {
            VaseReturn v = Drives();
            RoseReturnBook book = new RoseReturnBook(new List<VaseReturn> { v });
            Inventory carried = new Inventory(42);
            string msg;
            Assert.IsTrue(v.TakeFromLocation(0, carried, out msg));
            Assert.IsTrue(v.TakeFromLocation(1, carried, out msg));
            InventoryEntry first = Upright(carried, EntryFor(carried, v.Pieces[0].Item));
            InventoryEntry second = Upright(carried, EntryFor(carried, v.Pieces[1].Item));
            Assert.IsTrue(v.Place(first, carried, 2, 0, out msg));
            Assert.IsTrue(v.Place(second, carried, 0, 0, out msg));
            ReturnCounts c = book.Count(carried);
            Assert.AreEqual(2, c.Misplaced);
            Assert.AreEqual(1, c.Right);
        }

        [Test]
        public void WrongRotation_IsMisplaced()
        {
            VaseReturn v = Drives();
            RoseReturnBook book = new RoseReturnBook(new List<VaseReturn> { v });
            Inventory carried = new Inventory(42);
            string msg;
            Assert.IsTrue(v.TakeFromLocation(0, carried, out msg));
            InventoryEntry first = Upright(carried, EntryFor(carried, v.Pieces[0].Item));
            Assert.IsTrue(carried.TryRotate(first));
            Assert.AreEqual(1, first.Rotation);
            Assert.IsTrue(v.TakeFromLocation(1, carried, out msg));
            Assert.IsTrue(v.TakeFromLocation(2, carried, out msg));
            Assert.IsTrue(v.Place(first, carried, 0, 0, out msg));
            Assert.AreEqual(PieceState.Misplaced, book.StateOf(v.Pieces[0], carried));
        }

        [Test]
        public void PieceInTheOtherVase_IsOtherVase()
        {
            VaseReturn desk = Binders();
            VaseReturn table = Drives();
            RoseReturnBook book = new RoseReturnBook(new List<VaseReturn> { desk, table });
            Inventory carried = new Inventory(42);
            string msg;
            Assert.IsTrue(desk.TakeFromLocation(0, carried, out msg));
            Assert.IsTrue(table.TakeFromLocation(0, carried, out msg));
            InventoryEntry drive = Upright(carried, EntryFor(carried, table.Pieces[0].Item));
            Assert.IsTrue(desk.Place(drive, carried, 0, 0, out msg));
            Assert.AreEqual(PieceState.OtherVase, book.StateOf(table.Pieces[0], carried));
        }

        [Test]
        public void ADroppedPiece_IsCountedDropped()
        {
            VaseReturn v = Drives();
            RoseReturnBook book = new RoseReturnBook(new List<VaseReturn> { v });
            Inventory carried = new Inventory(42);
            string msg;
            Assert.IsTrue(v.TakeFromLocation(0, carried, out msg));
            Assert.IsTrue(carried.Remove(EntryFor(carried, v.Pieces[0].Item)));
            Assert.AreEqual(PieceState.Dropped, book.StateOf(v.Pieces[0], carried));
            Assert.AreEqual(1, book.Count(carried).Dropped);
        }

        [Test]
        public void SortingTheCarriedGrid_KeepsEveryPieceIdentity()
        {
            VaseReturn v = Drives();
            RoseReturnBook book = new RoseReturnBook(new List<VaseReturn> { v });
            Inventory carried = new Inventory(42);
            string msg;
            Assert.IsTrue(v.TakeFromLocation(0, carried, out msg));
            Assert.IsTrue(v.TakeFromLocation(1, carried, out msg));
            Assert.IsTrue(v.TakeFromLocation(2, carried, out msg));
            List<InventoryEntry> overflow = carried.AutoSort();
            Assert.AreEqual(0, overflow.Count);
            Assert.AreEqual(3, book.Count(carried).Carried);
        }

        [Test]
        public void NoRoomToCarry_LeavesThePieceInPlace()
        {
            VaseReturn v = Drives();
            RoseReturnBook book = new RoseReturnBook(new List<VaseReturn> { v });
            Inventory carried = new Inventory(4);
            string msg;
            Assert.IsFalse(v.TakeFromLocation(0, carried, out msg));
            Assert.AreEqual("No room to carry it.", msg);
            Assert.IsNotNull(v.OccupantAt(0));
            Assert.AreEqual(PieceState.Right, book.StateOf(v.Pieces[0], carried));
        }

        [Test]
        public void AForeignItem_IsRejected()
        {
            VaseReturn v = Drives();
            RoseReturnBook book = new RoseReturnBook(new List<VaseReturn> { v });
            Inventory carried = new Inventory(42);
            ItemDefinition foreign = Rose("X", 1, 1, "EVI_X");
            Assert.AreEqual(0, carried.Add(foreign, 1));
            string msg;
            Assert.IsFalse(v.Place(EntryFor(carried, foreign), carried, 0, 0, out msg));
            Assert.AreEqual("Only a ROSE goes here.", msg);
        }

        [Test]
        public void AFullVase_RejectsAnotherPiece()
        {
            VaseReturn desk = Binders();
            VaseReturn table = Drives();
            RoseReturnBook book = new RoseReturnBook(new List<VaseReturn> { desk, table });
            Inventory carried = new Inventory(42);
            string msg;
            Assert.IsTrue(table.TakeFromLocation(0, carried, out msg));
            InventoryEntry drive = Upright(carried, EntryFor(carried, table.Pieces[0].Item));
            Assert.IsFalse(desk.Place(drive, carried, 0, 0, out msg));
            Assert.AreEqual("There is no empty space for another ROSE here.", msg);
        }

        [Test]
        public void APieceAtTheFarRight_FillsTheFarRightSlot()
        {
            VaseReturn v = Drives();
            Inventory carried = new Inventory(42);
            string msg;
            Assert.IsTrue(v.TakeFromLocation(0, carried, out msg));
            Assert.IsTrue(v.TakeFromLocation(1, carried, out msg));
            Assert.IsTrue(v.TakeFromLocation(2, carried, out msg));
            InventoryEntry piece = Upright(carried, EntryFor(carried, v.Pieces[0].Item));
            Assert.IsTrue(v.Place(piece, carried, 4, 0, out msg));
            Assert.IsNull(v.OccupantAt(0));
            Assert.IsNull(v.OccupantAt(1));
            Assert.AreSame(v.Pieces[0].Item, v.OccupantAt(2));
        }

        [Test]
        public void APieceAtTheFarLeft_FillsTheFarLeftSlot()
        {
            VaseReturn v = Drives();
            Inventory carried = new Inventory(42);
            string msg;
            Assert.IsTrue(v.TakeFromLocation(0, carried, out msg));
            Assert.IsTrue(v.TakeFromLocation(1, carried, out msg));
            Assert.IsTrue(v.TakeFromLocation(2, carried, out msg));
            InventoryEntry piece = Upright(carried, EntryFor(carried, v.Pieces[2].Item));
            Assert.IsTrue(v.Place(piece, carried, 0, 0, out msg));
            Assert.AreSame(v.Pieces[2].Item, v.OccupantAt(0));
            Assert.IsNull(v.OccupantAt(1));
            Assert.IsNull(v.OccupantAt(2));
        }

        [Test]
        public void TwoPiecesInTheSameBand_TheSecondTakesTheNearestFreeSlot()
        {
            VaseReturn v = VaseReturn.Create("m", "Mixed",
                new List<ItemDefinition> { Rose("A", 1, 1, "E"), Rose("B", 1, 1, "E"), Rose("C", 1, 2, "E") },
                new List<string> { "a", "b", "c" });
            Inventory carried = new Inventory(42);
            string msg;
            Assert.IsTrue(v.TakeFromLocation(1, carried, out msg));
            InventoryEntry b = Upright(carried, EntryFor(carried, v.Pieces[1].Item));
            Assert.IsTrue(v.Place(b, carried, 0, 1, out msg));
            Assert.AreSame(v.Pieces[0].Item, v.OccupantAt(0));
            Assert.AreSame(v.Pieces[1].Item, v.OccupantAt(1));
            Assert.AreSame(v.Pieces[2].Item, v.OccupantAt(2));
        }
        [Test]
        public void Create_CopiesThePrototypes()
        {
            List<ItemDefinition> prototypes = new List<ItemDefinition> { Rose("HD", 2, 3, "EVI_HD") };
            VaseReturn v = VaseReturn.Create("table", "Table", prototypes, new List<string> { "A1" });
            Assert.AreNotSame(prototypes[0], v.Pieces[0].Item);
            Assert.AreEqual(prototypes[0].Id, v.Pieces[0].Item.Id);
            Assert.AreEqual(prototypes[0].WeightKg, v.Pieces[0].Item.WeightKg);
            Assert.AreEqual(prototypes[0].RoseEvidenceId, v.Pieces[0].Item.RoseEvidenceId);
        }
    }
}
