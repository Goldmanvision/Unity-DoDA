using System;
using System.Collections.Generic;
using UnityEngine;

namespace DoDA.Data
{
    /// <summary>One vase type row of rose_vase_rules.json as the JSON utility reads it.</summary>
    [Serializable]
    public class RoseVaseTypeEntry
    {
        /// <summary>Stable vase type id.</summary>
        public string vaseTypeId;
        /// <summary>Name shown in the Inspector pickers. The id is used when this is empty.</summary>
        public string displayName;
        /// <summary>Picker order key. Vase types sort by sortOrder, then by id.</summary>
        public int sortOrder;
        /// <summary>Only active vase types are used.</summary>
        public bool active;
    }

    /// <summary>One ROSE evidence row of rose_vase_rules.json.</summary>
    [Serializable]
    public class RoseEvidenceEntry
    {
        /// <summary>Evidence instance id that can be used on a ROSE.</summary>
        public string evidenceInstanceId;
        /// <summary>Only active evidence ids are used.</summary>
        public bool active;
    }

    /// <summary>One rule row of rose_vase_rules.json: a vase type that is allowed for an evidence id.</summary>
    [Serializable]
    public class RoseRuleEntry
    {
        /// <summary>The evidence id the rule applies to.</summary>
        public string evidenceInstanceId;
        /// <summary>The vase type that is allowed.</summary>
        public string vaseTypeId;
        /// <summary>Only active rules are used.</summary>
        public bool active;
    }

    /// <summary>The root object of rose_vase_rules.json.</summary>
    [Serializable]
    public class RoseVaseRulesFile
    {
        /// <summary>Export schema name. Must equal RoseVaseRules.ExpectedSchema.</summary>
        public string schema;
        /// <summary>Export contract version. Must equal RoseVaseRules.ExpectedContractVersion.</summary>
        public string contractVersion;
        /// <summary>All vase type rows.</summary>
        public RoseVaseTypeEntry[] vaseTypes;
        /// <summary>All ROSE evidence rows.</summary>
        public RoseEvidenceEntry[] roseEvidence;
        /// <summary>All rules that allow a vase type for an evidence id.</summary>
        public RoseRuleEntry[] evidenceVaseRules;
    }

    /// <summary>A validated active vase type: its id, display name and sort order.</summary>
    public sealed class RoseVaseTypeInfo
    {
        private readonly string id;
        private readonly string displayName;
        private readonly int sortOrder;

        /// <summary>Creates the vase type info.</summary>
        public RoseVaseTypeInfo(string id, string displayName, int sortOrder)
        {
            this.id = id;
            this.displayName = displayName;
            this.sortOrder = sortOrder;
        }

        /// <summary>Stable vase type id.</summary>
        public string Id
        {
            get { return id; }
        }

        /// <summary>Name shown in the Inspector pickers.</summary>
        public string DisplayName
        {
            get { return displayName; }
        }

        /// <summary>Picker order key.</summary>
        public int SortOrder
        {
            get { return sortOrder; }
        }
    }

    /// <summary>
    /// The validated ROSE and vase rules read from the Workbench export rose_vase_rules.json: which evidence ids exist and which vase types each one may be placed in. Create one with TryParse.
    /// </summary>
    public sealed class RoseVaseRules
    {
        /// <summary>The schema name the export must declare.</summary>
        public const string ExpectedSchema = "doda.rose_vase_rules";
        /// <summary>The contract version the export must declare. Any other version is refused.</summary>
        public const string ExpectedContractVersion = "2026-12-12.1";

        private readonly List<string> evidenceIds = new List<string>();
        private readonly List<RoseVaseTypeInfo> vaseTypes = new List<RoseVaseTypeInfo>();
        private readonly Dictionary<string, List<string>> allowed = new Dictionary<string, List<string>>(StringComparer.Ordinal);

        private RoseVaseRules()
        {
        }

        /// <summary>The active ROSE evidence ids, sorted by id.</summary>
        public IReadOnlyList<string> EvidenceIds
        {
            get { return evidenceIds; }
        }

        /// <summary>The active vase types in export order (sortOrder, then id).</summary>
        public IReadOnlyList<RoseVaseTypeInfo> VaseTypes
        {
            get { return vaseTypes; }
        }

        /// <summary>The active vase type ids allowed for an evidence id, sorted. Empty when the id is empty or unknown.</summary>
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

        /// <summary>
        /// Parses and validates the rules JSON. Returns false with a message and no rules when the JSON, the schema or the contract version is invalid.
        /// </summary>
        /// <remarks>
        /// Only active entries are kept. Duplicate ids are ignored, and rules that name an inactive or unknown vase type or evidence id are ignored.
        /// </remarks>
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
