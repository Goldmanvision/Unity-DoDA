using NUnit.Framework;

namespace DoDA.Data.Tests
{
    /// <summary>EditMode tests for RoseVaseValidator.Validate, the target vase check.</summary>
    public class RoseVaseValidatorTests
    {
        private static readonly string[] Allowed = { "doda.vase.urn", "doda.vase.planter" };

        /// <summary>A target in the same scene with an allowed vase type gives no issues.</summary>
        [Test]
        public void ValidLink_HasNoIssues()
        {
            RoseVaseIssues result = RoseVaseValidator.Validate(true, true, "doda.vase.urn", Allowed);
            Assert.AreEqual(RoseVaseIssues.None, result);
        }

        /// <summary>No target gives NoTarget alone.</summary>
        [Test]
        public void NoTarget_ReportsOnlyNoTarget()
        {
            RoseVaseIssues result = RoseVaseValidator.Validate(false, false, "other", Allowed);
            Assert.AreEqual(RoseVaseIssues.NoTarget, result);
        }

        /// <summary>A target in another scene gives DifferentScene.</summary>
        [Test]
        public void DifferentScene_IsReported()
        {
            RoseVaseIssues result = RoseVaseValidator.Validate(true, false, "doda.vase.urn", Allowed);
            Assert.AreEqual(RoseVaseIssues.DifferentScene, result);
        }

        /// <summary>A vase type that is not on the allowed list gives VaseTypeNotAllowed.</summary>
        [Test]
        public void DisallowedType_IsReported()
        {
            RoseVaseIssues result = RoseVaseValidator.Validate(true, true, "doda.vase.crate", Allowed);
            Assert.AreEqual(RoseVaseIssues.VaseTypeNotAllowed, result);
        }

        /// <summary>A null allowed list gives RulesNotLoaded and no type issue.</summary>
        [Test]
        public void RulesNotLoaded_GivesNoTypeWarning()
        {
            RoseVaseIssues result = RoseVaseValidator.Validate(true, true, "doda.vase.crate", null);
            Assert.AreEqual(RoseVaseIssues.RulesNotLoaded, result);
        }

        /// <summary>An empty allowed list rejects every vase type.</summary>
        [Test]
        public void EmptyAllowedList_RejectsEveryType()
        {
            RoseVaseIssues result = RoseVaseValidator.Validate(true, true, "doda.vase.urn", new string[0]);
            Assert.AreEqual(RoseVaseIssues.VaseTypeNotAllowed, result);
        }

        /// <summary>The vase type comparison is case-sensitive.</summary>
        [Test]
        public void TypeComparison_IsCaseSensitive()
        {
            RoseVaseIssues result = RoseVaseValidator.Validate(true, true, "DODA.VASE.URN", Allowed);
            Assert.AreEqual(RoseVaseIssues.VaseTypeNotAllowed, result);
        }

        /// <summary>A null or empty vase type is not allowed.</summary>
        [Test]
        public void MissingVaseTypeId_IsNotAllowed()
        {
            Assert.AreEqual(RoseVaseIssues.VaseTypeNotAllowed, RoseVaseValidator.Validate(true, true, null, Allowed));
            Assert.AreEqual(RoseVaseIssues.VaseTypeNotAllowed, RoseVaseValidator.Validate(true, true, "", Allowed));
        }

        /// <summary>A different scene and a disallowed type are both reported.</summary>
        [Test]
        public void SeveralIssues_AreCombined()
        {
            RoseVaseIssues result = RoseVaseValidator.Validate(true, false, "doda.vase.crate", Allowed);
            Assert.AreEqual(RoseVaseIssues.DifferentScene | RoseVaseIssues.VaseTypeNotAllowed, result);
        }

        /// <summary>A different scene with no rules reports both DifferentScene and RulesNotLoaded.</summary>
        [Test]
        public void DifferentSceneWithRulesNotLoaded_ReportsBoth()
        {
            RoseVaseIssues result = RoseVaseValidator.Validate(true, false, "doda.vase.urn", null);
            Assert.AreEqual(RoseVaseIssues.DifferentScene | RoseVaseIssues.RulesNotLoaded, result);
        }
    }
}