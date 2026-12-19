using System;
using System.Collections.Generic;
using UnityEngine;

namespace DoDA.Data
{
    [Serializable]
    public class ItemCellEntry
    {
        public int x;
        public int y;
    }

    [Serializable]
    public class ItemSlotEntry
    {
        public string slotType;
        public int count;
    }

    [Serializable]
    public class ItemEntry
    {
        public string itemId;
        public string displayName;
        public string description;
        public ItemCellEntry[] footprintCells;
        public int footprintWidth;
        public int footprintHeight;
        public bool canRotate;
        public int stackLimit;
        public string wornCategory;
        public string beltSubcategory;
        public int capacityCells;
        public ItemSlotEntry[] typedSlots;
        public string weaponId;
        public int sortOrder;
        public bool active;
        public float weightKg;
        public string roseEvidenceId;
    }

    [Serializable]
    public class ItemCatalogFile
    {
        public string schema;
        public string contractVersion;
        public ItemEntry[] items;
    }

    public struct ItemCell
    {
        public readonly int X;
        public readonly int Y;

        public ItemCell(int x, int y)
        {
            X = x;
            Y = y;
        }
    }

    public struct ItemSlot
    {
        public readonly string SlotType;
        public readonly int Count;

        public ItemSlot(string slotType, int count)
        {
            SlotType = slotType;
            Count = count;
        }
    }

    public sealed class ItemDefinition
    {
        public ItemDefinition(
            string id, string displayName, string description, ItemCell[] cells, int width, int height,
            bool canRotate, int stackLimit, string wornCategory, string beltSubcategory, int capacityCells,
            ItemSlot[] typedSlots, string weaponId, int sortOrder, float weightKg = 0f, string roseEvidenceId = null)
        {
            Id = id;
            DisplayName = displayName;
            Description = description;
            Cells = cells;
            Width = width;
            Height = height;
            CanRotate = canRotate;
            StackLimit = stackLimit;
            WornCategory = wornCategory;
            BeltSubcategory = beltSubcategory;
            CapacityCells = capacityCells;
            TypedSlots = typedSlots;
            WeaponId = weaponId;
            SortOrder = sortOrder;
            WeightKg = weightKg;
            RoseEvidenceId = roseEvidenceId;
        }

        public string Id { get; private set; }
        public string DisplayName { get; private set; }
        public string Description { get; private set; }
        public IReadOnlyList<ItemCell> Cells { get; private set; }
        public int Width { get; private set; }
        public int Height { get; private set; }
        public bool CanRotate { get; private set; }
        public int StackLimit { get; private set; }
        public string WornCategory { get; private set; }
        public string BeltSubcategory { get; private set; }
        public int CapacityCells { get; private set; }
        public IReadOnlyList<ItemSlot> TypedSlots { get; private set; }
        public string WeaponId { get; private set; }
        public int SortOrder { get; private set; }
        // Ticket 29: kilograms. Information only; there is no weight limit.
        public float WeightKg { get; private set; }
        // Ticket 29: the ROSE evidence type this item represents, or null.
        public string RoseEvidenceId { get; private set; }
    }

    public sealed class ItemCatalog
    {
        public const string ExpectedSchema = "doda.item_catalog";
        public const string ExpectedContractVersion = "2026-12-19.1";
        private const int MaxReportedProblems = 8;

        private readonly List<ItemDefinition> items = new List<ItemDefinition>();
        private readonly Dictionary<string, ItemDefinition> byId = new Dictionary<string, ItemDefinition>(StringComparer.Ordinal);

        private ItemCatalog()
        {
        }

        // Active items in export order (sortOrder, then id).
        public IReadOnlyList<ItemDefinition> Items
        {
            get { return items; }
        }

        public bool TryGetItem(string id, out ItemDefinition item)
        {
            item = null;
            return !string.IsNullOrEmpty(id) && byId.TryGetValue(id, out item);
        }

        private static int CompareItems(ItemDefinition a, ItemDefinition b)
        {
            int c = a.SortOrder.CompareTo(b.SortOrder);
            return c != 0 ? c : string.CompareOrdinal(a.Id, b.Id);
        }

        private static string Describe(List<string> problems)
        {
            int shown = Math.Min(problems.Count, MaxReportedProblems);
            string text = "The Workbench item catalog has " + problems.Count + " problem(s): " + string.Join("; ", problems.GetRange(0, shown).ToArray());
            if (problems.Count > shown)
            {
                text += "; and " + (problems.Count - shown) + " more";
            }

            return text;
        }

        private static ItemDefinition Build(ItemEntry e, string label, List<string> problems)
        {
            int before = problems.Count;
            ItemCell[] cells = new ItemCell[0];
            int width = 0;
            int height = 0;

            if (e.footprintCells == null || e.footprintCells.Length == 0)
            {
                problems.Add(label + " has no footprint cells");
            }
            else
            {
                HashSet<string> seenCells = new HashSet<string>(StringComparer.Ordinal);
                cells = new ItemCell[e.footprintCells.Length];
                for (int i = 0; i < e.footprintCells.Length; i++)
                {
                    ItemCellEntry c = e.footprintCells[i];
                    if (c == null || c.x < 0 || c.y < 0)
                    {
                        problems.Add(label + " has a negative or missing footprint cell");
                        break;
                    }

                    if (!seenCells.Add(c.x + "," + c.y))
                    {
                        problems.Add(label + " repeats a footprint cell");
                        break;
                    }

                    cells[i] = new ItemCell(c.x, c.y);
                    width = Math.Max(width, c.x + 1);
                    height = Math.Max(height, c.y + 1);
                }
            }

            if (e.stackLimit < 1)
            {
                problems.Add(label + " has a stackLimit below 1");
            }

            if (e.capacityCells < 0)
            {
                problems.Add(label + " has a negative capacityCells");
            }

            if (e.weightKg < 0f || float.IsNaN(e.weightKg))
            {
                problems.Add(label + " has a negative or invalid weightKg");
            }

            List<ItemSlot> slots = new List<ItemSlot>();
            if (e.typedSlots != null)
            {
                foreach (ItemSlotEntry s in e.typedSlots)
                {
                    if (s == null || string.IsNullOrEmpty(s.slotType) || s.count < 1)
                    {
                        problems.Add(label + " has a typed slot without a type or with a count below 1");
                        break;
                    }

                    slots.Add(new ItemSlot(s.slotType, s.count));
                }
            }

            if (problems.Count > before)
            {
                return null;
            }

            string name = string.IsNullOrWhiteSpace(e.displayName) ? e.itemId : e.displayName;
            return new ItemDefinition(
                e.itemId, name, e.description, cells, width, height, e.canRotate, e.stackLimit,
                string.IsNullOrEmpty(e.wornCategory) ? null : e.wornCategory,
                string.IsNullOrEmpty(e.beltSubcategory) ? null : e.beltSubcategory,
                e.capacityCells, slots.ToArray(),
                string.IsNullOrEmpty(e.weaponId) ? null : e.weaponId,
                e.sortOrder, e.weightKg,
                string.IsNullOrEmpty(e.roseEvidenceId) ? null : e.roseEvidenceId);
        }

        public static bool TryParse(string json, out ItemCatalog catalog, out string message)
        {
            catalog = null;
            message = string.Empty;

            if (string.IsNullOrWhiteSpace(json))
            {
                message = "The Workbench item catalog is empty.";
                return false;
            }

            ItemCatalogFile file;
            try
            {
                file = JsonUtility.FromJson<ItemCatalogFile>(json);
            }
            catch (ArgumentException e)
            {
                message = "The Workbench item catalog is not valid JSON: " + e.Message;
                return false;
            }

            if (file == null || file.schema != ExpectedSchema)
            {
                message = "The Workbench item catalog is not a " + ExpectedSchema + " export.";
                return false;
            }

            if (file.contractVersion != ExpectedContractVersion)
            {
                message = "The Workbench item catalog has contract version " + file.contractVersion + " but " + ExpectedContractVersion + " is expected.";
                return false;
            }

            List<string> problems = new List<string>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            List<ItemDefinition> built = new List<ItemDefinition>();
            if (file.items != null)
            {
                for (int i = 0; i < file.items.Length; i++)
                {
                    ItemEntry entry = file.items[i];
                    if (entry == null || string.IsNullOrEmpty(entry.itemId))
                    {
                        problems.Add("item " + (i + 1) + " has no itemId");
                        continue;
                    }

                    if (!seen.Add(entry.itemId))
                    {
                        problems.Add("duplicate itemId " + entry.itemId);
                        continue;
                    }

                    ItemDefinition definition = Build(entry, entry.itemId, problems);
                    if (definition != null && entry.active)
                    {
                        built.Add(definition);
                    }
                }
            }

            if (problems.Count > 0)
            {
                message = Describe(problems);
                return false;
            }

            built.Sort(CompareItems);
            ItemCatalog result = new ItemCatalog();
            foreach (ItemDefinition d in built)
            {
                result.items.Add(d);
                result.byId[d.Id] = d;
            }

            catalog = result;
            return true;
        }
    }
}