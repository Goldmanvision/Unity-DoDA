using System;
using System.IO;

namespace DoDA.Data
{
    public static class RoseVaseRulesLoader
    {
        public const string RelativeAssetPath = "DoDA/Data/Generated/rose_vase_rules.json";

        public static RoseVaseRules Load(string path, out string message)
        {
            message = string.Empty;

            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                message = "The Workbench rules file was not found: " + path;
                return null;
            }

            string text;
            try
            {
                text = File.ReadAllText(path);
            }
            catch (IOException e)
            {
                message = "The Workbench rules file could not be read: " + e.Message;
                return null;
            }
            catch (UnauthorizedAccessException e)
            {
                message = "The Workbench rules file could not be read: " + e.Message;
                return null;
            }

            RoseVaseRules rules;
            if (!RoseVaseRules.TryParse(text, out rules, out message))
            {
                return null;
            }

            return rules;
        }
    }
}
