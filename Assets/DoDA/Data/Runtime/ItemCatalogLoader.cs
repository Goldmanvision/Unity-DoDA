using System;
using System.IO;

namespace DoDA.Data
{
    public static class ItemCatalogLoader
    {
        public const string RelativeAssetPath = "DoDA/Data/Generated/item_catalog.json";

        public static ItemCatalog Load(string path, out string message)
        {
            message = string.Empty;

            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                message = "The Workbench item catalog file was not found: " + path;
                return null;
            }

            string text;
            try
            {
                text = File.ReadAllText(path);
            }
            catch (IOException e)
            {
                message = "The Workbench item catalog file could not be read: " + e.Message;
                return null;
            }
            catch (UnauthorizedAccessException e)
            {
                message = "The Workbench item catalog file could not be read: " + e.Message;
                return null;
            }

            ItemCatalog catalog;
            if (!ItemCatalog.TryParse(text, out catalog, out message))
            {
                return null;
            }

            return catalog;
        }
    }
}