namespace DoDA.Data
{
    /// <summary>Holds the last valid item catalog. A reload that fails keeps the previous catalog.</summary>
    public sealed class ItemCatalogStore
    {
        private ItemCatalog current;

        /// <summary>The last valid catalog, or null before the first successful load.</summary>
        public ItemCatalog Current
        {
            get { return current; }
        }

        /// <summary>
        /// Replaces the current catalog with one parsed from JSON text. Returns false with a message and keeps the previous catalog when the text is invalid.
        /// </summary>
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

        /// <summary>
        /// Replaces the current catalog with one read from a file. Returns false with a message and keeps the previous catalog when the file is missing or invalid.
        /// </summary>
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