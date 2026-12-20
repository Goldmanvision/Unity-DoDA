using System;
using System.Collections.Generic;
using DoDA.Data;

namespace DoDA.Gameplay
{
    /// <summary>
    /// One ROSE piece of a vase. It owns its own copy of the item definition, so it stays the same piece through every inventory move, repack and sort.
    /// </summary>
    /// <remarks>Ticket 30. The target is the footprint position and rotation it must be returned to.</remarks>
    public sealed class VasePiece
    {
        internal VasePiece(ItemDefinition item, string label, string homeKey, int targetX, int targetY, int targetRotation)
        {
            Item = item;
            Label = label;
            HomeKey = homeKey;
            TargetX = targetX;
            TargetY = targetY;
            TargetRotation = targetRotation;
        }

        /// <summary>
        /// The item definition of the piece. It is a copy owned by the piece, so the piece keeps its identity.
        /// </summary>
        public ItemDefinition Item { get; private set; }
        /// <summary>
        /// The label of the piece: the label given for it, or the item display name when none was given.
        /// </summary>
        public string Label { get; private set; }
        /// <summary>The key of the vase this piece belongs to.</summary>
        public string HomeKey { get; private set; }
        /// <summary>The column the top-left corner of the footprint must be returned to.</summary>
        public int TargetX { get; private set; }
        /// <summary>The row the top-left corner of the footprint must be returned to.</summary>
        public int TargetY { get; private set; }
        /// <summary>The number of quarter turns the piece must be returned with.</summary>
        public int TargetRotation { get; private set; }
    }

    /// <summary>
    /// Where a piece is now.
    /// </summary>
    /// <remarks>Right: in its own vase at its target. Misplaced: in its own vase at another position or rotation. OtherVase: in another vase. Carried: in the carried inventory. Dropped: in no vase grid and not carried.</remarks>
    public enum PieceState { Right, Misplaced, OtherVase, Carried, Dropped }

    /// <summary>The number of pieces in each PieceState.</summary>
    public sealed class ReturnCounts
    {
        /// <summary>The number of pieces that are right.</summary>
        public int Right;
        /// <summary>The number of pieces that are misplaced in their own vase.</summary>
        public int Misplaced;
        /// <summary>The number of pieces that are in another vase.</summary>
        public int OtherVase;
        /// <summary>The number of pieces that are carried.</summary>
        public int Carried;
        /// <summary>The number of pieces that are dropped.</summary>
        public int Dropped;

        /// <summary>The number of pieces counted, in every state.</summary>
        public int Total
        {
            get { return Right + Misplaced + OtherVase + Carried + Dropped; }
        }
    }

    /// <summary>
    /// The return grid of one vase: an exact rectangle that holds one footprint for each ROSE of the vase.
    /// </summary>
    /// <remarks>
    /// Ticket 30 (GDD-1030, GDD-1032). Until real positions are authored, the target footprints are a placeholder row: left to right in the given
    /// order, all at row 0 with rotation 0. The grid starts holding every piece at its target.
    /// The 3D slots follow the grid position: the grid width is cut into as many equal bands as the vase has slots, from left to right,
    /// and a piece shows in the slot of the band its center is in. A piece whose band is taken goes to the nearest free slot.
    /// </remarks>
    public sealed class VaseReturn
    {
        private sealed class Placed
        {
            public double Center;
            public int Order;
            public InventoryEntry Entry;
        }

        private readonly List<VasePiece> pieces = new List<VasePiece>();
        private int locationCount;
        private Inventory grid;

        private VaseReturn(string key, string displayName)
        {
            Key = key;
            DisplayName = displayName;
        }

        /// <summary>The key that identifies the vase.</summary>
        public string Key { get; private set; }
        /// <summary>The name of the vase for display.</summary>
        public string DisplayName { get; private set; }

        /// <summary>The grid that holds the pieces that are in the vase now.</summary>
        public Inventory Grid
        {
            get { return grid; }
        }

        /// <summary>The pieces that belong to this vase, whether or not they are in its grid.</summary>
        public IReadOnlyList<VasePiece> Pieces
        {
            get { return pieces; }
        }

        /// <summary>The number of 3D slots in the vase, which is the number of ROSE pieces it belongs to.</summary>
        public int LocationCount
        {
            get { return locationCount; }
        }

        /// <summary>
        /// Tells which items may be placed in this vase grid, which are the ROSE pieces only. Set by RoseReturnBook.
        /// </summary>
        public Func<ItemDefinition, bool> Accepts { get; set; }

        /// <summary>
        /// Creates a vase return grid with one footprint per prototype, in a row from left to right, each piece placed at its target.
        /// </summary>
        /// <param name="prototypes">The item definitions of the ROSE pieces. Each piece gets its own copy.</param>
        /// <param name="labels">The labels of the pieces in the same order. A missing label falls back to the item display name.</param>
        /// <remarks>Throws ArgumentException when there is no prototype, and InvalidOperationException when a footprint does not fit the grid.</remarks>
        public static VaseReturn Create(string key, string displayName, IList<ItemDefinition> prototypes, IList<string> labels)
        {
            if (prototypes == null || prototypes.Count == 0)
            {
                throw new ArgumentException("A vase needs at least one ROSE.", "prototypes");
            }

            int width = 0;
            int rows = 0;
            foreach (ItemDefinition p in prototypes)
            {
                width += Math.Max(p.Width, 1);
                rows = Math.Max(rows, Math.Max(p.Height, 1));
            }

            VaseReturn v = new VaseReturn(key, displayName);
            v.grid = new Inventory(InventoryGridLayout.CreateRect(width, rows));
            v.locationCount = prototypes.Count;
            int x = 0;
            for (int i = 0; i < prototypes.Count; i++)
            {
                ItemDefinition copy = Copy(prototypes[i]);
                string label = labels != null && i < labels.Count ? labels[i] : copy.DisplayName;
                InventoryEntry placed;
                if (!v.grid.TryPlace(copy, 1, 0, x, 0, out placed))
                {
                    throw new InvalidOperationException("The footprint of " + copy.Id + " does not fit its vase grid.");
                }

                v.pieces.Add(new VasePiece(copy, label, key, x, 0, 0));
                x += Math.Max(prototypes[i].Width, 1);
            }

            return v;
        }

        /// <summary>A copy of an item definition with the same values, so that a piece owns its own definition.</summary>
        public static ItemDefinition Copy(ItemDefinition d)
        {
            ItemCell[] cells = new ItemCell[d.Cells.Count];
            for (int i = 0; i < cells.Length; i++)
            {
                cells[i] = d.Cells[i];
            }

            ItemSlot[] slots = new ItemSlot[d.TypedSlots == null ? 0 : d.TypedSlots.Count];
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i] = d.TypedSlots[i];
            }

            return new ItemDefinition(d.Id, d.DisplayName, d.Description, cells, d.Width, d.Height, d.CanRotate, d.StackLimit,
                d.WornCategory, d.BeltSubcategory, d.CapacityCells, slots, d.WeaponId, d.SortOrder, d.WeightKg, d.RoseEvidenceId);
        }

        /// <summary>
        /// The piece shown in each 3D slot, from the leftmost slot (index 0) to the rightmost. An empty slot is null.
        /// </summary>
        public ItemDefinition[] SlotAssignment()
        {
            ItemDefinition[] slots = new ItemDefinition[locationCount];
            List<Placed> order = new List<Placed>();
            int index = 0;
            foreach (InventoryEntry e in grid.Entries)
            {
                int min = int.MaxValue;
                int max = int.MinValue;
                foreach (ItemCell c in grid.CellsOf(e))
                {
                    min = Math.Min(min, c.X);
                    max = Math.Max(max, c.X);
                }

                Placed p = new Placed();
                p.Center = (min + max + 1) / 2.0;
                p.Order = index++;
                p.Entry = e;
                order.Add(p);
            }

            order.Sort((a, b) =>
            {
                int c = a.Center.CompareTo(b.Center);
                return c != 0 ? c : a.Order.CompareTo(b.Order);
            });

            int width = Math.Max(grid.Layout.Width, 1);
            foreach (Placed p in order)
            {
                int preferred = (int)Math.Floor(p.Center * locationCount / width);
                preferred = Math.Max(0, Math.Min(locationCount - 1, preferred));
                int slot = FreeSlot(slots, preferred);
                if (slot >= 0)
                {
                    slots[slot] = p.Entry.Item;
                }
            }

            return slots;
        }

        private static int FreeSlot(ItemDefinition[] slots, int preferred)
        {
            for (int d = 0; d < slots.Length; d++)
            {
                int left = preferred - d;
                if (left >= 0 && slots[left] == null)
                {
                    return left;
                }

                int right = preferred + d;
                if (right < slots.Length && slots[right] == null)
                {
                    return right;
                }
            }

            return -1;
        }

        /// <summary>
        /// The piece shown in the 3D slot with the given index, or null when the slot is empty or the index is out of range.
        /// </summary>
        public ItemDefinition OccupantAt(int index)
        {
            if (index < 0 || index >= locationCount)
            {
                return null;
            }

            return SlotAssignment()[index];
        }

        /// <summary>The index of the 3D slot that shows the item, or -1 when it is not shown.</summary>
        public int LocationOf(ItemDefinition item)
        {
            ItemDefinition[] slots = SlotAssignment();
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] != null && ReferenceEquals(slots[i], item))
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>The grid stack that holds the item, or null when the item is not in this vase grid.</summary>
        public InventoryEntry EntryOf(ItemDefinition item)
        {
            foreach (InventoryEntry e in grid.Entries)
            {
                if (ReferenceEquals(e.Item, item))
                {
                    return e;
                }
            }

            return null;
        }

        private static bool Contains(Inventory inv, InventoryEntry entry)
        {
            foreach (InventoryEntry e in inv.Entries)
            {
                if (ReferenceEquals(e, entry))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// F on a shown model, or the take-out button: moves the piece from the vase grid into the carried grid.
        /// </summary>
        /// <param name="message">A short text for the player.</param>
        /// <returns>False when there is nothing to take out or the carried inventory has no room. The piece then stays where it was.</returns>
        public bool TakeOut(InventoryEntry entry, Inventory carried, out string message)
        {
            message = "Nothing to take out.";
            if (entry == null || carried == null || !Contains(grid, entry))
            {
                return false;
            }

            ItemDefinition item = entry.Item;
            int x = entry.X;
            int y = entry.Y;
            int rotation = entry.Rotation;
            grid.Remove(entry);
            if (carried.Add(item, 1) > 0)
            {
                InventoryEntry back;
                grid.TryPlace(item, 1, rotation, x, y, out back);
                message = "No room to carry it.";
                return false;
            }

            message = "Took " + item.DisplayName + ".";
            return true;
        }

        /// <summary>
        /// Takes out the piece shown in the 3D slot with the given index, as TakeOut does.
        /// </summary>
        /// <returns>False when the slot is empty or the take-out fails.</returns>
        public bool TakeFromLocation(int index, Inventory carried, out string message)
        {
            message = "Nothing to take out.";
            ItemDefinition item = OccupantAt(index);
            if (item == null)
            {
                return false;
            }

            return TakeOut(EntryOf(item), carried, out message);
        }

        /// <summary>
        /// Places a carried piece in this vase grid with its top left footprint cell at x, y and its current rotation. The result says nothing about whether the place is right.
        /// </summary>
        /// <param name="message">A short text for the player.</param>
        /// <returns>False when the stack is not in the carried inventory, the item is not accepted, the vase has no empty space, or the footprint does not fit.</returns>
        public bool Place(InventoryEntry carriedEntry, Inventory carried, int x, int y, out string message)
        {
            message = "Select a ROSE you carry first.";
            if (carriedEntry == null || carried == null || !Contains(carried, carriedEntry))
            {
                return false;
            }

            if (Accepts != null && !Accepts(carriedEntry.Item))
            {
                message = "Only a ROSE goes here.";
                return false;
            }

            if (grid.Entries.Count >= locationCount)
            {
                message = "There is no empty space for another ROSE here.";
                return false;
            }

            InventoryEntry placed;
            if (!grid.TryPlace(carriedEntry.Item, 1, carriedEntry.Rotation, x, y, out placed))
            {
                message = "That does not fit there.";
                return false;
            }

            carried.Remove(carriedEntry);
            message = "Placed.";
            return true;
        }
    }
}
