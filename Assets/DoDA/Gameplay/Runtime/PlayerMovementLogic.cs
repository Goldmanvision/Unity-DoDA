using System;

namespace DoDA.Gameplay
{
    public enum SpeedMode { Walk, Run }

    // Standing is the tallest. A higher enum value is a shorter stance.
    public enum Stance { Standing, Crouching, Prone }

    public struct MovementInput
    {
        public float MoveForward;
        public float MoveRight;
        public bool SprintHeld;
        public bool SprintPressed;
        public bool CrouchHeld;
        public bool CrouchTapped;
        public bool CrouchHoldStarted;
        public bool PronePressed;
        public bool WalkRunTogglePressed;
        public bool LeanLeftHeld;
        public bool LeanLeftPressed;
        public bool LeanRightHeld;
        public bool LeanRightPressed;
        public bool StandBlocked;
        public bool CrouchBlocked;
        public bool TipToeBlocked;
        public bool LeanLeftBlocked;
        public bool LeanRightBlocked;
    }

    // Ticket 22: stance, speed, lean and tip-toe rules with no engine dependency.
    public class PlayerMovementLogic
    {
        private const float ForwardThreshold = 0.1f;

        private readonly PlayerMovementSettings settings;
        private bool sprintLatched;
        private int leanLatched;
        private float soloLeanSeconds;
        private bool chordLockout;

        public SpeedMode SpeedMode { get; private set; }
        public Stance Stance { get; private set; }
        public bool IsCrouching { get { return Stance == Stance.Crouching; } }
        public bool IsProne { get { return Stance == Stance.Prone; } }
        public bool IsSprinting { get; private set; }
        public float Speed { get; private set; }
        public float Height { get; private set; }
        public float EyeHeight { get; private set; }
        public float LeanAmount { get; private set; }
        public int LeanDirection { get; private set; }
        public bool LeanAimActive { get { return LeanDirection != 0 || chordLockout; } }
        public float TipToeAmount { get; private set; }
        public float LeanOffset { get { return LeanAmount * settings.leanOffset; } }
        public float LeanRollDegrees { get { return -LeanAmount * settings.leanRollDegrees; } }

        public PlayerMovementLogic(PlayerMovementSettings settings)
        {
            if (settings == null) throw new ArgumentNullException("settings");
            this.settings = settings;
            SpeedMode = SpeedMode.Walk;
            Stance = Stance.Standing;
            Speed = settings.walkSpeed;
            Height = settings.standingHeight;
            EyeHeight = settings.standingEyeHeight;
        }

        public float HeightFor(Stance stance)
        {
            switch (stance)
            {
                case Stance.Crouching: return settings.standingHeight * settings.crouchHeightFraction;
                case Stance.Prone: return settings.standingHeight * settings.proneHeightFraction;
                default: return settings.standingHeight;
            }
        }

        // Hold-mode lean with a short chord window: Q+E together means tip-toe, never a sideways lean.
        private int ChordFilteredLean(MovementInput input, float deltaTime)
        {
            bool left = input.LeanLeftHeld;
            bool right = input.LeanRightHeld;
            if (!left && !right)
            {
                soloLeanSeconds = 0f;
                chordLockout = false;
                return 0;
            }
            if (left && right) chordLockout = true;
            if (chordLockout)
            {
                soloLeanSeconds = 0f;
                return 0;
            }
            soloLeanSeconds += deltaTime;
            if (soloLeanSeconds < settings.leanChordSeconds) return 0;
            return right ? 1 : -1;
        }

        // Standing tip-toe is a small placeholder raise until the ledge peek (raycasts over low cover) is designed.
        public float TipToeEyeHeightFor(Stance stance)
        {
            switch (stance)
            {
                case Stance.Crouching: return settings.standingEyeHeight * settings.crouchTipToeEyeFraction;
                case Stance.Prone: return settings.standingEyeHeight * settings.crouchHeightFraction;
                default: return settings.standingEyeHeight + settings.tipToeRaise;
            }
        }

        public void Step(MovementInput input, float deltaTime)
        {
            if (input.WalkRunTogglePressed) SpeedMode = SpeedMode == SpeedMode.Walk ? SpeedMode.Run : SpeedMode.Walk;

            Stance desired = Stance;
            if (settings.crouchMode == ActivationMode.Toggle)
            {
                if (input.CrouchTapped) desired = Stance == Stance.Crouching ? Stance.Standing : Stance.Crouching;
                if (input.CrouchHoldStarted || input.PronePressed) desired = Stance == Stance.Prone ? Stance.Standing : Stance.Prone;
            }
            else
            {
                if (input.PronePressed) desired = Stance == Stance.Prone ? Stance.Standing : Stance.Prone;
                else if (desired != Stance.Prone || input.CrouchHeld) desired = input.CrouchHeld ? Stance.Crouching : Stance.Standing;
            }
            Stance allowed = input.StandBlocked ? (input.CrouchBlocked ? Stance.Prone : Stance.Crouching) : Stance.Standing;
            if ((int)desired < (int)allowed) desired = allowed;
            Stance = desired;

            bool movingForward = input.MoveForward > ForwardThreshold;
            bool upright = Stance == Stance.Standing;
            if (settings.sprintMode == ActivationMode.Toggle)
            {
                if (input.SprintPressed) sprintLatched = !sprintLatched;
                if (!movingForward || !upright) sprintLatched = false;
            }
            bool sprintWanted = settings.sprintMode == ActivationMode.Toggle ? sprintLatched : input.SprintHeld;
            IsSprinting = sprintWanted && movingForward && upright;

            float baseSpeed = IsSprinting ? settings.sprintSpeed : (SpeedMode == SpeedMode.Run ? settings.runSpeed : settings.walkSpeed);
            if (Stance == Stance.Crouching) baseSpeed *= settings.crouchSpeedMultiplier;
            else if (Stance == Stance.Prone) baseSpeed *= settings.proneSpeedMultiplier;
            Speed = baseSpeed;

            int dir;
            if (settings.leanMode == ActivationMode.Toggle)
            {
                if (input.LeanLeftPressed) leanLatched = leanLatched == -1 ? 0 : -1;
                if (input.LeanRightPressed) leanLatched = leanLatched == 1 ? 0 : 1;
                dir = leanLatched;
            }
            else
            {
                dir = ChordFilteredLean(input, deltaTime);
            }
            if (IsSprinting && !settings.allowLeanWhileSprinting) dir = 0;
            if (dir < 0 && input.LeanLeftBlocked) dir = 0;
            if (dir > 0 && input.LeanRightBlocked) dir = 0;
            LeanDirection = dir;
            LeanAmount = MoveToward(LeanAmount, dir, settings.leanSpeed * deltaTime);

            bool tipToe = input.LeanLeftHeld && input.LeanRightHeld && !input.TipToeBlocked;
            TipToeAmount = MoveToward(TipToeAmount, tipToe ? 1f : 0f, settings.leanSpeed * deltaTime);

            Height = MoveToward(Height, HeightFor(Stance), settings.stanceChangeSpeed * deltaTime);
            float ratio = settings.standingHeight > 0.0001f ? Height / settings.standingHeight : 1f;
            float baseEye = settings.standingEyeHeight * ratio;
            float tipToeEye = Math.Max(baseEye, TipToeEyeHeightFor(Stance));
            EyeHeight = baseEye + (tipToeEye - baseEye) * TipToeAmount;
        }

        private static float MoveToward(float current, float target, float maxDelta)
        {
            if (maxDelta < 0f) maxDelta = 0f;
            float diff = target - current;
            if (Math.Abs(diff) <= maxDelta) return target;
            return current + (diff > 0f ? maxDelta : -maxDelta);
        }
    }
}
