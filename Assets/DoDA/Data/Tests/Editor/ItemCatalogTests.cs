using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace DoDA.Data.Tests
{
    /// <summary>
    /// EditMode tests for ItemCatalog, ItemCatalogLoader and ItemCatalogStore: parsing, validation, ordering and keeping the last valid catalog.
    /// </summary>
    public class ItemCatalogTests
    {
        private const string OneCell = "[{\"x\":0,\"y\":0}]";

        private static string Item(string id, string cells, int stack, bool active, int sort, int capacity)
        {
            return "{\"itemId\":\"" + id + "\",\"displayName\":\"Name " + id + "\",\"description\":\"d\","
                + "\"footprintCells\":" + cells + ",\"canRotate\":true,\"stackLimit\":" + stack + ","
                + "\"capacityCells\":" + capacity + ",\"typedSlots\":[],\"sortOrder\":" + sort
                + ",\"active\":" + (active ? "true" : "false") + "}";
        }

        private static string Valid(string id, int sort)
        {
            return Item(id, OneCell, 1, true, sort, 0);
        }

        private static string Catalog(params string[] items)
        {
            return "{\"schema\":\"doda.item_catalog\",\"contractVersion\":\"2026-12-19.1\",\"items\":[" + string.Join(",", items) + "]}";
        }

        private static void AssertFails(string json, string expectedText)
        {
            ItemCatalog catalog;
            string message;
            Assert.IsFalse(ItemCatalog.TryParse(json, out catalog, out message));
            Assert.IsNull(catalog);
            StringAssert.Contains(expectedText, message);
        }

        /// <summary>Items come out sorted by sortOrder, then by id.</summary>
        [Test]
        public void ValidCatalog_ParsesAndSortsBySortOrderThenId()
        {
            ItemCatalog catalog;
            string message;
            string json = Catalog(Valid("ITEM_B", 2), Valid("ITEM_C", 1), Valid("ITEM_A", 2));
            Assert.IsTrue(ItemCatalog.TryParse(json, out catalog, out message), message);
            Assert.AreEqual(3, catalog.Items.Count);
            Assert.AreEqual("ITEM_C", catalog.Items[0].Id);
            Assert.AreEqual("ITEM_A", catalog.Items[1].Id);
            Assert.AreEqual("ITEM_B", catalog.Items[2].Id);
        }

        /// <summary>Inactive items are not in the catalog and cannot be found by id.</summary>
        [Test]
        public void InactiveItems_AreLeftOut()
        {
            ItemCatalog catalog;
            string message;
            string json = Catalog(Valid("ITEM_A", 1), Item("ITEM_OFF", OneCell, 1, false, 2, 0));
            Assert.IsTrue(ItemCatalog.TryParse(json, out catalog, out message), message);
            Assert.AreEqual(1, catalog.Items.Count);
            ItemDefinition found;
            Assert.IsFalse(catalog.TryGetItem("ITEM_OFF", out found));
        }

        /// <summary>Width and height are worked out from the footprint cells.</summary>
        [Test]
        public void Footprint_WidthAndHeight_AreComputedFromCells()
        {
            ItemCatalog catalog;
            string message;
            string cells = "[{\"x\":0,\"y\":0},{\"x\":1,\"y\":0},{\"x\":1,\"y\":1},{\"x\":1,\"y\":2}]";
            Assert.IsTrue(ItemCatalog.TryParse(Catalog(Item("ITEM_L", cells, 1, true, 1, 0)), out catalog, out message), message);
            Assert.AreEqual(2, catalog.Items[0].Width);
            Assert.AreEqual(3, catalog.Items[0].Height);
            Assert.AreEqual(4, catalog.Items[0].Cells.Count);
        }

        /// <summary>Worn category, belt sub-category, capacity, weapon id, typed slots and canRotate are read.</summary>
        [Test]
        public void TypedSlotsAndLinks_AreRead()
        {
            ItemCatalog catalog;
            string message;
            string json = "{\"schema\":\"doda.item_catalog\",\"contractVersion\":\"2026-12-19.1\",\"items\":[{\"itemId\":\"ITEM_H\",\"displayName\":\"Holster\","
                + "\"description\":\"\",\"footprintCells\":" + OneCell + ",\"canRotate\":false,\"stackLimit\":1,\"wornCategory\":\"BELT\","
                + "\"beltSubcategory\":\"HOLSTER\",\"capacityCells\":3,\"typedSlots\":[{\"slotType\":\"HOLSTER\",\"count\":1}],"
                + "\"weaponId\":\"WPN_X\",\"sortOrder\":1,\"active\":true}]}";
            Assert.IsTrue(ItemCatalog.TryParse(json, out catalog, out message), message);
            ItemDefinition item = catalog.Items[0];
            Assert.AreEqual("BELT", item.WornCategory);
            Assert.AreEqual("HOLSTER", item.BeltSubcategory);
            Assert.AreEqual(3, item.CapacityCells);
            Assert.AreEqual("WPN_X", item.WeaponId);
            Assert.AreEqual(1, item.TypedSlots.Count);
            Assert.AreEqual("HOLSTER", item.TypedSlots[0].SlotType);
            Assert.IsFalse(item.CanRotate);
        }

        /// <summary>A missing worn category and weapon id read as null.</summary>
        [Test]
        public void EmptyAndBlankWornFields_BecomeNull()
        {
            ItemCatalog catalog;
            string message;
            Assert.IsTrue(ItemCatalog.TryParse(Catalog(Valid("ITEM_A", 1)), out catalog, out message), message);
            Assert.IsNull(catalog.Items[0].WornCategory);
            Assert.IsNull(catalog.Items[0].WeaponId);
        }

        /// <summary>A different schema name is refused.</summary>
        [Test]
        public void WrongSchema_Fails()
        {
            AssertFails("{\"schema\":\"doda.other\",\"contractVersion\":\"2026-12-19.1\",\"items\":[]}", "doda.item_catalog");
        }

        /// <summary>A different contract version is refused.</summary>
        [Test]
        public void WrongContractVersion_Fails()
        {
            AssertFails("{\"schema\":\"doda.item_catalog\",\"contractVersion\":\"2026-01-01.1\",\"items\":[]}", "contract version");
        }

        /// <summary>Blank text is refused.</summary>
        [Test]
        public void EmptyJson_Fails()
        {
            AssertFails("   ", "empty");
        }

        /// <summary>Text that is not JSON is refused with a message and no catalog.</summary>
        [Test]
        public void InvalidJson_Fails()
        {
            ItemCatalog catalog;
            string message;
            Assert.IsFalse(ItemCatalog.TryParse("{ not json", out catalog, out message));
            Assert.IsNull(catalog);
            Assert.IsNotEmpty(message);
        }

        /// <summary>A repeated item id is refused, and the message names the id.</summary>
        [Test]
        public void DuplicateIds_FailAndNameTheId()
        {
            AssertFails(Catalog(Valid("ITEM_A", 1), Valid("ITEM_A", 2)), "duplicate itemId ITEM_A");
        }

        /// <summary>An item with no id is refused.</summary>
        [Test]
        public void MissingItemId_Fails()
        {
            string noId = "{\"displayName\":\"x\",\"footprintCells\":" + OneCell + ",\"stackLimit\":1,\"active\":true}";
            AssertFails(Catalog(noId), "no itemId");
        }

        /// <summary>An item with no footprint cells is refused.</summary>
        [Test]
        public void EmptyFootprint_Fails()
        {
            AssertFails(Catalog(Item("ITEM_A", "[]", 1, true, 1, 0)), "no footprint cells");
        }

        /// <summary>A footprint that repeats a cell is refused.</summary>
        [Test]
        public void RepeatedFootprintCell_Fails()
        {
            AssertFails(Catalog(Item("ITEM_A", "[{\"x\":0,\"y\":0},{\"x\":0,\"y\":0}]", 1, true, 1, 0)), "repeats a footprint cell");
        }

        /// <summary>A footprint cell with a negative position is refused.</summary>
        [Test]
        public void NegativeFootprintCell_Fails()
        {
            AssertFails(Catalog(Item("ITEM_A", "[{\"x\":-1,\"y\":0}]", 1, true, 1, 0)), "negative");
        }

        /// <summary>A stack limit below 1 is refused.</summary>
        [Test]
        public void StackLimitBelowOne_Fails()
        {
            AssertFails(Catalog(Item("ITEM_A", OneCell, 0, true, 1, 0)), "stackLimit");
        }

        /// <summary>A negative capacity is refused.</summary>
        [Test]
        public void NegativeCapacity_Fails()
        {
            AssertFails(Catalog(Item("ITEM_A", OneCell, 1, true, 1, -1)), "capacityCells");
        }

        /// <summary>Problems in several items are all counted in one message.</summary>
        [Test]
        public void SeveralProblems_AreAllReported()
        {
            ItemCatalog catalog;
            string message;
            string json = Catalog(Item("ITEM_A", "[]", 0, true, 1, 0), Valid("ITEM_B", 2), Valid("ITEM_B", 3));
            Assert.IsFalse(ItemCatalog.TryParse(json, out catalog, out message));
            StringAssert.Contains("3 problem(s)", message);
        }

        /// <summary>Lookup finds an exact id and misses unknown, null and different-case ids.</summary>
        [Test]
        public void TryGetItem_FindsAndMisses()
        {
            ItemCatalog catalog;
            string message;
            Assert.IsTrue(ItemCatalog.TryParse(Catalog(Valid("ITEM_A", 1)), out catalog, out message), message);
            ItemDefinition item;
            Assert.IsTrue(catalog.TryGetItem("ITEM_A", out item));
            Assert.AreEqual("Name ITEM_A", item.DisplayName);
            Assert.IsFalse(catalog.TryGetItem("ITEM_Z", out item));
            Assert.IsFalse(catalog.TryGetItem(null, out item));
            Assert.IsFalse(catalog.TryGetItem("item_a", out item));
        }

        /// <summary>The loader returns null with a not-found message for a missing file.</summary>
        [Test]
        public void Loader_MissingFile_ReturnsNullAndMessage()
        {
            string message;
            ItemCatalog catalog = ItemCatalogLoader.Load(Path.Combine(Path.GetTempPath(), "doda_no_such_item_catalog.json"), out message);
            Assert.IsNull(catalog);
            StringAssert.Contains("not found", message);
        }

        /// <summary>A new store has no catalog.</summary>
        [Test]
        public void Store_StartsEmpty()
        {
            Assert.IsNull(new ItemCatalogStore().Current);
        }

        /// <summary>A failed reload leaves the previous catalog in place.</summary>
        [Test]
        public void Store_KeepsLastValidCatalog_WhenReloadFails()
        {
            ItemCatalogStore store = new ItemCatalogStore();
            string message;
            Assert.IsTrue(store.TryReloadFromJson(Catalog(Valid("ITEM_A", 1)), out message), message);
            ItemCatalog first = store.Current;
            Assert.IsFalse(store.TryReloadFromJson(Catalog(Valid("ITEM_A", 1), Valid("ITEM_A", 2)), out message));
            Assert.IsNotEmpty(message);
            Assert.AreSame(first, store.Current);
            Assert.AreEqual(1, store.Current.Items.Count);
        }

        /// <summary>A successful reload replaces the catalog.</summary>
        [Test]
        public void Store_ReplacesCatalog_WhenReloadSucceeds()
        {
            ItemCatalogStore store = new ItemCatalogStore();
            string message;
            Assert.IsTrue(store.TryReloadFromJson(Catalog(Valid("ITEM_A", 1)), out message), message);
            Assert.IsTrue(store.TryReloadFromJson(Catalog(Valid("ITEM_A", 1), Valid("ITEM_B", 2)), out message), message);
            Assert.AreEqual(2, store.Current.Items.Count);
        }

        /// <summary>
        /// The item_catalog.json in the project loads with at least one item. The test is ignored when the file has not been copied in.
        /// </summary>
        [Test]
        public void ShippedExport_LoadsWhenPresent()
        {
            string path = Path.Combine(Application.dataPath, ItemCatalogLoader.RelativeAssetPath);
            if (!File.Exists(path))
            {
                Assert.Ignore("The Workbench item catalog has not been copied into the project.");
            }

            string message;
            ItemCatalog catalog = ItemCatalogLoader.Load(path, out message);
            Assert.IsNotNull(catalog, message);
            Assert.Greater(catalog.Items.Count, 0);
        }

        /// <summary>weightKg and roseEvidenceId are read into the definition (Ticket 29).</summary>
        [Test]
        public void WeightKgAndRoseEvidenceIdParse()
        {
            string json = "{\"schema\":\"doda.item_catalog\",\"contractVersion\":\"2026-12-19.1\",\"items\":[{\"itemId\":\"ITEM_W\",\"displayName\":\"W\",\"description\":\"\",\"footprintCells\":[{\"x\":0,\"y\":0}],\"footprintWidth\":1,\"footprintHeight\":1,\"canRotate\":false,\"stackLimit\":1,\"capacityCells\":0,\"typedSlots\":[],\"sortOrder\":1,\"weightKg\":0.7,\"roseEvidenceId\":\"EVI_X\",\"active\":true}]}";
            ItemCatalog catalog;
            string message;
            Assert.IsTrue(ItemCatalog.TryParse(json, out catalog, out message), message);
            ItemDefinition def;
            Assert.IsTrue(catalog.TryGetItem("ITEM_W", out def));
            Assert.AreEqual(0.7f, def.WeightKg, 0.0001f);
            Assert.AreEqual("EVI_X", def.RoseEvidenceId);
        }
    }
}