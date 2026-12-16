namespace DoDA.Gameplay
{
    // Tells a tap (short press, reported on release) from a hold (press kept past a threshold) for one key.
    public class PressTimer
    {
        private bool wasPressed;
        private float duration;

        public bool Tapped { get; private set; }
        public bool HoldStarted { get; private set; }
        public bool HeldLong { get; private set; }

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
