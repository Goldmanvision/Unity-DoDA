namespace DoDA.Data
{
    // Holds the last valid item catalog. A reload that fails keeps the previous catalog.
    public sealed class ItemCatalogStore
    {
        private ItemCatalog current;

        public ItemCatalog Current
        {
            get { return current; }
        }

        public bool TryReloadFromJson(string json, out string message)
        {
            ItemCatalog parsed;
            if (!ItemCatalog.TryParse(json, out parsed, out message))
            {
                return false;
            }

            current = parsed;
            return true;
        }

        public bool TryReloadFromFile(string path, out string message)
        {
            ItemCatalog loaded = ItemCatalogLoader.Load(path, out message);
            if (loaded == null)
            {
                return false;
            }

            current = loaded;
            return true;
        }
    }
}