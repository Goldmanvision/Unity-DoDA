using System;
using System.Collections.Generic;
using System.Linq;
using DoDA.Data;

namespace DoDA.Gameplay
{
    /// <summary>One stack of a single item in an Inventory: the item, how many, and where it sits in the grid.</summary>
    public sealed class InventoryEntry
    {
        internal InventoryEntry(ItemDefinition item, int count, int x, int y, int rotation)
        {
            Item = item;
            Count = count;
            X = x;
            Y = y;
            Rotation = rotation;
        }

        /// <summary>The item this stack holds.</summary>
        public ItemDefinition Item { get; private set; }
        /// <summary>How many items the stack holds, up to the item stack limit.</summary>
        public int Count { get; internal set; }
        /// <summary>The column of the stack top-left corner in the grid.</summary>
        public int X { get; internal set; }
        /// <summary>The row of the stack top-left corner in the grid.</summary>
        public int Y { get; internal set; }

        /// <summary>The number of quarter turns the footprint is turned, 0 to 3.</summary>
        public int Rotation { get; internal set; }
    }

    /// <summary>
    /// A grid inventory: stacks of items placed as rotatable footprints on a grid sized from the capacity.
    /// </summary>
    /// <remarks>
    /// Inventory rules (GDD-946): footprints with rotation, one stack per footprint with a per-item
    /// stack limit, a grid sized from the capacity, repack first and report what does not fit.
    /// Placement scans rows from the top and columns from the left, trying rotations in order, and the
    /// first fit wins. Auto-sort puts the largest footprint first, then the item ID. There is no weight limit.
    /// </remarks>
    public sealed class Inventory
    {
        private readonly List<InventoryEntry> entries = new List<InventoryEntry>();
        private InventoryGridLayout layout;

        /// <summary>Creates an inventory with a grid sized from the capacity.</summary>
        public Inventory(int capacity)
        {
            layout = InventoryGridLayout.Create(capacity);
        }

        /// <summary>
        /// Creates an inventory with a given layout, such as an exact rectangle for a vase return grid.
        /// </summary>
        /// <remarks>Added for Ticket 30. Throws ArgumentNullException when the layout is null.</remarks>
        public Inventory(InventoryGridLayout layout)
        {
            if (layout == null)
            {
                throw new ArgumentNullException("layout");
            }

            this.layout = layout;
        }

        /// <summary>The grid layout: its width, its rows and which cells are enabled.</summary>
        public InventoryGridLayout Layout
        {
            get { return layout; }
        }

        /// <summary>The number of enabled cells in the grid.</summary>
        public int Capacity
        {
            get { return layout.Capacity; }
        }

        /// <summary>A read-only view of the stacks in the inventory.</summary>
        public IReadOnlyList<InventoryEntry> Entries
        {
            get { return entries; }
        }

        /// <summary>The total number of items with the given item id, summed over all stacks.</summary>
        public int TotalCount(string itemId)
        {
            int total = 0;
            foreach (InventoryEntry e in entries)
            {
                if (string.Equals(e.Item.Id, itemId, StringComparison.Ordinal))
                {
                    total += e.Count;
                }
            }

            return total;
        }

        /// <summary>The grid cells a stack covers now, with its rotation and position applied.</summary>
        public ItemCell[] CellsOf(InventoryEntry entry)
        {
            ItemCell[] shape = ItemShape.Rotate(entry.Item.Cells, entry.Rotation);
            for (int i = 0; i < shape.Length; i++)
            {
                shape[i] = new ItemCell(shape[i].X + entry.X, shape[i].Y + entry.Y);
            }

            return shape;
        }

        /// <summary>
        /// Adds items, topping up existing stacks first, then placing new stacks.
        /// </summary>
        /// <returns>How many items did not fit.</returns>
        public int Add(ItemDefinition item, int count)
        {
            if (item == null)
            {
                throw new ArgumentNullException("item");
            }

            if (count <= 0)
            {
                return 0;
            }

            int remaining = count;
            foreach (InventoryEntry e in entries)
            {
                if (string.Equals(e.Item.Id, item.Id, StringComparison.Ordinal) && e.Count < item.StackLimit)
                {
                    int add = Math.Min(item.StackLimit - e.Count, remaining);
                    e.Count += add;
                    remaining -= add;
                    if (remaining == 0)
                    {
                        return 0;
                    }
                }
            }

            HashSet<int> used = Occupied(null);
            while (remaining > 0)
            {
                int x;
                int y;
                int rotation;
                if (!FindSpot(item, used, out x, out y, out rotation))
                {
                    break;
                }

                int take = Math.Min(item.StackLimit, remaining);
                InventoryEntry entry = new InventoryEntry(item, take, x, y, rotation);
                entries.Add(entry);
                foreach (ItemCell c in CellsOf(entry))
                {
                    used.Add(c.Y * layout.Width + c.X);
                }

                remaining -= take;
            }

            return remaining;
        }

        /// <summary>
        /// Places a new stack at the given top-left corner and rotation, without merging it into existing stacks.
        /// </summary>
        /// <param name="entry">The new stack, or null when nothing was placed.</param>
        /// <returns>False when the count is outside 1 to the stack limit, a turn is asked for but the item cannot rotate, or the footprint does not fit.</returns>
        public bool TryPlace(ItemDefinition item, int count, int rotation, int x, int y, out InventoryEntry entry)
        {
            entry = null;
            if (item == null)
            {
                throw new ArgumentNullException("item");
            }

            if (count < 1 || count > item.StackLimit)
            {
                return false;
            }

            int turns = ((rotation % 4) + 4) % 4;
            if (turns != 0 && !item.CanRotate)
            {
                return false;
            }

            ItemCell[] shape = ItemShape.Rotate(item.Cells, turns);
            if (!Fits(shape, x, y, Occupied(null)))
            {
                return false;
            }

            entry = new InventoryEntry(item, count, x, y, turns);
            entries.Add(entry);
            return true;
        }

        /// <summary>
        /// Moves a stack so its top-left corner is at the given cell, keeping its rotation.
        /// </summary>
        /// <returns>False when the stack is not in this inventory or the footprint does not fit there.</returns>
        public bool TryMove(InventoryEntry entry, int x, int y)
        {
            if (entry == null || !entries.Contains(entry))
            {
                return false;
            }

            ItemCell[] shape = ItemShape.Rotate(entry.Item.Cells, entry.Rotation);
            if (!Fits(shape, x, y, Occupied(entry)))
            {
                return false;
            }

            entry.X = x;
            entry.Y = y;
            return true;
        }

        /// <summary>Checks the same move as TryMove without changing the stack.</summary>
        public bool CanMove(InventoryEntry entry, int x, int y)
        {
            if (entry == null || !entries.Contains(entry))
            {
                return false;
            }

            ItemCell[] shape = ItemShape.Rotate(entry.Item.Cells, entry.Rotation);
            return Fits(shape, x, y, Occupied(entry));
        }

        /// <summary>
        /// Finds the placement nearest to the current one, with the same rotation, whose footprint covers the given cell. Used for click-to-move.
        /// </summary>
        /// <param name="x">The new top-left column when a placement is found.</param>
        /// <param name="y">The new top-left row when a placement is found.</param>
        /// <returns>False when the stack is not in this inventory or no placement covers the cell.</returns>
        public bool TryFindMoveCovering(InventoryEntry entry, int cellX, int cellY, out int x, out int y)
        {
            x = 0;
            y = 0;
            if (entry == null || !entries.Contains(entry))
            {
                return false;
            }

            ItemCell[] shape = ItemShape.Rotate(entry.Item.Cells, entry.Rotation);
            HashSet<int> used = Occupied(entry);
            bool found = false;
            int best = int.MaxValue;
            foreach (ItemCell c in shape)
            {
                int tx = cellX - c.X;
                int ty = cellY - c.Y;
                if (!Fits(shape, tx, ty, used))
                {
                    continue;
                }

                int dist = Math.Abs(tx - entry.X) + Math.Abs(ty - entry.Y);
                if (dist < best)
                {
                    best = dist;
                    x = tx;
                    y = ty;
                    found = true;
                }
            }

            return found;
        }

        /// <summary>
        /// A deep copy with the same layout and the same stacks in the same places and order. Used to preview changes.
        /// </summary>
        public Inventory Clone()
        {
            Inventory copy = new Inventory(layout);
            foreach (InventoryEntry e in entries)
            {
                copy.entries.Add(new InventoryEntry(e.Item, e.Count, e.X, e.Y, e.Rotation));
            }

            return copy;
        }

        /// <summary>
        /// Moves a stack to the placement that TryFindMoveCovering finds for the given cell.
        /// </summary>
        /// <returns>False when no placement is found.</returns>
        public bool TryMoveCovering(InventoryEntry entry, int cellX, int cellY)
        {
            int x;
            int y;
            if (!TryFindMoveCovering(entry, cellX, cellY, out x, out y))
            {
                return false;
            }

            entry.X = x;
            entry.Y = y;
            return true;
        }

        // Rotation fallback: the nearest placement of the turned shape that still covers one of the cells the entry holds now.
        private bool TryShiftedRotation(InventoryEntry entry, ItemCell[] rotated)
        {
            HashSet<int> used = Occupied(entry);
            bool found = false;
            int bestX = 0;
            int bestY = 0;
            int best = int.MaxValue;
            foreach (ItemCell current in CellsOf(entry))
            {
                foreach (ItemCell c in rotated)
                {
                    int tx = current.X - c.X;
                    int ty = current.Y - c.Y;
                    if (!Fits(rotated, tx, ty, used))
                    {
                        continue;
                    }

                    int dist = Math.Abs(tx - entry.X) + Math.Abs(ty - entry.Y);
                    if (dist < best)
                    {
                        best = dist;
                        bestX = tx;
                        bestY = ty;
                        found = true;
                    }
                }
            }

            if (!found)
            {
                return false;
            }

            entry.X = bestX;
            entry.Y = bestY;
            return true;
        }

        /// <summary>
        /// Turns a stack one quarter turn, keeping its top-left corner when the turned shape still fits there, otherwise shifting it to the nearest placement that still covers a cell it holds now.
        /// </summary>
        /// <returns>False when the stack is not in this inventory, the item cannot rotate, or no placement fits.</returns>
        public bool TryRotate(InventoryEntry entry)
        {
            if (entry == null || !entries.Contains(entry) || !entry.Item.CanRotate)
            {
                return false;
            }

            int turns = (entry.Rotation + 1) % 4;
            ItemCell[] shape = ItemShape.Rotate(entry.Item.Cells, turns);
            if (!Fits(shape, entry.X, entry.Y, Occupied(entry)) && !TryShiftedRotation(entry, shape))
            {
                return false;
            }

            entry.Rotation = turns;
            return true;
        }

        /// <summary>
        /// Removes a stack from the inventory.
        /// </summary>
        /// <returns>False when the stack was not in the inventory.</returns>
        public bool Remove(InventoryEntry entry)
        {
            return entry != null && entries.Remove(entry);
        }

        /// <summary>Merges stacks of the same item, filling earlier stacks first and removing emptied ones.</summary>
        public void AutoStack()
        {
            Dictionary<string, List<InventoryEntry>> groups = new Dictionary<string, List<InventoryEntry>>(StringComparer.Ordinal);
            List<string> order = new List<string>();
            foreach (InventoryEntry e in entries)
            {
                List<InventoryEntry> group;
                if (!groups.TryGetValue(e.Item.Id, out group))
                {
                    group = new List<InventoryEntry>();
                    groups[e.Item.Id] = group;
                    order.Add(e.Item.Id);
                }

                group.Add(e);
            }

            foreach (string id in order)
            {
                List<InventoryEntry> group = groups[id];
                if (group.Count < 2)
                {
                    continue;
                }

                int total = 0;
                foreach (InventoryEntry e in group)
                {
                    total += e.Count;
                }

                int limit = group[0].Item.StackLimit;
                foreach (InventoryEntry e in group)
                {
                    int take = Math.Min(limit, total);
                    e.Count = take;
                    total -= take;
                    if (take == 0)
                    {
                        entries.Remove(e);
                    }
                }
            }
        }

        /// <summary>
        /// Stacks, then lays everything out again.
        /// </summary>
        /// <returns>The stacks that did not fit; they are no longer in the inventory.</returns>
        public List<InventoryEntry> AutoSort()
        {
            AutoStack();
            return Repack();
        }

        /// <summary>
        /// Changes the capacity. Stacks that still fit where they are stay put; otherwise the inventory is stacked and repacked.
        /// </summary>
        /// <returns>The stacks that did not fit; they are removed from the inventory.</returns>
        public List<InventoryEntry> SetCapacity(int capacity)
        {
            layout = InventoryGridLayout.Create(capacity);
            if (AllEntriesValid())
            {
                return new List<InventoryEntry>();
            }

            AutoStack();
            return Repack();
        }

        private List<InventoryEntry> Repack()
        {
            List<InventoryEntry> ordered = entries
                .OrderByDescending(e => e.Item.Cells.Count)
                .ThenBy(e => e.Item.Id, StringComparer.Ordinal)
                .ThenByDescending(e => e.Count)
                .ToList();
            entries.Clear();
            List<InventoryEntry> overflow = new List<InventoryEntry>();
            HashSet<int> used = new HashSet<int>();
            foreach (InventoryEntry e in ordered)
            {
                int x;
                int y;
                int rotation;
                if (FindSpot(e.Item, used, out x, out y, out rotation))
                {
                    e.X = x;
                    e.Y = y;
                    e.Rotation = rotation;
                    entries.Add(e);
                    foreach (ItemCell c in CellsOf(e))
                    {
                        used.Add(c.Y * layout.Width + c.X);
                    }
                }
                else
                {
                    overflow.Add(e);
                }
            }

            return overflow;
        }

        private bool AllEntriesValid()
        {
            HashSet<int> used = new HashSet<int>();
            foreach (InventoryEntry e in entries)
            {
                foreach (ItemCell c in CellsOf(e))
                {
                    if (!layout.IsEnabled(c.X, c.Y))
                    {
                        return false;
                    }

                    if (!used.Add(c.Y * layout.Width + c.X))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        private HashSet<int> Occupied(InventoryEntry ignore)
        {
            HashSet<int> used = new HashSet<int>();
            foreach (InventoryEntry e in entries)
            {
                if (ReferenceEquals(e, ignore))
                {
                    continue;
                }

                foreach (ItemCell c in CellsOf(e))
                {
                    used.Add(c.Y * layout.Width + c.X);
                }
            }

            return used;
        }

        private bool Fits(ItemCell[] shape, int x, int y, HashSet<int> used)
        {
            foreach (ItemCell c in shape)
            {
                int cx = x + c.X;
                int cy = y + c.Y;
                if (!layout.IsEnabled(cx, cy))
                {
                    return false;
                }

                if (used.Contains(cy * layout.Width + cx))
                {
                    return false;
                }
            }

            return true;
        }

        private bool FindSpot(ItemDefinition item, HashSet<int> used, out int x, out int y, out int rotation)
        {
            int rotations = item.CanRotate ? 4 : 1;
            ItemCell[][] shapes = new ItemCell[rotations][];
            for (int r = 0; r < rotations; r++)
            {
                shapes[r] = ItemShape.Rotate(item.Cells, r);
            }

            for (int cy = 0; cy < layout.Rows; cy++)
            {
                for (int cx = 0; cx < layout.Width; cx++)
                {
                    for (int r = 0; r < rotations; r++)
                    {
                        if (Fits(shapes[r], cx, cy, used))
                        {
                            x = cx;
                            y = cy;
                            rotation = r;
                            return true;
                        }
                    }
                }
            }

            x = 0;
            y = 0;
            rotation = 0;
            return false;
        }
    }
}