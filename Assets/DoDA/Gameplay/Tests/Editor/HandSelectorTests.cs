using NUnit.Framework;

namespace DoDA.Gameplay.Tests
{
    /// <summary>EditMode tests for HandSelector: the hand follows a lean or the reticle entering a zone of the aim box, the hold band, the lock while leaning, and the ShotSettings defaults for the hand.</summary>
    public class HandSelectorTests
    {
        private const float Band = 0.3f;

        [Test]
        public void Starts_WithTheGivenHand()
        {
            Assert.AreEqual(HandSide.Left, new HandSelector(HandSide.Left).Current);
            Assert.AreEqual(HandSide.Right, new HandSelector(HandSide.Right).Current);
        }

        [Test]
        public void LeaningLeft_SetsTheLeftHand()
        {
            HandSelector h = new HandSelector(HandSide.Right);
            h.Update(-1, true, 0f, Band, false);
            Assert.AreEqual(HandSide.Left, h.Current);
        }

        [Test]
        public void LeaningRight_SetsTheRightHand()
        {
            HandSelector h = new HandSelector(HandSide.Left);
            h.Update(1, true, 0f, Band, false);
            Assert.AreEqual(HandSide.Right, h.Current);
        }

        [Test]
        public void ReleasingTheLean_KeepsTheHand()
        {
            HandSelector h = new HandSelector(HandSide.Right);
            h.Update(-1, true, 0f, Band, false);
            h.Update(0, false, 0f, Band, false);
            Assert.AreEqual(HandSide.Left, h.Current);
        }

        [Test]
        public void ChangingLeanDirection_SwitchesTheHand()
        {
            HandSelector h = new HandSelector(HandSide.Right);
            h.Update(-1, true, 0f, Band, false);
            h.Update(1, true, 0f, Band, false);
            Assert.AreEqual(HandSide.Right, h.Current);
        }

        [Test]
        public void ReticleEnteringTheLeftZone_SetsTheLeftHand()
        {
            HandSelector h = new HandSelector(HandSide.Right);
            h.Update(0, true, -0.8f, Band, false);
            Assert.AreEqual(HandSide.Left, h.Current);
        }

        [Test]
        public void ReticleEnteringTheRightZone_SetsTheRightHand()
        {
            HandSelector h = new HandSelector(HandSide.Left);
            h.Update(0, true, 0.8f, Band, false);
            Assert.AreEqual(HandSide.Right, h.Current);
        }

        [Test]
        public void ReticleInsideTheBand_NeverChangesTheHand()
        {
            HandSelector h = new HandSelector(HandSide.Left);
            h.Update(0, true, 0.29f, Band, false);
            h.Update(0, true, -0.29f, Band, false);
            h.Update(0, true, 0.3f, Band, false);
            Assert.AreEqual(HandSide.Left, h.Current);
        }

        [Test]
        public void MovingBackIntoTheBand_HoldsTheHand()
        {
            HandSelector h = new HandSelector(HandSide.Left);
            h.Update(0, true, 0.8f, Band, false);
            h.Update(0, true, 0.1f, Band, false);
            h.Update(0, true, -0.2f, Band, false);
            Assert.AreEqual(HandSide.Right, h.Current);
        }

        [Test]
        public void ReticleCrossingFromOneZoneToTheOther_SwitchesTheHand()
        {
            HandSelector h = new HandSelector(HandSide.Left);
            h.Update(0, true, 0.8f, Band, false);
            h.Update(0, true, -0.8f, Band, false);
            Assert.AreEqual(HandSide.Left, h.Current);
        }

        [Test]
        public void ReticleSittingInTheRightZone_DoesNotUndoALaterLeftLean()
        {
            HandSelector h = new HandSelector(HandSide.Left);
            h.Update(0, true, 0.8f, Band, false);
            Assert.AreEqual(HandSide.Right, h.Current);
            h.Update(-1, true, 0.8f, Band, false);
            h.Update(-1, true, 0.8f, Band, false);
            h.Update(-1, true, 0.8f, Band, false);
            Assert.AreEqual(HandSide.Left, h.Current);
        }

        [Test]
        public void ReticleCrossingDuringALean_SwitchesTheHandWhenNotLocked()
        {
            HandSelector h = new HandSelector(HandSide.Right);
            h.Update(-1, true, 0f, Band, false);
            h.Update(-1, true, 0.8f, Band, false);
            Assert.AreEqual(HandSide.Right, h.Current);
        }

        [Test]
        public void ReticleCrossingDuringALean_IsIgnoredWhenLocked()
        {
            HandSelector h = new HandSelector(HandSide.Right);
            h.Update(-1, true, 0f, Band, true);
            h.Update(-1, true, 0.8f, Band, true);
            Assert.AreEqual(HandSide.Left, h.Current);
        }

        [Test]
        public void ALockedCrossing_DoesNotFireLaterWithoutANewEntry()
        {
            HandSelector h = new HandSelector(HandSide.Right);
            h.Update(-1, true, 0f, Band, true);
            h.Update(-1, true, 0.8f, Band, true);
            h.Update(0, true, 0.8f, Band, true);
            Assert.AreEqual(HandSide.Left, h.Current);
            h.Update(0, true, 0.0f, Band, true);
            h.Update(0, true, 0.8f, Band, true);
            Assert.AreEqual(HandSide.Right, h.Current);
        }

        [Test]
        public void WhileTheAimBoxIsClosed_TheReticleIsIgnored()
        {
            HandSelector h = new HandSelector(HandSide.Left);
            h.Update(0, false, 0.9f, Band, false);
            Assert.AreEqual(HandSide.Left, h.Current);
        }

        [Test]
        public void ReopeningTheAimBox_CountsAsANewEntry()
        {
            HandSelector h = new HandSelector(HandSide.Right);
            h.Update(0, true, -0.8f, Band, false);
            h.Update(-1, true, -0.8f, Band, false);
            h.Update(1, true, -0.8f, Band, false);
            Assert.AreEqual(HandSide.Right, h.Current);
            h.Update(0, false, 0f, Band, false);
            h.Update(0, true, -0.8f, Band, false);
            Assert.AreEqual(HandSide.Left, h.Current);
        }

        [Test]
        public void Settings_TipToeOriginIsCenteredAndAhead()
        {
            ShotSettings s = new ShotSettings();
            Assert.AreEqual(0f, s.tipToeOriginOffset.x);
            Assert.Greater(s.tipToeOriginOffset.z, 0f);
        }

        [Test]
        public void Settings_HandLockWhileLeaningIsOnByDefault()
        {
            Assert.IsTrue(new ShotSettings().lockHandWhileLeaning);
        }

        [Test]
        public void ABandAboveOne_IsClamped()
        {
            HandSelector h = new HandSelector(HandSide.Left);
            h.Update(0, true, 1f, 5f, false);
            Assert.AreEqual(HandSide.Right, h.Current);
        }

        [Test]
        public void ALeanDirectionOutsideMinusOneToOne_IsClamped()
        {
            HandSelector h = new HandSelector(HandSide.Right);
            h.Update(-7, true, 0f, Band, false);
            Assert.AreEqual(HandSide.Left, h.Current);
        }
    }
}