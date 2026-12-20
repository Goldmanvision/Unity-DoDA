using System;

namespace DoDA.Gameplay
{
    /// <summary>Whether the player walks or runs by default. Sprint is separate and is not part of this mode.</summary>
    public enum SpeedMode { Walk, Run }

    /// <summary>The stance of the player. Standing is the tallest. A higher enum value is a shorter stance.</summary>
    public enum Stance { Standing, Crouching, Prone }

    /// <summary>
    /// One frame of movement input and of the blocking checks the rules need. The caller fills it and passes it to Step.
    /// </summary>
    public struct MovementInput
    {
        /// <summary>Forward (positive) or back (negative) movement input. Sprint needs a value above 0.1.</summary>
        public float MoveForward;
        /// <summary>Sideways movement input. Positive is right.</summary>
        public float MoveRight;
        /// <summary>True while the sprint key is held. Used when sprint is in hold mode.</summary>
        public bool SprintHeld;
        /// <summary>True on the frame the sprint key is pressed. Used when sprint is in toggle mode.</summary>
        public bool SprintPressed;
        /// <summary>True while the crouch key is held. Used when crouch is in hold mode.</summary>
        public bool CrouchHeld;
        /// <summary>
        /// True on the frame a crouch press counts as a tap. It toggles crouch when crouch is in toggle mode.
        /// </summary>
        public bool CrouchTapped;
        /// <summary>
        /// True on the frame a crouch press counts as a hold. It toggles prone when crouch is in toggle mode.
        /// </summary>
        public bool CrouchHoldStarted;
        /// <summary>True on the frame the prone key is pressed. It toggles prone.</summary>
        public bool PronePressed;
        /// <summary>True on the frame the walk and run toggle is pressed.</summary>
        public bool WalkRunTogglePressed;
        /// <summary>True while the lean left key is held. Left and right held together mean tip-toe.</summary>
        public bool LeanLeftHeld;
        /// <summary>True on the frame the lean left key is pressed. Used when lean is in toggle mode.</summary>
        public bool LeanLeftPressed;
        /// <summary>True while the lean right key is held. Left and right held together mean tip-toe.</summary>
        public bool LeanRightHeld;
        /// <summary>True on the frame the lean right key is pressed. Used when lean is in toggle mode.</summary>
        public bool LeanRightPressed;
        /// <summary>
        /// True when something blocks the player from standing, so the stance cannot be taller than crouching.
        /// </summary>
        public bool StandBlocked;
        /// <summary>
        /// True when something also blocks crouching, so the player stays prone. It matters only while StandBlocked is true.
        /// </summary>
        public bool CrouchBlocked;
        /// <summary>True when something blocks tip-toe.</summary>
        public bool TipToeBlocked;
        /// <summary>True when something blocks a lean to the left.</summary>
        public bool LeanLeftBlocked;
        /// <summary>True when something blocks a lean to the right.</summary>
        public bool LeanRightBlocked;
    }

    /// <summary>
    /// The stance, speed, lean and tip-toe rules, with no engine dependency.
    /// </summary>
    /// <remarks>Ticket 22.</remarks>
    public class PlayerMovementLogic
    {
        private const float ForwardThreshold = 0.1f;

        private readonly PlayerMovementSettings settings;
        private bool sprintLatched;
        private int leanLatched;
        private float soloLeanSeconds;
        private bool chordLockout;

        /// <summary>Whether the player walks or runs by default.</summary>
        public SpeedMode SpeedMode { get; private set; }
        /// <summary>The current stance.</summary>
        public Stance Stance { get; private set; }
        /// <summary>Whether the player is crouching.</summary>
        public bool IsCrouching { get { return Stance == Stance.Crouching; } }
        /// <summary>Whether the player is prone.</summary>
        public bool IsProne { get { return Stance == Stance.Prone; } }
        /// <summary>
        /// Whether the player is sprinting: sprint is wanted, the player moves forward and stands upright.
        /// </summary>
        public bool IsSprinting { get; private set; }
        /// <summary>The movement speed in units per second for the current gait and stance.</summary>
        public float Speed { get; private set; }
        /// <summary>The current capsule height in units. It moves toward the height of the stance.</summary>
        public float Height { get; private set; }
        /// <summary>The current eye height in units, including the tip-toe raise.</summary>
        public float EyeHeight { get; private set; }
        /// <summary>How far the lean has moved, from -1 (left) to 1 (right).</summary>
        public float LeanAmount { get; private set; }
        /// <summary>The lean wanted after the checks: -1 left, 0 none, 1 right.</summary>
        public int LeanDirection { get; private set; }
        /// <summary>True while a lean is wanted or the left and right lean keys are still held together.</summary>
        public bool LeanAimActive { get { return LeanDirection != 0 || chordLockout; } }
        /// <summary>How far the tip-toe raise has moved, from 0 to 1.</summary>
        public float TipToeAmount { get; private set; }
        /// <summary>The sideways offset of the view for the current lean.</summary>
        public float LeanOffset { get { return LeanAmount * settings.leanOffset; } }
        /// <summary>
        /// The roll of the view in degrees for the current lean. Leaning right rolls the view to a negative angle.
        /// </summary>
        public float LeanRollDegrees { get { return -LeanAmount * settings.leanRollDegrees; } }

        /// <summary>
        /// Creates the rules from the settings, starting standing and walking.
        /// </summary>
        /// <remarks>Throws ArgumentNullException when the settings are null.</remarks>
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

        /// <summary>The capsule height for a stance: the standing height times the crouch or prone fraction.</summary>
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

        /// <summary>
        /// The eye height that tip-toe reaches in a stance.
        /// </summary>
        /// <remarks>Standing tip-toe is a small placeholder raise until the ledge peek (raycasts over low cover) is designed.</remarks>
        public float TipToeEyeHeightFor(Stance stance)
        {
            switch (stance)
            {
                case Stance.Crouching: return settings.standingEyeHeight * settings.crouchTipToeEyeFraction;
                case Stance.Prone: return settings.standingEyeHeight * settings.crouchHeightFraction;
                default: return settings.standingEyeHeight + settings.tipToeRaise;
            }
        }

        /// <summary>
        /// Advances the rules by one frame: stance, speed, sprint, lean, tip-toe, height and eye height.
        /// </summary>
        /// <param name="deltaTime">The seconds since the last step.</param>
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
