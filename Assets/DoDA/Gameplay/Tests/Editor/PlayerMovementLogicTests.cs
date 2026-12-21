using System;
using NUnit.Framework;

namespace DoDA.Gameplay.Tests
{
    /// <summary>EditMode tests for PlayerMovementLogic: speeds, sprint, crouch and prone, ceiling blocks, stance heights, lean and tip-toe.</summary>
    public class PlayerMovementLogicTests
    {
        private const float Dt = 0.1f;
        private const float Tol = 1e-4f;

        private static MovementInput Fwd()
        {
            MovementInput i = new MovementInput();
            i.MoveForward = 1f;
            return i;
        }

        private static PlayerMovementLogic Prone(PlayerMovementSettings s)
        {
            PlayerMovementLogic l = new PlayerMovementLogic(s);
            MovementInput z = new MovementInput();
            z.PronePressed = true;
            l.Step(z, Dt);
            return l;
        }

        [Test]
        public void NullSettings_Throw()
        {
            Assert.Throws<ArgumentNullException>(() => new PlayerMovementLogic(null));
        }

        [Test]
        public void Walk_IsTheDefaultSpeed()
        {
            PlayerMovementSettings s = new PlayerMovementSettings();
            PlayerMovementLogic l = new PlayerMovementLogic(s);
            l.Step(Fwd(), Dt);
            Assert.AreEqual(SpeedMode.Walk, l.SpeedMode);
            Assert.AreEqual(s.walkSpeed, l.Speed, Tol);
        }

        [Test]
        public void WalkRunToggle_SwitchesBothWays()
        {
            PlayerMovementSettings s = new PlayerMovementSettings();
            PlayerMovementLogic l = new PlayerMovementLogic(s);
            MovementInput i = Fwd();
            i.WalkRunTogglePressed = true;
            l.Step(i, Dt);
            Assert.AreEqual(SpeedMode.Run, l.SpeedMode);
            Assert.AreEqual(s.runSpeed, l.Speed, Tol);
            l.Step(i, Dt);
            Assert.AreEqual(SpeedMode.Walk, l.SpeedMode);
        }

        [Test]
        public void SprintHeld_MovesAtSprintSpeedAndEndsOnRelease()
        {
            PlayerMovementSettings s = new PlayerMovementSettings();
            PlayerMovementLogic l = new PlayerMovementLogic(s);
            MovementInput i = Fwd();
            i.SprintHeld = true;
            l.Step(i, Dt);
            Assert.IsTrue(l.IsSprinting);
            Assert.AreEqual(s.sprintSpeed, l.Speed, Tol);
            l.Step(Fwd(), Dt);
            Assert.IsFalse(l.IsSprinting);
            Assert.AreEqual(s.walkSpeed, l.Speed, Tol);
        }

        [Test]
        public void Sprint_NeedsForwardMovement()
        {
            PlayerMovementLogic l = new PlayerMovementLogic(new PlayerMovementSettings());
            MovementInput i = new MovementInput();
            i.SprintHeld = true;
            l.Step(i, Dt);
            Assert.IsFalse(l.IsSprinting);
            i.MoveForward = -1f;
            l.Step(i, Dt);
            Assert.IsFalse(l.IsSprinting);
        }

        [Test]
        public void CtrlTap_TogglesCrouch()
        {
            PlayerMovementLogic l = new PlayerMovementLogic(new PlayerMovementSettings());
            MovementInput t = new MovementInput();
            t.CrouchTapped = true;
            l.Step(t, Dt);
            Assert.AreEqual(Stance.Crouching, l.Stance);
            l.Step(t, Dt);
            Assert.AreEqual(Stance.Standing, l.Stance);
        }

        [Test]
        public void CtrlHold_TogglesProne()
        {
            PlayerMovementLogic l = new PlayerMovementLogic(new PlayerMovementSettings());
            MovementInput h = new MovementInput();
            h.CrouchHoldStarted = true;
            l.Step(h, Dt);
            Assert.AreEqual(Stance.Prone, l.Stance);
            l.Step(h, Dt);
            Assert.AreEqual(Stance.Standing, l.Stance);
        }

        [Test]
        public void Z_TogglesProne()
        {
            PlayerMovementLogic l = Prone(new PlayerMovementSettings());
            Assert.AreEqual(Stance.Prone, l.Stance);
            MovementInput z = new MovementInput();
            z.PronePressed = true;
            l.Step(z, Dt);
            Assert.AreEqual(Stance.Standing, l.Stance);
        }

        [Test]
        public void CtrlTapFromProne_GoesToCrouch()
        {
            PlayerMovementLogic l = Prone(new PlayerMovementSettings());
            MovementInput t = new MovementInput();
            t.CrouchTapped = true;
            l.Step(t, Dt);
            Assert.AreEqual(Stance.Crouching, l.Stance);
        }

        [Test]
        public void Sprint_IsBlockedWhileCrouchedOrProne()
        {
            PlayerMovementLogic l = new PlayerMovementLogic(new PlayerMovementSettings());
            MovementInput c = Fwd();
            c.CrouchTapped = true;
            l.Step(c, Dt);
            MovementInput i = Fwd();
            i.SprintHeld = true;
            l.Step(i, Dt);
            Assert.IsFalse(l.IsSprinting);
            MovementInput z = Fwd();
            z.PronePressed = true;
            l.Step(z, Dt);
            l.Step(i, Dt);
            Assert.AreEqual(Stance.Prone, l.Stance);
            Assert.IsFalse(l.IsSprinting);
        }

        [Test]
        public void SprintToggle_LatchesAndEndsWhenMovementStops()
        {
            PlayerMovementSettings s = new PlayerMovementSettings();
            s.sprintMode = ActivationMode.Toggle;
            PlayerMovementLogic l = new PlayerMovementLogic(s);
            MovementInput p = Fwd();
            p.SprintPressed = true;
            l.Step(p, Dt);
            Assert.IsTrue(l.IsSprinting);
            l.Step(Fwd(), Dt);
            Assert.IsTrue(l.IsSprinting);
            l.Step(new MovementInput(), Dt);
            Assert.IsFalse(l.IsSprinting);
            l.Step(Fwd(), Dt);
            Assert.IsFalse(l.IsSprinting);
        }

        [Test]
        public void Prone_CancelsToggledSprint()
        {
            PlayerMovementSettings s = new PlayerMovementSettings();
            s.sprintMode = ActivationMode.Toggle;
            PlayerMovementLogic l = new PlayerMovementLogic(s);
            MovementInput p = Fwd();
            p.SprintPressed = true;
            l.Step(p, Dt);
            Assert.IsTrue(l.IsSprinting);
            MovementInput z = Fwd();
            z.PronePressed = true;
            l.Step(z, Dt);
            Assert.IsFalse(l.IsSprinting);
            l.Step(z, Dt);
            Assert.AreEqual(Stance.Standing, l.Stance);
            Assert.IsFalse(l.IsSprinting);
        }

        [Test]
        public void Ceiling_KeepsACrouch()
        {
            PlayerMovementLogic l = new PlayerMovementLogic(new PlayerMovementSettings());
            MovementInput t = new MovementInput();
            t.CrouchTapped = true;
            l.Step(t, Dt);
            t.StandBlocked = true;
            l.Step(t, Dt);
            Assert.AreEqual(Stance.Crouching, l.Stance);
            t.StandBlocked = false;
            l.Step(t, Dt);
            Assert.AreEqual(Stance.Standing, l.Stance);
        }

        [Test]
        public void Ceiling_StopsStandingFromProneAtCrouch()
        {
            PlayerMovementLogic l = Prone(new PlayerMovementSettings());
            MovementInput z = new MovementInput();
            z.PronePressed = true;
            z.StandBlocked = true;
            l.Step(z, Dt);
            Assert.AreEqual(Stance.Crouching, l.Stance);
        }

        [Test]
        public void LowCeiling_KeepsProne()
        {
            PlayerMovementLogic l = Prone(new PlayerMovementSettings());
            MovementInput t = new MovementInput();
            t.CrouchTapped = true;
            t.StandBlocked = true;
            t.CrouchBlocked = true;
            l.Step(t, Dt);
            Assert.AreEqual(Stance.Prone, l.Stance);
        }

        [Test]
        public void CrouchHoldMode_FollowsTheButtonAndTheCeiling()
        {
            PlayerMovementSettings s = new PlayerMovementSettings();
            s.crouchMode = ActivationMode.Hold;
            PlayerMovementLogic l = new PlayerMovementLogic(s);
            MovementInput h = new MovementInput();
            h.CrouchHeld = true;
            l.Step(h, Dt);
            Assert.AreEqual(Stance.Crouching, l.Stance);
            MovementInput r = new MovementInput();
            r.StandBlocked = true;
            l.Step(r, Dt);
            Assert.AreEqual(Stance.Crouching, l.Stance);
            r.StandBlocked = false;
            l.Step(r, Dt);
            Assert.AreEqual(Stance.Standing, l.Stance);
        }

        [Test]
        public void HoldModeProne_StaysUntilCrouchIsHeld()
        {
            PlayerMovementSettings s = new PlayerMovementSettings();
            s.crouchMode = ActivationMode.Hold;
            PlayerMovementLogic l = Prone(s);
            Assert.AreEqual(Stance.Prone, l.Stance);
            l.Step(new MovementInput(), Dt);
            Assert.AreEqual(Stance.Prone, l.Stance);
            MovementInput h = new MovementInput();
            h.CrouchHeld = true;
            l.Step(h, Dt);
            Assert.AreEqual(Stance.Crouching, l.Stance);
            l.Step(new MovementInput(), Dt);
            Assert.AreEqual(Stance.Standing, l.Stance);
        }

        [Test]
        public void CrouchAndProne_ApplyTheirSpeedMultipliers()
        {
            PlayerMovementSettings s = new PlayerMovementSettings();
            PlayerMovementLogic c = new PlayerMovementLogic(s);
            MovementInput t = Fwd();
            t.CrouchTapped = true;
            c.Step(t, Dt);
            Assert.AreEqual(s.walkSpeed * s.crouchSpeedMultiplier, c.Speed, Tol);
            PlayerMovementLogic p = new PlayerMovementLogic(s);
            MovementInput z = Fwd();
            z.PronePressed = true;
            p.Step(z, Dt);
            Assert.AreEqual(s.walkSpeed * s.proneSpeedMultiplier, p.Speed, Tol);
        }

        [Test]
        public void StanceHeights_ChangeSmoothlyAndReachTheFractions()
        {
            PlayerMovementSettings s = new PlayerMovementSettings();
            PlayerMovementLogic l = new PlayerMovementLogic(s);
            float crouchHeight = s.standingHeight * s.crouchHeightFraction;
            float proneHeight = s.standingHeight * s.proneHeightFraction;
            MovementInput t = new MovementInput();
            t.CrouchTapped = true;
            l.Step(t, 0.05f);
            Assert.Greater(l.Height, crouchHeight);
            Assert.Less(l.Height, s.standingHeight);
            Assert.Greater(l.EyeHeight, s.standingEyeHeight * s.crouchHeightFraction);
            Assert.Less(l.EyeHeight, s.standingEyeHeight);
            l.Step(new MovementInput(), 1f);
            Assert.AreEqual(crouchHeight, l.Height, Tol);
            Assert.AreEqual(s.standingEyeHeight * s.crouchHeightFraction, l.EyeHeight, Tol);
            MovementInput h = new MovementInput();
            h.CrouchHoldStarted = true;
            l.Step(h, 10f);
            Assert.AreEqual(proneHeight, l.Height, Tol);
            Assert.AreEqual(s.standingEyeHeight * s.proneHeightFraction, l.EyeHeight, Tol);
            l.Step(h, 10f);
            Assert.AreEqual(s.standingHeight, l.Height, Tol);
            Assert.AreEqual(s.standingEyeHeight, l.EyeHeight, Tol);
        }

        [Test]
        public void LeanHold_ReachesFullLeanWithOffsetAndRoll()
        {
            PlayerMovementSettings s = new PlayerMovementSettings();
            PlayerMovementLogic l = new PlayerMovementLogic(s);
            MovementInput i = new MovementInput();
            i.LeanRightHeld = true;
            l.Step(i, Dt);
            l.Step(i, Dt);
            Assert.AreEqual(1, l.LeanDirection);
            Assert.AreEqual(1f, l.LeanAmount, Tol);
            Assert.AreEqual(s.leanOffset, l.LeanOffset, Tol);
            Assert.AreEqual(-s.leanRollDegrees, l.LeanRollDegrees, Tol);
            l.Step(new MovementInput(), 1f);
            Assert.AreEqual(0f, l.LeanAmount, Tol);
        }

        [Test]
        public void LeanKeysTogether_DoNotLeanAndRaiseTheEyeHeight()
        {
            PlayerMovementSettings s = new PlayerMovementSettings();
            PlayerMovementLogic l = new PlayerMovementLogic(s);
            MovementInput i = new MovementInput();
            i.LeanLeftHeld = true;
            i.LeanRightHeld = true;
            l.Step(i, 1f);
            Assert.AreEqual(0, l.LeanDirection);
            Assert.AreEqual(0f, l.LeanAmount, Tol);
            Assert.AreEqual(1f, l.TipToeAmount, Tol);
            Assert.AreEqual(s.standingEyeHeight + s.tipToeRaise, l.EyeHeight, Tol);
            l.Step(new MovementInput(), 1f);
            Assert.AreEqual(s.standingEyeHeight, l.EyeHeight, Tol);
        }

        [Test]
        public void TipToe_WorksInEveryStance()
        {
            PlayerMovementSettings s = new PlayerMovementSettings();
            PlayerMovementLogic l = new PlayerMovementLogic(s);
            MovementInput t = new MovementInput();
            t.CrouchTapped = true;
            l.Step(t, 10f);
            MovementInput i = new MovementInput();
            i.LeanLeftHeld = true;
            i.LeanRightHeld = true;
            l.Step(i, 1f);
            Assert.AreEqual(s.standingEyeHeight * s.crouchTipToeEyeFraction, l.EyeHeight, Tol);
        }

        [Test]
        public void TipToeFromProne_RaisesTheViewToCrouchEyeHeight()
        {
            PlayerMovementSettings s = new PlayerMovementSettings();
            PlayerMovementLogic l = Prone(s);
            MovementInput i = new MovementInput();
            i.LeanLeftHeld = true;
            i.LeanRightHeld = true;
            l.Step(i, 10f);
            Assert.AreEqual(s.standingEyeHeight * s.crouchHeightFraction, l.EyeHeight, Tol);
        }

        [Test]
        public void BlockedTipToe_DoesNotRaiseTheView()
        {
            PlayerMovementSettings s = new PlayerMovementSettings();
            PlayerMovementLogic l = new PlayerMovementLogic(s);
            MovementInput i = new MovementInput();
            i.LeanLeftHeld = true;
            i.LeanRightHeld = true;
            i.TipToeBlocked = true;
            l.Step(i, 1f);
            Assert.AreEqual(0f, l.TipToeAmount, Tol);
            Assert.AreEqual(s.standingEyeHeight, l.EyeHeight, Tol);
        }

        [Test]
        public void SingleLeanKey_WaitsForTheChordWindow()
        {
            PlayerMovementSettings s = new PlayerMovementSettings();
            PlayerMovementLogic l = new PlayerMovementLogic(s);
            MovementInput i = new MovementInput();
            i.LeanLeftHeld = true;
            l.Step(i, s.leanChordSeconds * 0.5f);
            Assert.AreEqual(0, l.LeanDirection);
            l.Step(i, s.leanChordSeconds);
            Assert.AreEqual(-1, l.LeanDirection);
        }

        [Test]
        public void SecondKeyInsideTheChordWindow_NeverStartsALean()
        {
            PlayerMovementSettings s = new PlayerMovementSettings();
            PlayerMovementLogic l = new PlayerMovementLogic(s);
            MovementInput i = new MovementInput();
            i.LeanLeftHeld = true;
            l.Step(i, s.leanChordSeconds * 0.4f);
            i.LeanRightHeld = true;
            l.Step(i, 1f);
            Assert.AreEqual(0, l.LeanDirection);
            Assert.AreEqual(0f, l.LeanAmount, Tol);
            Assert.AreEqual(1f, l.TipToeAmount, Tol);
        }

        [Test]
        public void ReleasingOneTipToeKey_DoesNotStartALean()
        {
            PlayerMovementSettings s = new PlayerMovementSettings();
            PlayerMovementLogic l = new PlayerMovementLogic(s);
            MovementInput i = new MovementInput();
            i.LeanLeftHeld = true;
            i.LeanRightHeld = true;
            l.Step(i, 1f);
            i.LeanLeftHeld = false;
            l.Step(i, 1f);
            Assert.AreEqual(0, l.LeanDirection);
            Assert.AreEqual(0f, l.LeanAmount, Tol);
            i.LeanRightHeld = false;
            l.Step(i, 0.1f);
            i.LeanRightHeld = true;
            l.Step(i, 1f);
            Assert.AreEqual(1, l.LeanDirection);
        }

        [Test]
        public void TipToeKeys_KeepTheLeanAimActiveUntilBothAreReleased()
        {
            PlayerMovementSettings s = new PlayerMovementSettings();
            PlayerMovementLogic l = new PlayerMovementLogic(s);
            MovementInput i = new MovementInput();
            i.LeanLeftHeld = true;
            i.LeanRightHeld = true;
            l.Step(i, 1f);
            Assert.IsTrue(l.LeanAimActive);
            i.LeanLeftHeld = false;
            l.Step(i, 0.1f);
            Assert.IsTrue(l.LeanAimActive);
            i.LeanRightHeld = false;
            l.Step(i, 0.1f);
            Assert.IsFalse(l.LeanAimActive);
        }

        [Test]
        public void LeanToggleMode_LatchesAndSwitchesSides()
        {
            PlayerMovementSettings s = new PlayerMovementSettings();
            s.leanMode = ActivationMode.Toggle;
            PlayerMovementLogic l = new PlayerMovementLogic(s);
            MovementInput left = new MovementInput();
            left.LeanLeftPressed = true;
            l.Step(left, Dt);
            Assert.AreEqual(-1, l.LeanDirection);
            l.Step(new MovementInput(), Dt);
            Assert.AreEqual(-1, l.LeanDirection);
            l.Step(left, Dt);
            Assert.AreEqual(0, l.LeanDirection);
            l.Step(left, Dt);
            MovementInput right = new MovementInput();
            right.LeanRightPressed = true;
            l.Step(right, Dt);
            Assert.AreEqual(1, l.LeanDirection);
        }

        [Test]
        public void Wall_BlocksLeanOnThatSideOnly()
        {
            PlayerMovementLogic l = new PlayerMovementLogic(new PlayerMovementSettings());
            MovementInput i = new MovementInput();
            i.LeanRightHeld = true;
            i.LeanRightBlocked = true;
            l.Step(i, 1f);
            Assert.AreEqual(0, l.LeanDirection);
            Assert.AreEqual(0f, l.LeanAmount, Tol);
            MovementInput j = new MovementInput();
            j.LeanLeftHeld = true;
            j.LeanRightBlocked = true;
            l.Step(j, 1f);
            Assert.AreEqual(-1, l.LeanDirection);
        }

        [Test]
        public void Lean_IsSuppressedWhileSprinting()
        {
            PlayerMovementLogic l = new PlayerMovementLogic(new PlayerMovementSettings());
            MovementInput i = Fwd();
            i.SprintHeld = true;
            i.LeanRightHeld = true;
            l.Step(i, Dt);
            Assert.IsTrue(l.IsSprinting);
            Assert.AreEqual(0, l.LeanDirection);
        }

        [Test]
        public void Lean_WorksWhileCrouchedAndProne()
        {
            PlayerMovementSettings s = new PlayerMovementSettings();
            MovementInput lean = new MovementInput();
            lean.LeanRightHeld = true;
            PlayerMovementLogic c = new PlayerMovementLogic(s);
            MovementInput t = new MovementInput();
            t.CrouchTapped = true;
            c.Step(t, Dt);
            c.Step(lean, Dt);
            Assert.AreEqual(Stance.Crouching, c.Stance);
            Assert.AreEqual(1, c.LeanDirection);
            PlayerMovementLogic p = Prone(s);
            p.Step(lean, Dt);
            Assert.AreEqual(Stance.Prone, p.Stance);
            Assert.AreEqual(1, p.LeanDirection);
        }
    }
}
