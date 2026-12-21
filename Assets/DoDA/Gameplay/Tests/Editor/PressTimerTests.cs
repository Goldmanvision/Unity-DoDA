using NUnit.Framework;

namespace DoDA.Gameplay.Tests
{
    /// <summary>EditMode tests for PressTimer: a short press is a tap, and a long press starts a hold once.</summary>
    public class PressTimerTests
    {
        private const float Tap = 0.25f;
        private const float Hold = 0.25f;

        [Test]
        public void ShortPress_IsATapOnTheReleaseFrameOnly()
        {
            PressTimer t = new PressTimer();
            t.Update(true, 0.1f, Tap, Hold);
            Assert.IsFalse(t.Tapped);
            t.Update(false, 0.1f, Tap, Hold);
            Assert.IsTrue(t.Tapped);
            t.Update(false, 0.1f, Tap, Hold);
            Assert.IsFalse(t.Tapped);
        }

        [Test]
        public void LongPress_StartsAHoldOnceAndIsNotATap()
        {
            PressTimer t = new PressTimer();
            int starts = 0;
            for (int i = 0; i < 6; i++)
            {
                t.Update(true, 0.1f, Tap, Hold);
                if (t.HoldStarted) starts++;
            }
            Assert.AreEqual(1, starts);
            Assert.IsTrue(t.HeldLong);
            t.Update(false, 0.1f, Tap, Hold);
            Assert.IsFalse(t.Tapped);
            Assert.IsFalse(t.HeldLong);
        }

        [Test]
        public void Nothing_HappensWithoutAPress()
        {
            PressTimer t = new PressTimer();
            t.Update(false, 0.1f, Tap, Hold);
            Assert.IsFalse(t.Tapped);
            Assert.IsFalse(t.HoldStarted);
            Assert.IsFalse(t.HeldLong);
        }

        [Test]
        public void TwoSeparateTaps_AreBothReported()
        {
            PressTimer t = new PressTimer();
            t.Update(true, 0.05f, Tap, Hold);
            t.Update(false, 0.05f, Tap, Hold);
            Assert.IsTrue(t.Tapped);
            t.Update(true, 0.05f, Tap, Hold);
            t.Update(false, 0.05f, Tap, Hold);
            Assert.IsTrue(t.Tapped);
        }
    }
}
