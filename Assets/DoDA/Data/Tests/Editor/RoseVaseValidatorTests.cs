using NUnit.Framework;

namespace DoDA.Data.Tests
{
    /// <summary>EditMode tests for RoseVaseValidator.Validate, the target vase check.</summary>
    public class RoseVaseValidatorTests
    {
        private static readonly string[] Allowed = { "doda.vase.urn", "doda.vase.planter" };

        [Test]
        public void ValidLink_HasNoIssues()
        {
            RoseVaseIssues result = RoseVaseValidator.Validate(true, true, "doda.vase.urn", Allowed);
            Assert.AreEqual(RoseVaseIssues.None, result);
        }

        [Test]
        public void NoTarget_ReportsOnlyNoTarget()
        {
            RoseVaseIssues result = RoseVaseValidator.Validate(false, false, "other", Allowed);
            Assert.AreEqual(RoseVaseIssues.NoTarget, result);
        }

        [Test]
        public void DifferentScene_IsReported()
        {
            RoseVaseIssues result = RoseVaseValidator.Validate(true, false, "doda.vase.urn", Allowed);
            Assert.AreEqual(RoseVaseIssues.DifferentScene, result);
        }

        [Test]
        public void DisallowedType_IsReported()
        {
            RoseVaseIssues result = RoseVaseValidator.Validate(true, true, "doda.vase.crate", Allowed);
            Assert.AreEqual(RoseVaseIssues.VaseTypeNotAllowed, result);
        }

        [Test]
        public void RulesNotLoaded_GivesNoTypeWarning()
        {
            RoseVaseIssues result = RoseVaseValidator.Validate(true, true, "doda.vase.crate", null);
            Assert.AreEqual(RoseVaseIssues.RulesNotLoaded, result);
        }

        [Test]
        public void EmptyAllowedList_RejectsEveryType()
        {
            RoseVaseIssues result = RoseVaseValidator.Validate(true, true, "doda.vase.urn", new string[0]);
            Assert.AreEqual(RoseVaseIssues.VaseTypeNotAllowed, result);
        }

        [Test]
        public void TypeComparison_IsCaseSensitive()
        {
            RoseVaseIssues result = RoseVaseValidator.Validate(true, true, "DODA.VASE.URN", Allowed);
            Assert.AreEqual(RoseVaseIssues.VaseTypeNotAllowed, result);
        }

        [Test]
        public void MissingVaseTypeId_IsNotAllowed()
        {
            Assert.AreEqual(RoseVaseIssues.VaseTypeNotAllowed, RoseVaseValidator.Validate(true, true, null, Allowed));
            Assert.AreEqual(RoseVaseIssues.VaseTypeNotAllowed, RoseVaseValidator.Validate(true, true, "", Allowed));
        }

        [Test]
        public void SeveralIssues_AreCombined()
        {
            RoseVaseIssues result = RoseVaseValidator.Validate(true, false, "doda.vase.crate", Allowed);
            Assert.AreEqual(RoseVaseIssues.DifferentScene | RoseVaseIssues.VaseTypeNotAllowed, result);
        }

        [Test]
        public void DifferentSceneWithRulesNotLoaded_ReportsBoth()
        {
            RoseVaseIssues result = RoseVaseValidator.Validate(true, false, "doda.vase.urn", null);
            Assert.AreEqual(RoseVaseIssues.DifferentScene | RoseVaseIssues.RulesNotLoaded, result);
        }
    }
}