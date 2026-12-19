using System;

namespace DoDA.Gameplay
{
    public enum ReachPhase { Idle, Out, Back }

    // Reach: the empty hand reaches out half-way. LowerRise: the full hand lowers and rises empty.
    public enum ReachStyle { Reach, LowerRise }

    // Ticket 28: the timing rules of the half-reach placeholder animation. Amount runs 0 to 1, where 1 is the peak
    // (the half-way point of the reach, or the lowest point of the hand). The peak is signaled once per start,
    // so the interaction happens once even when the animation repeats. Looking away or firing stops the repeat.
    public sealed class HalfReachLogic
    {
        private readonly float outSeconds;
        private readonly float backSeconds;
        private bool repeat;
        private bool peakSignaled;
        private bool peakPending;

        public ReachPhase Phase { get; private set; }
        public ReachStyle Style { get; private set; }
        public float Amount { get; private set; }
        public int Cycles { get; private set; }
        public bool Active { get { return Phase != ReachPhase.Idle; } }

        public HalfReachLogic(float outSeconds, float backSeconds)
        {
            this.outSeconds = Math.Max(0.01f, outSeconds);
            this.backSeconds = Math.Max(0.01f, backSeconds);
        }

        public void Start(ReachStyle style, bool repeat)
        {
            if (Active) return;
            Style = style;
            this.repeat = repeat;
            Phase = ReachPhase.Out;
            Amount = 0f;
            Cycles = 1;
            peakSignaled = false;
            peakPending = false;
        }

        public bool ConsumePeak()
        {
            bool p = peakPending;
            peakPending = false;
            return p;
        }

        public void Cancel()
        {
            repeat = false;
            if (Phase == ReachPhase.Out) Phase = ReachPhase.Back;
        }

        public void Update(float dt, bool targetValid, bool fired)
        {
            if (!Active) return;
            if (fired || !targetValid) Cancel();
            if (Phase == ReachPhase.Out)
            {
                Amount += dt / outSeconds;
                if (Amount >= 1f)
                {
                    Amount = 1f;
                    Phase = ReachPhase.Back;
                    if (!peakSignaled)
                    {
                        peakSignaled = true;
                        peakPending = true;
                    }
                }
            }
            else
            {
                Amount -= dt / backSeconds;
                if (Amount <= 0f)
                {
                    Amount = 0f;
                    if (repeat)
                    {
                        Phase = ReachPhase.Out;
                        Cycles++;
                    }
                    else
                    {
                        Phase = ReachPhase.Idle;
                    }
                }
            }
        }
    }
}