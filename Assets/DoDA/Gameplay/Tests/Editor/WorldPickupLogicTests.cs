using DoDA.Gameplay;
using NUnit.Framework;

namespace DoDA.Gameplay.Tests
{
    /// <summary>EditMode tests for WorldPickupLogic: when the drop prompt shows and how many items are taken.</summary>
    public class WorldPickupLogicTests
    {
        [Test]
        public void NoPrompt_WhenNothingIsDropped()
        {
            Assert.IsFalse(OverflowPolicy.NeedsPrompt(false, 0));
            Assert.IsFalse(OverflowPolicy.NeedsPrompt(true, 0));
        }

        [Test]
        public void Prompt_WhenItemsDropAndAutoDropIsOff()
        {
            Assert.IsTrue(OverflowPolicy.NeedsPrompt(false, 1));
            Assert.IsTrue(OverflowPolicy.NeedsPrompt(false, 4));
        }

        [Test]
        public void NoPrompt_WhenItemsDropAndAutoDropIsOn()
        {
            Assert.IsFalse(OverflowPolicy.NeedsPrompt(true, 1));
            Assert.IsFalse(OverflowPolicy.NeedsPrompt(true, 4));
        }

        [Test]
        public void Taken_WhenEverythingFits()
        {
            Assert.AreEqual(5, OverflowPolicy.Taken(5, 0));
        }

        [Test]
        public void Taken_IsZeroWhenNothingFits()
        {
            Assert.AreEqual(0, OverflowPolicy.Taken(5, 5));
        }

        [Test]
        public void Taken_IsThePartThatFits()
        {
            Assert.AreEqual(3, OverflowPolicy.Taken(5, 2));
        }

        [Test]
        public void Taken_ClampsOddInputs()
        {
            Assert.AreEqual(5, OverflowPolicy.Taken(5, -1));
            Assert.AreEqual(0, OverflowPolicy.Taken(5, 9));
            Assert.AreEqual(0, OverflowPolicy.Taken(0, 0));
            Assert.AreEqual(0, OverflowPolicy.Taken(-2, 0));
        }
    }
}