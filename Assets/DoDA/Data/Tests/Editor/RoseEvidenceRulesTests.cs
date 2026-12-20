using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace DoDA.Data.Tests
{
    /// <summary>
    /// EditMode tests for RoseVaseRules, RoseVaseRulesLoader, the evidence field of RoseObject and the evidence checks of RoseVaseValidator.
    /// </summary>
    public class RoseEvidenceRulesTests
    {
        private const string Sample =
            "{'schema':'doda.rose_vase_rules','contractVersion':'2026-12-12.1',"
            + "'vaseTypes':[{'vaseTypeId':'VASE_A','active':true},{'vaseTypeId':'VASE_B','active':true},{'vaseTypeId':'VASE_C','active':false},{'vaseTypeId':'VASE_D','active':true}],"
            + "'roseEvidence':[{'evidenceInstanceId':'EVI_1','active':true},{'evidenceInstanceId':'EVI_2','active':false}],"
            + "'evidenceVaseRules':["
            + "{'evidenceInstanceId':'EVI_1','vaseTypeId':'VASE_B','active':true},"
            + "{'evidenceInstanceId':'EVI_1','vaseTypeId':'VASE_A','active':true},"
            + "{'evidenceInstanceId':'EVI_1','vaseTypeId':'VASE_C','active':true},"
            + "{'evidenceInstanceId':'EVI_1','vaseTypeId':'VASE_D','active':false},"
            + "{'evidenceInstanceId':'EVI_2','vaseTypeId':'VASE_A','active':true}]}";

        private GameObject go;
        private string tempPath;

        [TearDown]
        public void TearDown()
        {
            if (go != null)
            {
                UnityEngine.Object.DestroyImmediate(go);
            }

            if (tempPath != null && File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }
        }

        private static string Json(string text)
        {
            return text.Replace('\'', '"');
        }

        [Test]
        public void TryParse_Sample_KeepsOnlyActiveRulesOfActiveEvidenceAndVases()
        {
            RoseVaseRules rules;
            string message;
            Assert.IsTrue(RoseVaseRules.TryParse(Json(Sample), out rules, out message), message);
            Assert.AreEqual(1, rules.EvidenceIds.Count);
            Assert.AreEqual("EVI_1", rules.EvidenceIds[0]);

            List<string> allowed = new List<string>(rules.GetAllowedVaseTypeIds("EVI_1"));
            Assert.AreEqual(2, allowed.Count);
            Assert.AreEqual("VASE_A", allowed[0]);
            Assert.AreEqual("VASE_B", allowed[1]);
        }

        [Test]
        public void GetAllowed_InactiveUnknownOrBlankEvidence_IsEmptyNotNull()
        {
            RoseVaseRules rules;
            string message;
            Assert.IsTrue(RoseVaseRules.TryParse(Json(Sample), out rules, out message), message);
            Assert.AreEqual(0, rules.GetAllowedVaseTypeIds("EVI_2").Count);
            Assert.AreEqual(0, rules.GetAllowedVaseTypeIds("EVI_9").Count);
            Assert.AreEqual(0, rules.GetAllowedVaseTypeIds(string.Empty).Count);
            Assert.AreEqual(0, rules.GetAllowedVaseTypeIds(null).Count);
        }

        [Test]
        public void TryParse_EmptyText_Fails()
        {
            RoseVaseRules rules;
            string message;
            Assert.IsFalse(RoseVaseRules.TryParse("  ", out rules, out message));
            Assert.IsNull(rules);
            Assert.IsNotEmpty(message);
        }

        [Test]
        public void TryParse_BadJson_Fails()
        {
            RoseVaseRules rules;
            string message;
            Assert.IsFalse(RoseVaseRules.TryParse("this is not json", out rules, out message));
            Assert.IsNull(rules);
            Assert.IsNotEmpty(message);
        }

        [Test]
        public void TryParse_WrongContractVersion_FailsAndNamesExpectedVersion()
        {
            RoseVaseRules rules;
            string message;
            string text = Json(Sample).Replace("2026-12-12.1", "2099-01-01.1");
            Assert.IsFalse(RoseVaseRules.TryParse(text, out rules, out message));
            Assert.IsNull(rules);
            StringAssert.Contains(RoseVaseRules.ExpectedContractVersion, message);
        }

        [Test]
        public void TryParse_WrongSchema_Fails()
        {
            RoseVaseRules rules;
            string message;
            string text = Json(Sample).Replace("doda.rose_vase_rules", "something.else");
            Assert.IsFalse(RoseVaseRules.TryParse(text, out rules, out message));
            Assert.IsNull(rules);
        }

        [Test]
        public void Loader_MissingFile_ReturnsNullWithMessage()
        {
            string message;
            RoseVaseRules rules = RoseVaseRulesLoader.Load(Path.Combine(Path.GetTempPath(), "doda_missing_rules.json"), out message);
            Assert.IsNull(rules);
            Assert.IsNotEmpty(message);
        }

        [Test]
        public void Loader_ValidFile_Loads()
        {
            tempPath = Path.GetTempFileName();
            File.WriteAllText(tempPath, Json(Sample));
            string message;
            RoseVaseRules rules = RoseVaseRulesLoader.Load(tempPath, out message);
            Assert.IsNotNull(rules, message);
            Assert.AreEqual(2, rules.GetAllowedVaseTypeIds("EVI_1").Count);
        }

        [Test]
        public void Loader_BadFile_ReturnsNullWithMessage()
        {
            tempPath = Path.GetTempFileName();
            File.WriteAllText(tempPath, "not json at all");
            string message;
            Assert.IsNull(RoseVaseRulesLoader.Load(tempPath, out message));
            Assert.IsNotEmpty(message);
        }

        [Test]
        public void RealRulesCopy_InProject_Loads()
        {
            string path = Path.Combine(Application.dataPath, RoseVaseRulesLoader.RelativeAssetPath);
            Assert.IsTrue(File.Exists(path), "Rules copy missing: " + path);
            string message;
            RoseVaseRules rules = RoseVaseRulesLoader.Load(path, out message);
            Assert.IsNotNull(rules, message);
            Assert.Greater(rules.EvidenceIds.Count, 0);
        }

        [Test]
        public void RoseObject_EvidenceDefaultIsEmpty()
        {
            go = new GameObject("rose");
            RoseObject rose = go.AddComponent<RoseObject>();
            Assert.AreEqual(string.Empty, rose.EvidenceInstanceId);
        }

        [Test]
        public void RoseObject_SerializedFieldNameIsEvidenceInstanceId()
        {
            go = new GameObject("rose");
            RoseObject rose = go.AddComponent<RoseObject>();
            SerializedProperty p = new SerializedObject(rose).FindProperty("evidenceInstanceId");
            Assert.IsNotNull(p);
            Assert.AreEqual(SerializedPropertyType.String, p.propertyType);
        }

        [Test]
        public void ValidateEvidence_BlankIsNoEvidence()
        {
            Assert.AreEqual(RoseVaseIssues.NoEvidence, RoseVaseValidator.ValidateEvidence(null));
            Assert.AreEqual(RoseVaseIssues.NoEvidence, RoseVaseValidator.ValidateEvidence(string.Empty));
            Assert.AreEqual(RoseVaseIssues.NoEvidence, RoseVaseValidator.ValidateEvidence("   "));
        }

        [Test]
        public void ValidateEvidence_SetIsNone()
        {
            Assert.AreEqual(RoseVaseIssues.None, RoseVaseValidator.ValidateEvidence("EVI_1"));
        }

        [Test]
        public void Messages_NoEvidenceHasOneMessage_NoneHasZero()
        {
            Assert.AreEqual(1, RoseVaseMessages.Describe(RoseVaseIssues.NoEvidence).Length);
            Assert.AreEqual(0, RoseVaseMessages.Describe(RoseVaseIssues.None).Length);
        }

        [Test]
        public void Validate_AllowedAndDisallowedVaseTypeForSampleEvidence()
        {
            RoseVaseRules rules;
            string message;
            Assert.IsTrue(RoseVaseRules.TryParse(Json(Sample), out rules, out message), message);
            IReadOnlyCollection<string> allowed = rules.GetAllowedVaseTypeIds("EVI_1");
            Assert.AreEqual(RoseVaseIssues.None, RoseVaseValidator.Validate(true, true, "VASE_A", allowed));
            Assert.AreEqual(RoseVaseIssues.VaseTypeNotAllowed, RoseVaseValidator.Validate(true, true, "VASE_C", allowed));
        }
    }
}
