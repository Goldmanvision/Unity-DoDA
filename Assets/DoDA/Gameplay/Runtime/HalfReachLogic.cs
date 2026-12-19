using System;

namespace DoDA.Gameplay
{
    // Reach and Back belong to the empty-hand reach. Lower, RaiseEmpty, LowerNew and RaiseHeld are the four steps
    // of the occupied-hand sequence.
    public enum ReachPhase { Idle, Out, Back, Lower, RaiseEmpty, LowerNew, RaiseHeld }

    // Reach: the empty hand reaches out half-way. LowerRise: the occupied hand plays the four-step sequence.
    public enum ReachStyle { Reach, LowerRise }

    // Ticket 28: the timing rules of the half-reach placeholder animation. Amount runs 0 to 1.
    // Reach: 1 is the half-way point of the reach. The peak is signaled once per start. Looking away or firing stops the repeat.
    // LowerRise (owner decision, December 19, 2026), four steps, where Amount 1 is the lowest point of the hand:
    //   1 Lower: the held item is put away. 2 RaiseEmpty: the empty hand rises, and the interaction is signaled at the top.
    //   3 LowerNew: the new item is put away. 4 RaiseHeld: the hand rises with what it held before.
    // Looking away before the interaction reverses to RaiseHeld. After the interaction the sequence always plays through.
    // Firing is ignored by the sequence, and BlocksFire tells the shooter to hold fire while it plays. The sequence never repeats.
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
        public bool HandEmpty { get { return Phase == ReachPhase.RaiseEmpty || Phase == ReachPhase.LowerNew; } }
        public bool BlocksFire { get { return Active && Style == ReachStyle.LowerRise; } }

        public HalfReachLogic(float outSeconds, float backSeconds)
        {
            this.outSeconds = Math.Max(0.01f, outSeconds);
            this.backSeconds = Math.Max(0.01f, backSeconds);
        }

        public void Start(ReachStyle style, bool repeat)
        {
            if (Active) return;
            Style = style;
            this.repeat = repeat && style == ReachStyle.Reach;
            Phase = style == ReachStyle.LowerRise ? ReachPhase.Lower : ReachPhase.Out;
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
            else if ((Phase == ReachPhase.Lower || Phase == ReachPhase.RaiseEmpty) && !peakSignaled) Phase = ReachPhase.RaiseHeld;
        }

        public void Update(float dt, bool targetValid, bool fired)
        {
            if (!Active) return;
            if (Style == ReachStyle.Reach)
            {
                if (fired || !targetValid) Cancel();
            }
            else if (!targetValid && !peakSignaled)
            {
                Cancel();
            }
            switch (Phase)
            {
                case ReachPhase.Out:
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
                    break;
                case ReachPhase.Back:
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
                    break;
                case ReachPhase.Lower:
                    Amount += dt / backSeconds;
                    if (Amount >= 1f)
                    {
                        Amount = 1f;
                        Phase = ReachPhase.RaiseEmpty;
                    }
                    break;
                case ReachPhase.RaiseEmpty:
                    Amount -= dt / outSeconds;
                    if (Amount <= 0f)
                    {
                        Amount = 0f;
                        Phase = ReachPhase.LowerNew;
                        peakSignaled = true;
                        peakPending = true;
                    }
                    break;
                case ReachPhase.LowerNew:
                    Amount += dt / backSeconds;
                    if (Amount >= 1f)
                    {
                        Amount = 1f;
                        Phase = ReachPhase.RaiseHeld;
                    }
                    break;
                case ReachPhase.RaiseHeld:
                    Amount -= dt / outSeconds;
                    if (Amount <= 0f)
                    {
                        Amount = 0f;
                        Phase = ReachPhase.Idle;
                    }
                    break;
            }
        }
    }
}