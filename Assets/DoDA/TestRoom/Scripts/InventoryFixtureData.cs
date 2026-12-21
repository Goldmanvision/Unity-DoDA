using System;
using System.Collections.Generic;
using System.IO;
using DoDA.Data;
using DoDA.Gameplay;
using UnityEngine;

namespace DoDA.TestRoom
{
    /// <summary>
    /// Ticket 26 fixture: colored multi-cell placeholder items defined in code, plus the active items of
    /// the catalog. The catalog JSON is read directly, so the loader validation is not applied to the
    /// fixture.
    /// </summary>
    public sealed class InventoryFixtureData
    {
        /// <summary>The base capacity of the test inventory grid, in cells.</summary>
        public const int Capacity = 20;

        private readonly Dictionary<string, ItemDefinition> byId = new Dictionary<string, ItemDefinition>(StringComparer.Ordinal);
        private readonly Dictionary<string, Color> colors = new Dictionary<string, Color>(StringComparer.Ordinal);

        /// <summary>The item definitions of the fixture: the placeholders and the active catalog items.</summary>
        public readonly List<ItemDefinition> Items = new List<ItemDefinition>();
        /// <summary>The starting loadout as pairs of item id and count.</summary>
        public readonly List<KeyValuePair<string, int>> Loadout = new List<KeyValuePair<string, int>>();
        /// <summary>A short text note about the fixture; empty by default.</summary>
        public string Note = string.Empty;

        /// <summary>Finds an item definition by id. Returns false when the id is not in the fixture.</summary>
        public bool TryGet(string id, out ItemDefinition def)
        {
            return byId.TryGetValue(id, out def);
        }

        /// <summary>The display color for an item id.</summary>
        public Color ColorFor(string id)
        {
            Color c;
            if (colors.TryGetValue(id, out c))
            {
                return c;
            }

            int h = 17;
            foreach (char ch in id)
            {
                h = h * 31 + ch;
            }

            return Color.HSVToRGB((Mathf.Abs(h) % 360) / 360f, 0.55f, 0.85f);
        }

        private void Register(ItemDefinition def, Color color)
        {
            if (byId.ContainsKey(def.Id))
            {
                return;
            }

            byId[def.Id] = def;
            colors[def.Id] = color;
            Items.Add(def);
        }

        private static ItemCell[] ParseCells(string text)
        {
            string[] tokens = text.Split(';');
            ItemCell[] cells = new ItemCell[tokens.Length];
            for (int i = 0; i < tokens.Length; i++)
            {
                string[] parts = tokens[i].Split(',');
                cells[i] = new ItemCell(int.Parse(parts[0]), int.Parse(parts[1]));
            }

            return cells;
        }

        private void AddPlaceholder(string id, string name, string cellText, bool canRotate, int stackLimit, Color color)
        {
            ItemCell[] cells = ParseCells(cellText);
            ItemDefinition def = new ItemDefinition(id, name, "Placeholder for the inventory check.", cells,
                ItemShape.Width(cells), ItemShape.Height(cells), canRotate, stackLimit, null, null, 0, new ItemSlot[0], null, 0);
            Register(def, color);
        }

        private void LoadCatalog()
        {
            string path = Path.Combine(Application.dataPath, ItemCatalogLoader.RelativeAssetPath);
            if (!File.Exists(path))
            {
                Note = "Catalog file not found: " + path;
                return;
            }

            ItemCatalogFile file = JsonUtility.FromJson<ItemCatalogFile>(File.ReadAllText(path));
            if (file == null || file.items == null)
            {
                Note = "The catalog file could not be read.";
                return;
            }

            Dictionary<string, Color> known = new Dictionary<string, Color>(StringComparer.Ordinal);
            known["ITEM_TEST_JACKET"] = new Color(0.30f, 0.50f, 0.85f);
            known["ITEM_TEST_BELT"] = new Color(0.35f, 0.70f, 0.40f);
            known["ITEM_TEST_BELT_POUCH"] = new Color(0.20f, 0.70f, 0.70f);
            known["ITEM_TEST_BANDAGE"] = new Color(0.85f, 0.30f, 0.30f);

            foreach (ItemEntry e in file.items)
            {
                if (e == null || !e.active || string.IsNullOrEmpty(e.itemId) || e.footprintCells == null || e.footprintCells.Length == 0)
                {
                    continue;
                }

                ItemCell[] cells = new ItemCell[e.footprintCells.Length];
                for (int i = 0; i < cells.Length; i++)
                {
                    cells[i] = new ItemCell(e.footprintCells[i].x, e.footprintCells[i].y);
                }

                List<ItemSlot> slots = new List<ItemSlot>();
                if (e.typedSlots != null)
                {
                    foreach (ItemSlotEntry s in e.typedSlots)
                    {
                        slots.Add(new ItemSlot(s.slotType, s.count));
                    }
                }

                ItemDefinition def = new ItemDefinition(e.itemId, e.displayName, e.description, cells,
                    ItemShape.Width(cells), ItemShape.Height(cells), e.canRotate, Mathf.Max(1, e.stackLimit),
                    e.wornCategory, e.beltSubcategory, e.capacityCells, slots.ToArray(), e.weaponId, e.sortOrder, e.weightKg, e.roseEvidenceId);
                Color color;
                if (!known.TryGetValue(e.itemId, out color))
                {
                    color = ColorFor(e.itemId);
                }

                Register(def, color);
            }
        }

        /// <summary>Builds the fixture: the placeholders defined in code plus the active catalog items.</summary>
        public static InventoryFixtureData Build()
        {
            InventoryFixtureData d = new InventoryFixtureData();
            d.AddPlaceholder("PH_BAR_2", "Placeholder Bar", "0,0;1,0", true, 1, new Color(0.95f, 0.60f, 0.20f));
            d.AddPlaceholder("PH_L_3", "Placeholder L", "0,0;0,1;1,1", true, 1, new Color(0.65f, 0.40f, 0.85f));
            d.AddPlaceholder("PH_COIN", "Placeholder Coin", "0,0", false, 10, new Color(0.90f, 0.80f, 0.25f));
            d.LoadCatalog();
            d.Loadout.Add(new KeyValuePair<string, int>("ITEM_TEST_JACKET", 1));
            d.Loadout.Add(new KeyValuePair<string, int>("ITEM_TEST_BELT", 1));
            d.Loadout.Add(new KeyValuePair<string, int>("ITEM_TEST_BELT_POUCH", 1));
            d.Loadout.Add(new KeyValuePair<string, int>("ITEM_TEST_BANDAGE", 7));
            d.Loadout.Add(new KeyValuePair<string, int>("PH_L_3", 1));
            d.Loadout.Add(new KeyValuePair<string, int>("PH_BAR_2", 1));
            d.Loadout.Add(new KeyValuePair<string, int>("PH_COIN", 12));
            return d;
        }
    }
}