using System.IO;
using DoDA.Data;
using UnityEngine;

namespace DoDA.EditorTools
{
    /// <summary>Caches the loaded Workbench rules for the Inspectors and reloads them when the rules file changes.</summary>
    public static class RoseVaseRulesCache
    {
        private static string cachedPath;
        private static long cachedTicks = -1;
        private static RoseVaseRules cachedRules;
        private static string cachedMessage = string.Empty;

        /// <summary>
        /// Returns the cached rules, reloading when the path or the file write time changed. Returns null with a message when the rules cannot be loaded. The message is empty when loading worked.
        /// </summary>
        public static RoseVaseRules Get(out string message)
        {
            string path = Path.Combine(Application.dataPath, RoseVaseRulesLoader.RelativeAssetPath);
            long ticks = File.Exists(path) ? File.GetLastWriteTimeUtc(path).Ticks : -2;
            if (path != cachedPath || ticks != cachedTicks)
            {
                cachedRules = RoseVaseRulesLoader.Load(path, out cachedMessage);
                cachedPath = path;
                cachedTicks = ticks;
            }

            message = cachedMessage;
            return cachedRules;
        }
    }
}
