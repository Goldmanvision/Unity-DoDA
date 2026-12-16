using System;
using System.Collections.Generic;

namespace DoDA.Data
{
    public sealed class RosePickerItem
    {
        private readonly string id;
        private readonly string label;

        public RosePickerItem(string id, string label)
        {
            this.id = id;
            this.label = label;
        }

        public string Id
        {
            get { return id; }
        }

        public string Label
        {
            get { return label; }
        }
    }

    public struct RoseMixedValue
    {
        public bool IsMixed;
        public string Value;
    }

    public static class RoseVaseEditorLogic
    {
        private static readonly RoseVaseIssues[] OrderedFlags =
        {
            RoseVaseIssues.NoTarget,
            RoseVaseIssues.DifferentScene,
            RoseVaseIssues.VaseTypeNotAllowed,
            RoseVaseIssues.RulesNotLoaded,
            RoseVaseIssues.NoEvidence,
            RoseVaseIssues.NoVaseType
        };

        public static List<RosePickerItem> BuildVaseTypeItems(RoseVaseRules rules)
        {
            List<RosePickerItem> list = new List<RosePickerItem>();
            if (rules == null)
            {
                return list;
            }

            foreach (RoseVaseTypeInfo t in rules.VaseTypes)
            {
                string label = string.Equals(t.DisplayName, t.Id, StringComparison.Ordinal) ? t.Id : t.DisplayName + " (" + t.Id + ")";
                list.Add(new RosePickerItem(t.Id, label));
            }

            return list;
        }

        public static List<RosePickerItem> BuildEvidenceItems(RoseVaseRules rules)
        {
            List<RosePickerItem> list = new List<RosePickerItem>();
            if (rules == null)
            {
                return list;
            }

            foreach (string id in rules.EvidenceIds)
            {
                list.Add(new RosePickerItem(id, id));
            }

            return list;
        }

        public static List<RosePickerItem> Filter(IList<RosePickerItem> items, string query)
        {
            List<RosePickerItem> result = new List<RosePickerItem>();
            if (items == null)
            {
                return result;
            }

            foreach (RosePickerItem item in items)
            {
                if (Matches(item, query))
                {
                    result.Add(item);
                }
            }

            return result;
        }

        public static bool Matches(RosePickerItem item, string query)
        {
            if (item == null)
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(query))
            {
                return true;
            }

            string haystack = Normalize(item.Label + " " + item.Id);
            string[] tokens = Normalize(query).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string token in tokens)
            {
                if (haystack.IndexOf(token, StringComparison.Ordinal) < 0)
                {
                    return false;
                }
            }

            return true;
        }

        private static string Normalize(string s)
        {
            return (s ?? string.Empty).Replace('_', ' ').ToLowerInvariant();
        }

        public static RoseMixedValue ResolveShared(IList<string> values)
        {
            RoseMixedValue result;
            result.IsMixed = false;
            result.Value = string.Empty;

            if (values == null || values.Count == 0)
            {
                return result;
            }

            string first = values[0] ?? string.Empty;
            for (int i = 1; i < values.Count; i++)
            {
                if (!string.Equals(first, values[i] ?? string.Empty, StringComparison.Ordinal))
                {
                    result.IsMixed = true;
                    return result;
                }
            }

            result.Value = first;
            return result;
        }

        public static RoseVaseIssues ComposeIssues(
            bool hasTarget,
            bool sameScene,
            string vaseTypeId,
            IReadOnlyCollection<string> allowedVaseTypeIds,
            string evidenceInstanceId)
        {
            RoseVaseIssues issues = RoseVaseValidator.Validate(hasTarget, sameScene, vaseTypeId, allowedVaseTypeIds)
                | RoseVaseValidator.ValidateEvidence(evidenceInstanceId);

            if (hasTarget)
            {
                issues |= RoseVaseValidator.ValidateVaseType(vaseTypeId);
            }

            if ((issues & (RoseVaseIssues.NoEvidence | RoseVaseIssues.NoVaseType)) != 0)
            {
                issues &= ~RoseVaseIssues.VaseTypeNotAllowed;
            }

            return issues;
        }

        public static string[] DescribeSelection(IList<RoseVaseIssues> perItem, RoseVaseIssues mask, string noun)
        {
            if (perItem == null || perItem.Count == 0)
            {
                return new string[0];
            }

            if (perItem.Count == 1)
            {
                return RoseVaseMessages.Describe(perItem[0] & mask);
            }

            List<string> lines = new List<string>();
            foreach (RoseVaseIssues flag in OrderedFlags)
            {
                if ((mask & flag) == 0)
                {
                    continue;
                }

                int count = 0;
                foreach (RoseVaseIssues issues in perItem)
                {
                    if ((issues & flag) != 0)
                    {
                        count++;
                    }
                }

                if (count > 0)
                {
                    string[] text = RoseVaseMessages.Describe(flag);
                    lines.Add(count + " of " + perItem.Count + " selected " + noun + ": " + text[0]);
                }
            }

            return lines.ToArray();
        }
    }
}
