using System;
using System.IO;

namespace DoDA.Data
{
    /// <summary>Reads the ROSE and vase rules file from disk and parses it.</summary>
    public static class RoseVaseRulesLoader
    {
        /// <summary>Relative path of the generated rules file, which is the Workbench export copied into the project.</summary>
        public const string RelativeAssetPath = "DoDA/Data/Generated/rose_vase_rules.json";

        /// <summary>
        /// Reads and parses the rules file. Returns null with a message when the file is missing, cannot be read or is invalid.
        /// </summary>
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
