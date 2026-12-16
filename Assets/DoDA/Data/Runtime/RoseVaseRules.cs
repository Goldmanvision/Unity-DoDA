using System;
using System.Collections.Generic;
using UnityEngine;

namespace DoDA.Data
{
    [Serializable]
    public class RoseVaseTypeEntry
    {
        public string vaseTypeId;
        public string displayName;
        public int sortOrder;
        public bool active;
    }

    [Serializable]
    public class RoseEvidenceEntry
    {
        public string evidenceInstanceId;
        public bool active;
    }

    [Serializable]
    public class RoseRuleEntry
    {
        public string evidenceInstanceId;
        public string vaseTypeId;
        public bool active;
    }

    [Serializable]
    public class RoseVaseRulesFile
    {
        public string schema;
        public string contractVersion;
        public RoseVaseTypeEntry[] vaseTypes;
        public RoseEvidenceEntry[] roseEvidence;
        public RoseRuleEntry[] evidenceVaseRules;
    }

    public sealed class RoseVaseTypeInfo
    {
        private readonly string id;
        private readonly string displayName;
        private readonly int sortOrder;

        public RoseVaseTypeInfo(string id, string displayName, int sortOrder)
        {
            this.id = id;
            this.displayName = displayName;
            this.sortOrder = sortOrder;
        }

        public string Id
        {
            get { return id; }
        }

        public string DisplayName
        {
            get { return displayName; }
        }

        public int SortOrder
        {
            get { return sortOrder; }
        }
    }

    public sealed class RoseVaseRules
    {
        public const string ExpectedSchema = "doda.rose_vase_rules";
        public const string ExpectedContractVersion = "2026-12-12.1";

        private readonly List<string> evidenceIds = new List<string>();
        private readonly List<RoseVaseTypeInfo> vaseTypes = new List<RoseVaseTypeInfo>();
        private readonly Dictionary<string, List<string>> allowed = new Dictionary<string, List<string>>(StringComparer.Ordinal);

        private RoseVaseRules()
        {
        }

        public IReadOnlyList<string> EvidenceIds
        {
            get { return evidenceIds; }
        }

        // Active vase types in export sort order (sortOrder, then id).
        public IReadOnlyList<RoseVaseTypeInfo> VaseTypes
        {
            get { return vaseTypes; }
        }

        public IReadOnlyCollection<string> GetAllowedVaseTypeIds(string evidenceInstanceId)
        {
            List<string> list;
            if (!string.IsNullOrEmpty(evidenceInstanceId) && allowed.TryGetValue(evidenceInstanceId, out list))
            {
                return list;
            }

            return new string[0];
        }

        private static int CompareVaseTypes(RoseVaseTypeInfo a, RoseVaseTypeInfo b)
        {
            int c = a.SortOrder.CompareTo(b.SortOrder);
            return c != 0 ? c : string.CompareOrdinal(a.Id, b.Id);
        }

        public static bool TryParse(string json, out RoseVaseRules rules, out string message)
        {
            rules = null;
            message = string.Empty;

            if (string.IsNullOrWhiteSpace(json))
            {
                message = "The Workbench rules file is empty.";
                return false;
            }

            RoseVaseRulesFile file;
            try
            {
                file = JsonUtility.FromJson<RoseVaseRulesFile>(json);
            }
            catch (ArgumentException e)
            {
                message = "The Workbench rules file is not valid JSON: " + e.Message;
                return false;
            }

            if (file == null || file.schema != ExpectedSchema)
            {
                message = "The Workbench rules file is not a " + ExpectedSchema + " export.";
                return false;
            }

            if (file.contractVersion != ExpectedContractVersion)
            {
                message = "The Workbench rules file has contract version " + file.contractVersion + " but " + ExpectedContractVersion + " is expected.";
                return false;
            }

            HashSet<string> activeVases = new HashSet<string>(StringComparer.Ordinal);
            List<RoseVaseTypeInfo> vaseInfos = new List<RoseVaseTypeInfo>();
            if (file.vaseTypes != null)
            {
                foreach (RoseVaseTypeEntry v in file.vaseTypes)
                {
                    if (v != null && v.active && !string.IsNullOrEmpty(v.vaseTypeId) && activeVases.Add(v.vaseTypeId))
                    {
                        string name = string.IsNullOrWhiteSpace(v.displayName) ? v.vaseTypeId : v.displayName;
                        vaseInfos.Add(new RoseVaseTypeInfo(v.vaseTypeId, name, v.sortOrder));
                    }
                }
            }

            vaseInfos.Sort(CompareVaseTypes);

            RoseVaseRules result = new RoseVaseRules();
            result.vaseTypes.AddRange(vaseInfos);

            if (file.roseEvidence != null)
            {
                foreach (RoseEvidenceEntry e in file.roseEvidence)
                {
                    if (e != null && e.active && !string.IsNullOrEmpty(e.evidenceInstanceId) && !result.allowed.ContainsKey(e.evidenceInstanceId))
                    {
                        result.evidenceIds.Add(e.evidenceInstanceId);
                        result.allowed[e.evidenceInstanceId] = new List<string>();
                    }
                }
            }

            if (file.evidenceVaseRules != null)
            {
                foreach (RoseRuleEntry r in file.evidenceVaseRules)
                {
                    List<string> list;
                    if (r != null && r.active && activeVases.Contains(r.vaseTypeId) && result.allowed.TryGetValue(r.evidenceInstanceId, out list) && !list.Contains(r.vaseTypeId))
                    {
                        list.Add(r.vaseTypeId);
                    }
                }
            }

            result.evidenceIds.Sort(StringComparer.Ordinal);
            foreach (List<string> list in result.allowed.Values)
            {
                list.Sort(StringComparer.Ordinal);
            }

            rules = result;
            return true;
        }
    }
}
