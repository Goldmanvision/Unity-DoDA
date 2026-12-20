using System;
using System.Collections.Generic;
using System.Linq;
using DoDA.Data;

namespace DoDA.Gameplay
{
    /// <summary>The outcome of a loadout change: whether it worked, a message, and the items that no longer fit.</summary>
    public sealed class LoadoutResult
    {
        /// <summary>True when the change was made.</summary>
        public bool Ok;
        /// <summary>A short text that says what happened or why nothing changed.</summary>
        public string Message = string.Empty;
        /// <summary>The items, with how many of each, that did not fit after the change and were dropped.</summary>
        public readonly List<KeyValuePair<ItemDefinition, int>> Dropped = new List<KeyValuePair<ItemDefinition, int>>();
    }

    /// <summary>
    /// Worn items and the grid they feed. The grid capacity is the base capacity plus the capacity of the worn items.
    /// </summary>
    /// <remarks>
    /// GDD-947. There is one slot per worn category and one per belt sub-category. Whether a pouch needs a belt is open.
    /// When a change leaves items that do not fit, everything is laid out again, largest footprint first, and the rest is returned as dropped.
    /// </remarks>
    public sealed class Loadout
    {
        private readonly Dictionary<string, ItemDefinition> worn = new Dictionary<string, ItemDefinition>(StringComparer.Ordinal);
        private Inventory grid;

        /// <summary>Creates a loadout with nothing worn and a grid of the base capacity, which is at least 0.</summary>
        public Loadout(int baseCapacity)
        {
            BaseCapacity = Math.Max(0, baseCapacity);
            grid = new Inventory(BaseCapacity);
        }

        /// <summary>The grid capacity before any worn item adds to it.</summary>
        public int BaseCapacity { get; private set; }

        /// <summary>
        /// The grid the carried items sit in. It can be replaced by a new Inventory when a change forces a full re-layout, so do not keep a reference to it.
        /// </summary>
        public Inventory Grid
        {
            get { return grid; }
        }

        /// <summary>The capacity added by the worn items.</summary>
        public int WornCapacity
        {
            get
            {
                int total = 0;
                foreach (ItemDefinition d in worn.Values)
                {
                    total += Math.Max(0, d.CapacityCells);
                }

                return total;
            }
        }

        /// <summary>The base capacity plus the capacity of the worn items.</summary>
        public int TotalCapacity
        {
            get { return BaseCapacity + WornCapacity; }
        }

        /// <summary>
        /// The kilograms carried: grid stacks times their count, plus the worn items. Information only; there is no weight limit.
        /// </summary>
        /// <remarks>Added for Ticket 29.</remarks>
        public float TotalWeightKg
        {
            get
            {
                float total = 0f;
                foreach (InventoryEntry e in Grid.Entries)
                {
                    total += e.Item.WeightKg * e.Count;
                }

                foreach (KeyValuePair<string, ItemDefinition> w in WornItems())
                {
                    total += w.Value.WeightKg;
                }

                return total;
            }
        }

        /// <summary>
        /// The slot an item is worn in: its worn category, or BELT: plus its belt sub-category. Null when it cannot be worn.
        /// </summary>
        public static string SlotKeyOf(ItemDefinition def)
        {
            if (def == null)
            {
                return null;
            }

            if (!string.IsNullOrEmpty(def.WornCategory))
            {
                return def.WornCategory;
            }

            if (!string.IsNullOrEmpty(def.BeltSubcategory))
            {
                return "BELT:" + def.BeltSubcategory;
            }

            return null;
        }

        /// <summary>The item worn in the given slot, or null when the slot is empty.</summary>
        public ItemDefinition WornIn(string slotKey)
        {
            ItemDefinition d;
            return slotKey != null && worn.TryGetValue(slotKey, out d) ? d : null;
        }

        /// <summary>The worn items with their slot keys, sorted by slot key.</summary>
        public List<KeyValuePair<string, ItemDefinition>> WornItems()
        {
            return worn.OrderBy(p => p.Key, StringComparer.Ordinal).ToList();
        }

        /// <summary>A deep copy of the loadout, including a copy of the grid. Used to preview changes.</summary>
        public Loadout Clone()
        {
            Loadout copy = new Loadout(BaseCapacity);
            foreach (KeyValuePair<string, ItemDefinition> p in worn)
            {
                copy.worn[p.Key] = p.Value;
            }

            copy.grid = grid.Clone();
            return copy;
        }

        /// <summary>
        /// Moves one item from a grid stack into its worn slot and puts a previously worn item in that slot back into the grid.
        /// </summary>
        /// <returns>Ok is false when the stack is not in the grid or the item cannot be worn. Items that no longer fit are listed in Dropped.</returns>
        public LoadoutResult Wear(InventoryEntry entry)
        {
            LoadoutResult r = new LoadoutResult();
            if (IndexOf(entry) < 0)
            {
                r.Message = "Select an item in the grid first.";
                return r;
            }

            ItemDefinition def = entry.Item;
            string key = SlotKeyOf(def);
            if (key == null)
            {
                r.Message = def.DisplayName + " cannot be worn.";
                return r;
            }

            ItemDefinition previous = WornIn(key);
            if (entry.Count > 1)
            {
                entry.Count--;
            }
            else
            {
                grid.Remove(entry);
            }

            worn[key] = def;
            Reflow(previous, r);
            r.Ok = true;
            r.Message = "Wearing " + def.DisplayName + (previous != null ? " (replaced " + previous.DisplayName + ")" : string.Empty)
                + ". Capacity " + TotalCapacity + ".";
            return r;
        }

        /// <summary>
        /// Takes the item off the given slot and puts it back into the grid.
        /// </summary>
        /// <returns>Ok is false when nothing is worn there. Items that no longer fit are listed in Dropped.</returns>
        public LoadoutResult Unequip(string slotKey)
        {
            LoadoutResult r = new LoadoutResult();
            ItemDefinition def = WornIn(slotKey);
            if (def == null)
            {
                r.Message = "Nothing is worn there.";
                return r;
            }

            worn.Remove(slotKey);
            Reflow(def, r);
            r.Ok = true;
            r.Message = "Unequipped " + def.DisplayName + ". Capacity " + TotalCapacity + ".";
            return r;
        }

        /// <summary>
        /// Changes the base capacity and lays the grid out again if stacks no longer fit.
        /// </summary>
        /// <returns>Items that no longer fit are listed in Dropped.</returns>
        public LoadoutResult SetBaseCapacity(int value)
        {
            LoadoutResult r = new LoadoutResult();
            BaseCapacity = Math.Max(0, value);
            Reflow(null, r);
            r.Ok = true;
            r.Message = "Base capacity " + BaseCapacity + ". Capacity " + TotalCapacity + ".";
            return r;
        }

        /// <summary>Shows what Wear would do, on a copy, without changing the loadout.</summary>
        public LoadoutResult PreviewWear(InventoryEntry entry)
        {
            int index = IndexOf(entry);
            Loadout copy = Clone();
            return copy.Wear(index >= 0 ? copy.grid.Entries[index] : null);
        }

        /// <summary>Shows what Unequip would do, on a copy, without changing the loadout.</summary>
        public LoadoutResult PreviewUnequip(string slotKey)
        {
            return Clone().Unequip(slotKey);
        }

        /// <summary>Shows what SetBaseCapacity would do, on a copy, without changing the loadout.</summary>
        public LoadoutResult PreviewBaseCapacity(int value)
        {
            return Clone().SetBaseCapacity(value);
        }

        private int IndexOf(InventoryEntry entry)
        {
            if (entry == null)
            {
                return -1;
            }

            for (int i = 0; i < grid.Entries.Count; i++)
            {
                if (ReferenceEquals(grid.Entries[i], entry))
                {
                    return i;
                }
            }

            return -1;
        }

        private List<KeyValuePair<ItemDefinition, int>> Snapshot()
        {
            List<KeyValuePair<ItemDefinition, int>> list = new List<KeyValuePair<ItemDefinition, int>>();
            foreach (InventoryEntry e in grid.Entries)
            {
                list.Add(new KeyValuePair<ItemDefinition, int>(e.Item, e.Count));
            }

            return list;
        }

        // Applies the new total capacity and puts one item back into the grid if asked. If anything does not fit,
        // the whole grid is laid out again from the snapshot, largest footprint first, and the leftovers are reported.
        private void Reflow(ItemDefinition addBack, LoadoutResult result)
        {
            int newCapacity = BaseCapacity + WornCapacity;
            List<KeyValuePair<ItemDefinition, int>> snapshot = Snapshot();
            List<InventoryEntry> overflow = grid.SetCapacity(newCapacity);
            int left = addBack != null ? grid.Add(addBack, 1) : 0;
            if (overflow.Count == 0 && left == 0)
            {
                return;
            }

            if (addBack != null)
            {
                snapshot.Add(new KeyValuePair<ItemDefinition, int>(addBack, 1));
            }

            List<KeyValuePair<ItemDefinition, int>> ordered = snapshot
                .OrderByDescending(p => p.Key.Cells.Count)
                .ThenBy(p => p.Key.Id, StringComparer.Ordinal)
                .ThenByDescending(p => p.Value)
                .ToList();
            Inventory rebuilt = new Inventory(newCapacity);
            foreach (KeyValuePair<ItemDefinition, int> p in ordered)
            {
                int notPlaced = rebuilt.Add(p.Key, p.Value);
                if (notPlaced > 0)
                {
                    result.Dropped.Add(new KeyValuePair<ItemDefinition, int>(p.Key, notPlaced));
                }
            }

            grid = rebuilt;
        }
    }
}