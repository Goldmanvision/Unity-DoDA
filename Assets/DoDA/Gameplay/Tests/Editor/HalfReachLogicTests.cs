using NUnit.Framework;

namespace DoDA.Gameplay.Tests
{
    /// <summary>EditMode tests for HalfReachLogic: the reach out and back, its single peak signal, the repeat, looking away, firing, and the lower and rise variant.</summary>
    public class HalfReachLogicTests
    {
        private static HalfReachLogic Make() { return new HalfReachLogic(0.2f, 0.3f); }

        [Test]
        public void NewLogic_IsIdle()
        {
            HalfReachLogic logic = Make();
            Assert.AreEqual(ReachPhase.Idle, logic.Phase);
            Assert.IsFalse(logic.Active);
            Assert.AreEqual(0f, logic.Amount);
        }

        [Test]
        public void Start_BeginsTheOutPhaseAtZero()
        {
            HalfReachLogic logic = Make();
            logic.Start(ReachStyle.Reach, false);
            Assert.AreEqual(ReachPhase.Out, logic.Phase);
            Assert.AreEqual(0f, logic.Amount);
            Assert.AreEqual(1, logic.Cycles);
            Assert.IsTrue(logic.Active);
        }

        [Test]
        public void Update_ReachesThePeakAndSignalsItOnce()
        {
            HalfReachLogic logic = Make();
            logic.Start(ReachStyle.Reach, false);
            logic.Update(0.1f, true, false);
            Assert.AreEqual(0.5f, logic.Amount, 0.01f);
            Assert.IsFalse(logic.ConsumePeak());
            logic.Update(0.2f, true, false);
            Assert.AreEqual(1f, logic.Amount);
            Assert.AreEqual(ReachPhase.Back, logic.Phase);
            Assert.IsTrue(logic.ConsumePeak());
            Assert.IsFalse(logic.ConsumePeak());
        }

        [Test]
        public void AfterThePeak_ReturnsToIdleWithoutRepeat()
        {
            HalfReachLogic logic = Make();
            logic.Start(ReachStyle.Reach, false);
            logic.Update(0.25f, true, false);
            logic.Update(0.4f, true, false);
            Assert.AreEqual(ReachPhase.Idle, logic.Phase);
            Assert.AreEqual(0f, logic.Amount);
        }

        [Test]
        public void Repeat_StartsASecondCycleWithoutANewPeak()
        {
            HalfReachLogic logic = Make();
            logic.Start(ReachStyle.Reach, true);
            logic.Update(0.25f, true, false);
            Assert.IsTrue(logic.ConsumePeak());
            logic.Update(0.4f, true, false);
            Assert.AreEqual(ReachPhase.Out, logic.Phase);
            Assert.AreEqual(2, logic.Cycles);
            logic.Update(0.25f, true, false);
            Assert.AreEqual(1f, logic.Amount);
            Assert.IsFalse(logic.ConsumePeak());
        }

        [Test]
        public void LookingAway_StopsTheRepeat()
        {
            HalfReachLogic logic = Make();
            logic.Start(ReachStyle.Reach, true);
            logic.Update(0.25f, true, false);
            logic.Update(0.1f, false, false);
            logic.Update(0.4f, false, false);
            Assert.AreEqual(ReachPhase.Idle, logic.Phase);
            Assert.AreEqual(1, logic.Cycles);
        }

        [Test]
        public void LookingAwayBeforeThePeak_NeverSignalsIt()
        {
            HalfReachLogic logic = Make();
            logic.Start(ReachStyle.Reach, false);
            logic.Update(0.1f, true, false);
            logic.Update(0.05f, false, false);
            Assert.AreEqual(ReachPhase.Back, logic.Phase);
            logic.Update(1f, false, false);
            Assert.AreEqual(ReachPhase.Idle, logic.Phase);
            Assert.IsFalse(logic.ConsumePeak());
        }

        [Test]
        public void Firing_StopsTheRepeat()
        {
            HalfReachLogic logic = Make();
            logic.Start(ReachStyle.Reach, true);
            logic.Update(0.25f, true, false);
            logic.Update(0.1f, true, true);
            logic.Update(0.5f, true, false);
            Assert.AreEqual(ReachPhase.Idle, logic.Phase);
        }

        [Test]
        public void StartWhileActive_IsIgnored()
        {
            HalfReachLogic logic = Make();
            logic.Start(ReachStyle.Reach, false);
            logic.Update(0.1f, true, false);
            logic.Start(ReachStyle.LowerRise, true);
            Assert.AreEqual(ReachStyle.Reach, logic.Style);
            Assert.AreEqual(1, logic.Cycles);
        }

        [Test]
        public void Style_IsKept()
        {
            HalfReachLogic logic = Make();
            logic.Start(ReachStyle.LowerRise, false);
            Assert.AreEqual(ReachStyle.LowerRise, logic.Style);
        }

        [Test]
        public void Amount_StaysBetweenZeroAndOne()
        {
            HalfReachLogic logic = Make();
            logic.Start(ReachStyle.Reach, true);
            for (int i = 0; i < 200; i++)
            {
                logic.Update(0.03f, true, false);
                Assert.GreaterOrEqual(logic.Amount, 0f);
                Assert.LessOrEqual(logic.Amount, 1f);
            }
        }

        [Test]
        public void LowerRise_StartsByLoweringTheHeldItem()
        {
            HalfReachLogic logic = Make();
            logic.Start(ReachStyle.LowerRise, false);
            Assert.AreEqual(ReachPhase.Lower, logic.Phase);
            Assert.IsFalse(logic.HandEmpty);
            Assert.IsTrue(logic.BlocksFire);
        }

        [Test]
        public void LowerRise_PlaysTheFourSteps()
        {
            HalfReachLogic logic = Make();
            logic.Start(ReachStyle.LowerRise, false);
            logic.Update(0.31f, true, false);
            Assert.AreEqual(ReachPhase.RaiseEmpty, logic.Phase);
            Assert.AreEqual(1f, logic.Amount);
            Assert.IsTrue(logic.HandEmpty);
            Assert.IsFalse(logic.ConsumePeak());
            logic.Update(0.21f, true, false);
            Assert.AreEqual(ReachPhase.LowerNew, logic.Phase);
            Assert.AreEqual(0f, logic.Amount);
            Assert.IsTrue(logic.HandEmpty);
            Assert.IsTrue(logic.ConsumePeak());
            Assert.IsFalse(logic.ConsumePeak());
            logic.Update(0.31f, true, false);
            Assert.AreEqual(ReachPhase.RaiseHeld, logic.Phase);
            Assert.IsFalse(logic.HandEmpty);
            Assert.IsTrue(logic.BlocksFire);
            logic.Update(0.21f, true, false);
            Assert.AreEqual(ReachPhase.Idle, logic.Phase);
            Assert.IsFalse(logic.BlocksFire);
        }

        [Test]
        public void LowerRise_LookingAwayWhileLowering_RaisesTheHeldItemBack()
        {
            HalfReachLogic logic = Make();
            logic.Start(ReachStyle.LowerRise, false);
            logic.Update(0.15f, true, false);
            logic.Update(0.01f, false, false);
            Assert.AreEqual(ReachPhase.RaiseHeld, logic.Phase);
            Assert.IsFalse(logic.HandEmpty);
            logic.Update(1f, false, false);
            Assert.AreEqual(ReachPhase.Idle, logic.Phase);
            Assert.IsFalse(logic.ConsumePeak());
        }

        [Test]
        public void LowerRise_LookingAwayWhileRisingEmpty_RaisesTheHeldItemBack()
        {
            HalfReachLogic logic = Make();
            logic.Start(ReachStyle.LowerRise, false);
            logic.Update(0.31f, true, false);
            logic.Update(0.05f, false, false);
            Assert.AreEqual(ReachPhase.RaiseHeld, logic.Phase);
            Assert.IsFalse(logic.HandEmpty);
            logic.Update(1f, false, false);
            Assert.AreEqual(ReachPhase.Idle, logic.Phase);
            Assert.IsFalse(logic.ConsumePeak());
        }

        [Test]
        public void LowerRise_LookingAwayAfterTheInteraction_PlaysThrough()
        {
            HalfReachLogic logic = Make();
            logic.Start(ReachStyle.LowerRise, false);
            logic.Update(0.31f, true, false);
            logic.Update(0.21f, true, false);
            Assert.IsTrue(logic.ConsumePeak());
            logic.Update(0.1f, false, false);
            Assert.AreEqual(ReachPhase.LowerNew, logic.Phase);
            logic.Update(0.31f, false, false);
            Assert.AreEqual(ReachPhase.RaiseHeld, logic.Phase);
            logic.Update(0.21f, false, false);
            Assert.AreEqual(ReachPhase.Idle, logic.Phase);
            Assert.IsFalse(logic.ConsumePeak());
        }

        [Test]
        public void LowerRise_IgnoresFiring()
        {
            HalfReachLogic logic = Make();
            logic.Start(ReachStyle.LowerRise, false);
            logic.Update(0.1f, true, true);
            Assert.AreEqual(ReachPhase.Lower, logic.Phase);
            Assert.IsTrue(logic.BlocksFire);
        }

        [Test]
        public void LowerRise_NeverRepeats()
        {
            HalfReachLogic logic = Make();
            logic.Start(ReachStyle.LowerRise, true);
            logic.Update(0.31f, true, false);
            logic.Update(0.21f, true, false);
            logic.Update(0.31f, true, false);
            logic.Update(0.21f, true, false);
            Assert.AreEqual(ReachPhase.Idle, logic.Phase);
            Assert.AreEqual(1, logic.Cycles);
        }

        [Test]
        public void Reach_DoesNotBlockFireOrShowAnEmptyHand()
        {
            HalfReachLogic logic = Make();
            logic.Start(ReachStyle.Reach, false);
            Assert.IsFalse(logic.BlocksFire);
            Assert.IsFalse(logic.HandEmpty);
        }

        [Test]
        public void LowerRise_AmountStaysBetweenZeroAndOne()
        {
            HalfReachLogic logic = Make();
            logic.Start(ReachStyle.LowerRise, false);
            for (int i = 0; i < 100; i++)
            {
                logic.Update(0.03f, true, false);
                Assert.GreaterOrEqual(logic.Amount, 0f);
                Assert.LessOrEqual(logic.Amount, 1f);
            }
        }
    }
}