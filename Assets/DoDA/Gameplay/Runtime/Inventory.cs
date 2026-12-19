using System;
using System.Collections.Generic;
using System.Linq;
using DoDA.Data;

namespace DoDA.Gameplay
{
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

        public ItemDefinition Item { get; private set; }
        public int Count { get; internal set; }
        public int X { get; internal set; }
        public int Y { get; internal set; }

        // Quarter turns, 0 to 3.
        public int Rotation { get; internal set; }
    }

    // Inventory rules (GDD-946): footprints with rotation, one stack per footprint with a per-item
    // stack limit, a grid sized from the capacity, repack first and report what does not fit.
    // Placement scans rows from the top and columns from the left, trying rotations in order, and the
    // first fit wins. Auto-sort puts the largest footprint first, then the item ID. There is no weight limit.
    public sealed class Inventory
    {
        private readonly List<InventoryEntry> entries = new List<InventoryEntry>();
        private InventoryGridLayout layout;

        public Inventory(int capacity)
        {
            layout = InventoryGridLayout.Create(capacity);
        }

        // Ticket 30: an inventory with a given layout, such as an exact rectangle for a vase return grid.
        public Inventory(InventoryGridLayout layout)
        {
            if (layout == null)
            {
                throw new ArgumentNullException("layout");
            }

            this.layout = layout;
        }

        public InventoryGridLayout Layout
        {
            get { return layout; }
        }

        public int Capacity
        {
            get { return layout.Capacity; }
        }

        public IReadOnlyList<InventoryEntry> Entries
        {
            get { return entries; }
        }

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

        public ItemCell[] CellsOf(InventoryEntry entry)
        {
            ItemCell[] shape = ItemShape.Rotate(entry.Item.Cells, entry.Rotation);
            for (int i = 0; i < shape.Length; i++)
            {
                shape[i] = new ItemCell(shape[i].X + entry.X, shape[i].Y + entry.Y);
            }

            return shape;
        }

        // Adds items, topping up existing stacks first, then placing new stacks.
        // Returns how many items did not fit.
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

        // Turns the entry one quarter turn, keeping its top-left corner, if it still fits.
        // Same rotation, nearest placement whose footprint covers the given cell. Used for click-to-move.
        public bool CanMove(InventoryEntry entry, int x, int y)
        {
            if (entry == null || !entries.Contains(entry))
            {
                return false;
            }

            ItemCell[] shape = ItemShape.Rotate(entry.Item.Cells, entry.Rotation);
            return Fits(shape, x, y, Occupied(entry));
        }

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

        // A deep copy: the same capacity and the same stacks in the same places and order. Used to preview changes.
        public Inventory Clone()
        {
            Inventory copy = new Inventory(layout);
            foreach (InventoryEntry e in entries)
            {
                copy.entries.Add(new InventoryEntry(e.Item, e.Count, e.X, e.Y, e.Rotation));
            }

            return copy;
        }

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

        public bool Remove(InventoryEntry entry)
        {
            return entry != null && entries.Remove(entry);
        }

        // Merges stacks of the same item, filling earlier stacks first and removing emptied ones.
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

        // Stacks, then lays everything out again. Returns the entries that did not fit.
        public List<InventoryEntry> AutoSort()
        {
            AutoStack();
            return Repack();
        }

        // Changes the capacity. Entries that still fit where they are stay put. Otherwise the inventory is
        // stacked and repacked, and the entries that do not fit are returned (and removed from the inventory).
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