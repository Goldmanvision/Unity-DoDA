using System.IO;
using DoDA.Data;
using UnityEngine;

namespace DoDA.EditorTools
{
    public static class RoseVaseRulesCache
    {
        private static string cachedPath;
        private static long cachedTicks = -1;
        private static RoseVaseRules cachedRules;
        private static string cachedMessage = string.Empty;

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
