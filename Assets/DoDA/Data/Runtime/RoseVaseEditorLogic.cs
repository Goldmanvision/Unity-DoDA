using System;
using System.Collections.Generic;

namespace DoDA.Data
{
    /// <summary>One choice in a searchable picker: an id and the label shown for it.</summary>
    public sealed class RosePickerItem
    {
        private readonly string id;
        private readonly string label;

        /// <summary>Creates a picker choice.</summary>
        public RosePickerItem(string id, string label)
        {
            this.id = id;
            this.label = label;
        }

        /// <summary>The id that is stored when the choice is picked.</summary>
        public string Id
        {
            get { return id; }
        }

        /// <summary>The text shown for the choice.</summary>
        public string Label
        {
            get { return label; }
        }
    }

    /// <summary>The value shared by a multi-object selection, or a flag that the objects differ.</summary>
    public struct RoseMixedValue
    {
        /// <summary>True when the selected objects do not all have the same value.</summary>
        public bool IsMixed;
        /// <summary>The shared value. Empty when the values are mixed or the selection is empty.</summary>
        public string Value;
    }

    /// <summary>
    /// Editor-independent logic for the ROSE and vase Inspectors: picker lists, search matching, mixed values across a selection and the combined issue flags. It has no editor code, so EditMode tests can cover it.
    /// </summary>
    public static class RoseVaseEditorLogic
    {
        /// <summary>The order in which per-flag lines are listed for a multi-object selection.</summary>
        private static readonly RoseVaseIssues[] OrderedFlags =
        {
            RoseVaseIssues.NoTarget,
            RoseVaseIssues.DifferentScene,
            RoseVaseIssues.VaseTypeNotAllowed,
            RoseVaseIssues.RulesNotLoaded,
            RoseVaseIssues.NoEvidence,
            RoseVaseIssues.NoVaseType
        };

        /// <summary>
        /// Builds one picker choice per active vase type. The label is the display name followed by the id in parentheses, or just the id when the two are equal. Empty when no rules are loaded.
        /// </summary>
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

        /// <summary>Builds one picker choice per active evidence id. Empty when no rules are loaded.</summary>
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

        /// <summary>Returns the choices that match the search text, in their original order.</summary>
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

        /// <summary>
        /// True when every word of the query appears in the choice label or id, ignoring case and underscores. An empty query matches everything.
        /// </summary>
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

        /// <summary>
        /// Compares the values of a multi-object selection. The result is mixed when any value differs. The comparison is ordinal and null counts as empty.
        /// </summary>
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

        /// <summary>
        /// Combines the target vase check with the evidence and vase type checks into one set of issue flags. The not-allowed flag is dropped when the evidence type or the vase type is missing, because that check cannot be answered then.
        /// </summary>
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

        /// <summary>
        /// Describes the issues in mask for a selection. One selected object gets its plain messages. Several get one line per flag in the form n of m selected noun: message, listing only the flags that at least one object has.
        /// </summary>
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
