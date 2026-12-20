using System;
using System.Collections.Generic;
using UnityEngine;

namespace DoDA.Data
{
    /// <summary>One footprint cell of an item as written in item_catalog.json: a zero-based column x and row y.</summary>
    [Serializable]
    public class ItemCellEntry
    {
        /// <summary>Zero-based column of the cell.</summary>
        public int x;
        /// <summary>Zero-based row of the cell.</summary>
        public int y;
    }

    /// <summary>One typed slot an item offers, as written in item_catalog.json.</summary>
    [Serializable]
    public class ItemSlotEntry
    {
        /// <summary>The slot type.</summary>
        public string slotType;
        /// <summary>How many slots of this type the item offers. Must be at least 1.</summary>
        public int count;
    }

    /// <summary>
    /// One item row of item_catalog.json as the JSON utility reads it, before validation. ItemCatalog.TryParse validates it and builds an ItemDefinition.
    /// </summary>
    [Serializable]
    public class ItemEntry
    {
        /// <summary>Stable item id. Required and unique.</summary>
        public string itemId;
        /// <summary>Name shown to the player. The item id is used when this is empty.</summary>
        public string displayName;
        /// <summary>Description text of the item.</summary>
        public string description;
        /// <summary>Cells the item covers, with no repeats and no negative values. At least one is required.</summary>
        public ItemCellEntry[] footprintCells;
        /// <summary>
        /// Footprint width in cells as exported. ItemCatalog works the width out from footprintCells and does not read this value.
        /// </summary>
        public int footprintWidth;
        /// <summary>
        /// Footprint height in cells as exported. ItemCatalog works the height out from footprintCells and does not read this value.
        /// </summary>
        public int footprintHeight;
        /// <summary>Whether the item can be rotated in a grid.</summary>
        public bool canRotate;
        /// <summary>Maximum quantity in one stack. Must be at least 1.</summary>
        public int stackLimit;
        /// <summary>Worn category when the item is worn, otherwise empty.</summary>
        public string wornCategory;
        /// <summary>Belt sub-category for belt items, otherwise empty.</summary>
        public string beltSubcategory;
        /// <summary>Inventory capacity in cells that the item provides. Must not be negative.</summary>
        public int capacityCells;
        /// <summary>Typed slots the item offers. May be empty.</summary>
        public ItemSlotEntry[] typedSlots;
        /// <summary>Id of the weapon this item represents, or empty.</summary>
        public string weaponId;
        /// <summary>Position in the export order. Items sort by sortOrder, then by id.</summary>
        public int sortOrder;
        /// <summary>Only active items are put into the catalog. Inactive items are still validated.</summary>
        public bool active;
        /// <summary>Weight in kilograms. Must not be negative. Information only: there is no weight limit (Ticket 29).</summary>
        public float weightKg;
        /// <summary>The evidence type this item represents as a ROSE, or empty (Ticket 29).</summary>
        public string roseEvidenceId;
    }

    /// <summary>The root object of item_catalog.json.</summary>
    [Serializable]
    public class ItemCatalogFile
    {
        /// <summary>Export schema name. Must equal ItemCatalog.ExpectedSchema.</summary>
        public string schema;
        /// <summary>Export contract version. Must equal ItemCatalog.ExpectedContractVersion.</summary>
        public string contractVersion;
        /// <summary>All item rows, active and inactive.</summary>
        public ItemEntry[] items;
    }

    /// <summary>One validated footprint cell: a zero-based column X and row Y.</summary>
    public struct ItemCell
    {
        /// <summary>Zero-based column of the cell.</summary>
        public readonly int X;
        /// <summary>Zero-based row of the cell.</summary>
        public readonly int Y;

        /// <summary>Creates a cell at column x and row y.</summary>
        public ItemCell(int x, int y)
        {
            X = x;
            Y = y;
        }
    }

    /// <summary>One validated typed slot: a slot type and how many slots of that type the item offers.</summary>
    public struct ItemSlot
    {
        /// <summary>The slot type.</summary>
        public readonly string SlotType;
        /// <summary>How many slots of this type the item offers.</summary>
        public readonly int Count;

        /// <summary>Creates a typed slot.</summary>
        public ItemSlot(string slotType, int count)
        {
            SlotType = slotType;
            Count = count;
        }
    }

    /// <summary>
    /// The validated, read-only definition of one item: footprint, stack limit, worn data, weight and ROSE link. ItemCatalog.TryParse builds it, and the inventory code shares it.
    /// </summary>
    public sealed class ItemDefinition
    {
        /// <summary>Creates a definition from validated values. The weight defaults to 0 and the ROSE link to none.</summary>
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

        /// <summary>Stable item id.</summary>
        public string Id { get; private set; }
        /// <summary>Name shown to the player.</summary>
        public string DisplayName { get; private set; }
        /// <summary>Description text of the item.</summary>
        public string Description { get; private set; }
        /// <summary>Footprint cells as authored.</summary>
        public IReadOnlyList<ItemCell> Cells { get; private set; }
        /// <summary>Footprint width in cells, worked out from the cells.</summary>
        public int Width { get; private set; }
        /// <summary>Footprint height in cells, worked out from the cells.</summary>
        public int Height { get; private set; }
        /// <summary>Whether the item can be rotated in a grid.</summary>
        public bool CanRotate { get; private set; }
        /// <summary>Maximum quantity in one stack.</summary>
        public int StackLimit { get; private set; }
        /// <summary>Worn category, or null when the item is not worn.</summary>
        public string WornCategory { get; private set; }
        /// <summary>Belt sub-category, or null.</summary>
        public string BeltSubcategory { get; private set; }
        /// <summary>Inventory capacity in cells that the item provides.</summary>
        public int CapacityCells { get; private set; }
        /// <summary>Typed slots the item offers.</summary>
        public IReadOnlyList<ItemSlot> TypedSlots { get; private set; }
        /// <summary>Id of the weapon this item represents, or null.</summary>
        public string WeaponId { get; private set; }
        /// <summary>Export order key.</summary>
        public int SortOrder { get; private set; }
        /// <summary>Weight in kilograms. Information only: there is no weight limit (Ticket 29).</summary>
        public float WeightKg { get; private set; }
        /// <summary>The evidence type this item represents as a ROSE, or null (Ticket 29).</summary>
        public string RoseEvidenceId { get; private set; }
    }

    /// <summary>
    /// The validated item catalog read from the Workbench export item_catalog.json. It holds the active items in export order and finds them by id. Create one with TryParse.
    /// </summary>
    public sealed class ItemCatalog
    {
        /// <summary>The schema name the export must declare.</summary>
        public const string ExpectedSchema = "doda.item_catalog";
        /// <summary>The contract version the export must declare. Any other version is refused.</summary>
        public const string ExpectedContractVersion = "2026-12-19.1";
        private const int MaxReportedProblems = 8;

        private readonly List<ItemDefinition> items = new List<ItemDefinition>();
        private readonly Dictionary<string, ItemDefinition> byId = new Dictionary<string, ItemDefinition>(StringComparer.Ordinal);

        private ItemCatalog()
        {
        }

        /// <summary>The active items in export order (sortOrder, then id).</summary>
        public IReadOnlyList<ItemDefinition> Items
        {
            get { return items; }
        }

        /// <summary>Finds an item by id. Returns false for an empty or unknown id.</summary>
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

        /// <summary>Joins the first problems into one message and counts the rest.</summary>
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

        /// <summary>Validates one entry. Each failure adds a problem, and the result is null when any problem was added.</summary>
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

        /// <summary>
        /// Parses and validates the export JSON and collects all item problems into one message. Returns false with a message and no catalog when the JSON, the schema, the contract version or any item is invalid.
        /// </summary>
        /// <remarks>Inactive items are validated but are not added to the catalog.</remarks>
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