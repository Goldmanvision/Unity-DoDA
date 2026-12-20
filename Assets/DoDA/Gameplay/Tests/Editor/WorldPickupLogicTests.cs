using DoDA.Gameplay;
using NUnit.Framework;

namespace DoDA.Gameplay.Tests
{
    /// <summary>EditMode tests for WorldPickupLogic: when the drop prompt shows and how many items are taken.</summary>
    public class WorldPickupLogicTests
    {
        [Test]
        public void NoPromptWhenNothingIsDropped()
        {
            Assert.IsFalse(OverflowPolicy.NeedsPrompt(false, 0));
            Assert.IsFalse(OverflowPolicy.NeedsPrompt(true, 0));
        }

        [Test]
        public void PromptWhenItemsDropAndAutoDropIsOff()
        {
            Assert.IsTrue(OverflowPolicy.NeedsPrompt(false, 1));
            Assert.IsTrue(OverflowPolicy.NeedsPrompt(false, 4));
        }

        [Test]
        public void NoPromptWhenItemsDropAndAutoDropIsOn()
        {
            Assert.IsFalse(OverflowPolicy.NeedsPrompt(true, 1));
            Assert.IsFalse(OverflowPolicy.NeedsPrompt(true, 4));
        }

        [Test]
        public void TakenWhenEverythingFits()
        {
            Assert.AreEqual(5, OverflowPolicy.Taken(5, 0));
        }

        [Test]
        public void TakenIsZeroWhenNothingFits()
        {
            Assert.AreEqual(0, OverflowPolicy.Taken(5, 5));
        }

        [Test]
        public void TakenIsThePartThatFits()
        {
            Assert.AreEqual(3, OverflowPolicy.Taken(5, 2));
        }

        [Test]
        public void TakenClampsOddInputs()
        {
            Assert.AreEqual(5, OverflowPolicy.Taken(5, -1));
            Assert.AreEqual(0, OverflowPolicy.Taken(5, 9));
            Assert.AreEqual(0, OverflowPolicy.Taken(0, 0));
            Assert.AreEqual(0, OverflowPolicy.Taken(-2, 0));
        }
    }
}