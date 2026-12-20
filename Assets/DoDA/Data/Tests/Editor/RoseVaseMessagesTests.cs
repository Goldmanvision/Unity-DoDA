using NUnit.Framework;

namespace DoDA.Data.Tests
{
    /// <summary>EditMode tests for RoseVaseMessages: one message per issue flag.</summary>
    public class RoseVaseMessagesTests
    {
        /// <summary>No flag gives no messages.</summary>
        [Test]
        public void None_GivesNoMessages()
        {
            Assert.AreEqual(0, RoseVaseMessages.Describe(RoseVaseIssues.None).Length);
        }

        /// <summary>NoTarget gives one message about the missing target vase.</summary>
        [Test]
        public void NoTarget_GivesOneMessage()
        {
            string[] result = RoseVaseMessages.Describe(RoseVaseIssues.NoTarget);
            Assert.AreEqual(1, result.Length);
            StringAssert.Contains("No target vase", result[0]);
        }

        /// <summary>DifferentScene, VaseTypeNotAllowed and RulesNotLoaded each give one message.</summary>
        [Test]
        public void EachIssue_GivesItsOwnMessage()
        {
            Assert.AreEqual(1, RoseVaseMessages.Describe(RoseVaseIssues.DifferentScene).Length);
            Assert.AreEqual(1, RoseVaseMessages.Describe(RoseVaseIssues.VaseTypeNotAllowed).Length);
            Assert.AreEqual(1, RoseVaseMessages.Describe(RoseVaseIssues.RulesNotLoaded).Length);
        }

        /// <summary>Two combined flags give two messages.</summary>
        [Test]
        public void CombinedIssues_GiveOneMessageEach()
        {
            RoseVaseIssues combined = RoseVaseIssues.DifferentScene | RoseVaseIssues.VaseTypeNotAllowed;
            Assert.AreEqual(2, RoseVaseMessages.Describe(combined).Length);
        }
    }
}