using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace DoDA.Data.Tests
{
    /// <summary>
    /// EditMode tests for RoseVaseEditorLogic and the vase type checks: picker lists, search filtering, mixed values, issue composition and selection messages.
    /// </summary>
    public class RoseVaseEditorLogicTests
    {
        private const string Sample =
            "{'schema':'doda.rose_vase_rules','contractVersion':'2026-12-12.1',"
            + "'vaseTypes':["
            + "{'vaseTypeId':'VASE_TABLE','displayName':'Table','sortOrder':20,'active':true},"
            + "{'vaseTypeId':'VASE_DESK','displayName':'Desk','sortOrder':10,'active':true},"
            + "{'vaseTypeId':'VASE_FILE_CABINET','displayName':'File Cabinet','sortOrder':70,'active':true},"
            + "{'vaseTypeId':'VASE_OLD','displayName':'Old','sortOrder':5,'active':false},"
            + "{'vaseTypeId':'VASE_NONAME','sortOrder':80,'active':true}],"
            + "'roseEvidence':[{'evidenceInstanceId':'EVI_SIGNED_TYPED_DOCUMENT','active':true},{'evidenceInstanceId':'EVI_HARD_DRIVE_CONTRABAND','active':true}],"
            + "'evidenceVaseRules':[{'evidenceInstanceId':'EVI_SIGNED_TYPED_DOCUMENT','vaseTypeId':'VASE_DESK','active':true}]}";

        private static RoseVaseRules Rules()
        {
            RoseVaseRules rules;
            string message;
            Assert.IsTrue(RoseVaseRules.TryParse(Sample.Replace('\'', '"'), out rules, out message), message);
            return rules;
        }

        private static readonly string[] AllowedDesk = { "VASE_DESK" };

        /// <summary>
        /// Vase type choices are in sort order and labelled with the name and the id in parentheses. Inactive types are left out.
        /// </summary>
        [Test]
        public void BuildVaseTypeItems_OrdersBySortOrder_ShowsNameWithId_SkipsInactive()
        {
            List<RosePickerItem> items = RoseVaseEditorLogic.BuildVaseTypeItems(Rules());
            Assert.AreEqual(4, items.Count);
            Assert.AreEqual("VASE_DESK", items[0].Id);
            Assert.AreEqual("Desk (VASE_DESK)", items[0].Label);
            Assert.AreEqual("VASE_TABLE", items[1].Id);
            Assert.AreEqual("Table (VASE_TABLE)", items[1].Label);
            Assert.AreEqual("VASE_FILE_CABINET", items[2].Id);
            Assert.AreEqual("File Cabinet (VASE_FILE_CABINET)", items[2].Label);
        }

        /// <summary>A vase type with no display name is labelled with its id.</summary>
        [Test]
        public void BuildVaseTypeItems_MissingDisplayName_FallsBackToId()
        {
            List<RosePickerItem> items = RoseVaseEditorLogic.BuildVaseTypeItems(Rules());
            Assert.AreEqual("VASE_NONAME", items[3].Id);
            Assert.AreEqual("VASE_NONAME", items[3].Label);
        }

        /// <summary>With no rules, both choice lists are empty.</summary>
        [Test]
        public void BuildItems_NullRules_AreEmpty()
        {
            Assert.AreEqual(0, RoseVaseEditorLogic.BuildVaseTypeItems(null).Count);
            Assert.AreEqual(0, RoseVaseEditorLogic.BuildEvidenceItems(null).Count);
        }

        /// <summary>Evidence choices list the active evidence ids in the rules order.</summary>
        [Test]
        public void BuildEvidenceItems_ListsActiveEvidenceIdsInRulesOrder()
        {
            List<RosePickerItem> items = RoseVaseEditorLogic.BuildEvidenceItems(Rules());
            Assert.AreEqual(2, items.Count);
            Assert.AreEqual("EVI_HARD_DRIVE_CONTRABAND", items[0].Id);
            Assert.AreEqual("EVI_SIGNED_TYPED_DOCUMENT", items[1].Id);
        }

        /// <summary>An empty, blank or null query keeps every choice.</summary>
        [Test]
        public void Filter_BlankQuery_ReturnsEveryItem()
        {
            List<RosePickerItem> items = RoseVaseEditorLogic.BuildVaseTypeItems(Rules());
            Assert.AreEqual(4, RoseVaseEditorLogic.Filter(items, string.Empty).Count);
            Assert.AreEqual(4, RoseVaseEditorLogic.Filter(items, "   ").Count);
            Assert.AreEqual(4, RoseVaseEditorLogic.Filter(items, null).Count);
        }

        /// <summary>Search ignores case and matches the label or the id.</summary>
        [Test]
        public void Filter_IsCaseInsensitiveAndMatchesNameOrId()
        {
            List<RosePickerItem> items = RoseVaseEditorLogic.BuildVaseTypeItems(Rules());
            List<RosePickerItem> byName = RoseVaseEditorLogic.Filter(items, "DESK");
            Assert.AreEqual(1, byName.Count);
            Assert.AreEqual("VASE_DESK", byName[0].Id);

            List<RosePickerItem> byId = RoseVaseEditorLogic.Filter(items, "vase_table");
            Assert.AreEqual(1, byId.Count);
            Assert.AreEqual("VASE_TABLE", byId[0].Id);
        }

        /// <summary>Underscores and spaces are treated alike, and every word of the query must match.</summary>
        [Test]
        public void Filter_UnderscoreAndSpaceAreEquivalent_AllWordsMustMatch()
        {
            List<RosePickerItem> items = RoseVaseEditorLogic.BuildVaseTypeItems(Rules());
            Assert.AreEqual(1, RoseVaseEditorLogic.Filter(items, "file cab").Count);
            Assert.AreEqual(1, RoseVaseEditorLogic.Filter(items, "file_cab").Count);
            Assert.AreEqual(0, RoseVaseEditorLogic.Filter(items, "table desk").Count);
        }

        /// <summary>A query with no match, or a null list, gives an empty result.</summary>
        [Test]
        public void Filter_NoMatch_IsEmpty()
        {
            List<RosePickerItem> items = RoseVaseEditorLogic.BuildVaseTypeItems(Rules());
            Assert.AreEqual(0, RoseVaseEditorLogic.Filter(items, "zzz").Count);
            Assert.AreEqual(0, RoseVaseEditorLogic.Filter(null, "desk").Count);
        }

        /// <summary>Filtering keeps the original order of the choices.</summary>
        [Test]
        public void Filter_KeepsOriginalOrder()
        {
            List<RosePickerItem> items = RoseVaseEditorLogic.BuildVaseTypeItems(Rules());
            List<RosePickerItem> all = RoseVaseEditorLogic.Filter(items, "vase");
            Assert.AreEqual(4, all.Count);
            for (int i = 0; i < all.Count; i++)
            {
                Assert.AreEqual(items[i].Id, all[i].Id);
            }
        }

        /// <summary>Equal values give that value and are not mixed.</summary>
        [Test]
        public void ResolveShared_SameValues_IsNotMixed()
        {
            RoseMixedValue r = RoseVaseEditorLogic.ResolveShared(new List<string> { "EVI_A", "EVI_A", "EVI_A" });
            Assert.IsFalse(r.IsMixed);
            Assert.AreEqual("EVI_A", r.Value);
        }

        /// <summary>Different values are mixed and the value is empty.</summary>
        [Test]
        public void ResolveShared_DifferentValues_IsMixedWithBlankValue()
        {
            RoseMixedValue r = RoseVaseEditorLogic.ResolveShared(new List<string> { "EVI_A", "EVI_B" });
            Assert.IsTrue(r.IsMixed);
            Assert.AreEqual(string.Empty, r.Value);
        }

        /// <summary>An empty or null list is not mixed.</summary>
        [Test]
        public void ResolveShared_EmptyListOrNull_IsNotMixed()
        {
            Assert.IsFalse(RoseVaseEditorLogic.ResolveShared(new List<string>()).IsMixed);
            Assert.IsFalse(RoseVaseEditorLogic.ResolveShared(null).IsMixed);
        }

        /// <summary>A null value and an empty value count as the same.</summary>
        [Test]
        public void ResolveShared_NullCountsAsBlank()
        {
            RoseMixedValue r = RoseVaseEditorLogic.ResolveShared(new List<string> { null, string.Empty });
            Assert.IsFalse(r.IsMixed);
            Assert.AreEqual(string.Empty, r.Value);
        }

        /// <summary>A null, empty or blank vase type gives NoVaseType, and a set one gives no issue.</summary>
        [Test]
        public void ValidateVaseType_BlankIsNoVaseType_SetIsNone()
        {
            Assert.AreEqual(RoseVaseIssues.NoVaseType, RoseVaseValidator.ValidateVaseType(null));
            Assert.AreEqual(RoseVaseIssues.NoVaseType, RoseVaseValidator.ValidateVaseType(string.Empty));
            Assert.AreEqual(RoseVaseIssues.NoVaseType, RoseVaseValidator.ValidateVaseType("  "));
            Assert.AreEqual(RoseVaseIssues.None, RoseVaseValidator.ValidateVaseType("VASE_DESK"));
        }

        /// <summary>NoVaseType takes the next free value, 32, and the older flags keep their values.</summary>
        [Test]
        public void NoVaseType_IsNextFreeFlag_AndExistingValuesAreUnchanged()
        {
            Assert.AreEqual(1, (int)RoseVaseIssues.NoTarget);
            Assert.AreEqual(2, (int)RoseVaseIssues.DifferentScene);
            Assert.AreEqual(4, (int)RoseVaseIssues.VaseTypeNotAllowed);
            Assert.AreEqual(8, (int)RoseVaseIssues.RulesNotLoaded);
            Assert.AreEqual(16, (int)RoseVaseIssues.NoEvidence);
            Assert.AreEqual(32, (int)RoseVaseIssues.NoVaseType);
        }

        /// <summary>NoVaseType has exactly one message, which says no vase type is set.</summary>
        [Test]
        public void Messages_NoVaseTypeHasOneMessage()
        {
            string[] result = RoseVaseMessages.Describe(RoseVaseIssues.NoVaseType);
            Assert.AreEqual(1, result.Length);
            StringAssert.Contains("No vase type is set", result[0]);
        }

        /// <summary>A blank vase type on a valid link gives only NoVaseType.</summary>
        [Test]
        public void Compose_BlankVaseType_ReportsOnlyNoVaseType()
        {
            Assert.AreEqual(RoseVaseIssues.NoVaseType, RoseVaseEditorLogic.ComposeIssues(true, true, string.Empty, AllowedDesk, "EVI_X"));
        }

        /// <summary>A vase type that is set but not on the allowed list still gives VaseTypeNotAllowed.</summary>
        [Test]
        public void Compose_SetButNotAllowedVaseType_StillReportsNotAllowed()
        {
            Assert.AreEqual(RoseVaseIssues.VaseTypeNotAllowed, RoseVaseEditorLogic.ComposeIssues(true, true, "VASE_TABLE", AllowedDesk, "EVI_X"));
        }

        /// <summary>With no evidence type, the not-allowed flag is dropped and only NoEvidence remains.</summary>
        [Test]
        public void Compose_NoEvidence_StillSuppressesNotAllowed()
        {
            Assert.AreEqual(RoseVaseIssues.NoEvidence, RoseVaseEditorLogic.ComposeIssues(true, true, "VASE_TABLE", AllowedDesk, string.Empty));
        }

        /// <summary>With no target vase, only NoTarget is reported.</summary>
        [Test]
        public void Compose_NoTarget_IgnoresVaseType()
        {
            Assert.AreEqual(RoseVaseIssues.NoTarget, RoseVaseEditorLogic.ComposeIssues(false, false, string.Empty, AllowedDesk, "EVI_X"));
        }

        /// <summary>With no rules and a blank vase type, both RulesNotLoaded and NoVaseType are reported.</summary>
        [Test]
        public void Compose_RulesNotLoadedWithBlankVaseType_ReportsBoth()
        {
            Assert.AreEqual(RoseVaseIssues.RulesNotLoaded | RoseVaseIssues.NoVaseType, RoseVaseEditorLogic.ComposeIssues(true, true, string.Empty, null, "EVI_X"));
        }

        /// <summary>One selected object gets the same messages as RoseVaseMessages.Describe.</summary>
        [Test]
        public void DescribeSelection_SingleItem_MatchesDescribe()
        {
            string[] expected = RoseVaseMessages.Describe(RoseVaseIssues.VaseTypeNotAllowed);
            string[] actual = RoseVaseEditorLogic.DescribeSelection(new List<RoseVaseIssues> { RoseVaseIssues.VaseTypeNotAllowed }, ~RoseVaseIssues.RulesNotLoaded, "ROSEs");
            CollectionAssert.AreEqual(expected, actual);
        }

        /// <summary>Several selected objects give one line per issue with an n of m count.</summary>
        [Test]
        public void DescribeSelection_Several_CountsPerIssue()
        {
            List<RoseVaseIssues> list = new List<RoseVaseIssues> { RoseVaseIssues.VaseTypeNotAllowed, RoseVaseIssues.VaseTypeNotAllowed, RoseVaseIssues.None };
            string[] lines = RoseVaseEditorLogic.DescribeSelection(list, ~RoseVaseIssues.RulesNotLoaded, "ROSEs");
            Assert.AreEqual(1, lines.Length);
            Assert.AreEqual("2 of 3 selected ROSEs: " + RoseVaseMessages.Describe(RoseVaseIssues.VaseTypeNotAllowed)[0], lines[0]);
        }

        /// <summary>The mask limits which flags are reported.</summary>
        [Test]
        public void DescribeSelection_MaskLimitsTheFlagsReported()
        {
            List<RoseVaseIssues> list = new List<RoseVaseIssues> { RoseVaseIssues.RulesNotLoaded, RoseVaseIssues.NoEvidence };
            string[] lines = RoseVaseEditorLogic.DescribeSelection(list, RoseVaseIssues.RulesNotLoaded, "ROSEs");
            Assert.AreEqual(1, lines.Length);
            StringAssert.StartsWith("1 of 2 selected ROSEs:", lines[0]);
        }

        /// <summary>A selection with no issues, or a null selection, gives no lines.</summary>
        [Test]
        public void DescribeSelection_NoIssues_IsEmpty()
        {
            List<RoseVaseIssues> list = new List<RoseVaseIssues> { RoseVaseIssues.None, RoseVaseIssues.None };
            Assert.AreEqual(0, RoseVaseEditorLogic.DescribeSelection(list, ~RoseVaseIssues.RulesNotLoaded, "ROSEs").Length);
            Assert.AreEqual(0, RoseVaseEditorLogic.DescribeSelection(null, ~RoseVaseIssues.RulesNotLoaded, "ROSEs").Length);
        }

        /// <summary>
        /// The rules file in the project lists vase types in sort order, each with a display name, and every label contains its id.
        /// </summary>
        [Test]
        public void RealRulesCopy_ListsVaseTypesInSortOrderWithNames()
        {
            string path = Path.Combine(Application.dataPath, RoseVaseRulesLoader.RelativeAssetPath);
            string message;
            RoseVaseRules rules = RoseVaseRulesLoader.Load(path, out message);
            Assert.IsNotNull(rules, message);
            Assert.Greater(rules.VaseTypes.Count, 0);
            for (int i = 0; i < rules.VaseTypes.Count; i++)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(rules.VaseTypes[i].DisplayName));
                if (i > 0)
                {
                    Assert.LessOrEqual(rules.VaseTypes[i - 1].SortOrder, rules.VaseTypes[i].SortOrder);
                }
            }

            foreach (RosePickerItem item in RoseVaseEditorLogic.BuildVaseTypeItems(rules))
            {
                StringAssert.Contains(item.Id, item.Label);
            }
        }
    }
}
