namespace DoDA.Gameplay
{
    /// <summary>
    /// Tells a tap (short press, reported on release) from a hold (press kept past a threshold) for one key.
    /// </summary>
    public class PressTimer
    {
        private bool wasPressed;
        private float duration;

        /// <summary>True for one update when a short press is released.</summary>
        public bool Tapped { get; private set; }
        /// <summary>True for one update when the press has been held long enough to count as a hold.</summary>
        public bool HoldStarted { get; private set; }
        /// <summary>True while the press is held past the hold threshold.</summary>
        public bool HeldLong { get; private set; }

        /// <summary>
        /// Feeds one frame of the key state.
        /// </summary>
        /// <param name="pressed">Whether the key is down.</param>
        /// <param name="deltaTime">The seconds since the last update.</param>
        /// <param name="tapMaxSeconds">The longest press, in seconds, that still counts as a tap.</param>
        /// <param name="holdSeconds">The press length, in seconds, after which it counts as a hold.</param>
        public void Update(bool pressed, float deltaTime, float tapMaxSeconds, float holdSeconds)
        {
            Tapped = false;
            HoldStarted = false;
            if (pressed)
            {
                duration = wasPressed ? duration + deltaTime : 0f;
                bool nowLong = duration >= holdSeconds;
                if (nowLong && !HeldLong) HoldStarted = true;
                HeldLong = nowLong;
            }
            else
            {
                if (wasPressed) Tapped = !HeldLong && duration + deltaTime <= tapMaxSeconds;
                HeldLong = false;
                duration = 0f;
            }
            wasPressed = pressed;
        }
    }
}
