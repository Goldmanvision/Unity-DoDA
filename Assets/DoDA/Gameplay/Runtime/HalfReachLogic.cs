using System;

namespace DoDA.Gameplay
{
    /// <summary>
    /// The phase of the half-reach animation. Reach and Back belong to the empty-hand reach. Lower, RaiseEmpty, LowerNew and RaiseHeld are the four steps of the occupied-hand sequence.
    /// </summary>
    /// <remarks>Idle means nothing is playing. Out and Back are the two halves of the empty-hand reach.</remarks>
    public enum ReachPhase { Idle, Out, Back, Lower, RaiseEmpty, LowerNew, RaiseHeld }

    /// <summary>
    /// The style of the animation. Reach: the empty hand reaches out half-way. LowerRise: the occupied hand plays the four-step sequence.
    /// </summary>
    public enum ReachStyle { Reach, LowerRise }

    /// <summary>
    /// The timing rules of the half-reach placeholder animation. Amount runs 0 to 1.
    /// </summary>
    /// <remarks>
    /// Ticket 28. Reach: 1 is the half-way point of the reach. The peak is signaled once per start. Looking away or firing stops the repeat.
    /// LowerRise (owner decision, December 19, 2026), four steps, where Amount 1 is the lowest point of the hand:
    /// 1 Lower: the held item is put away. 2 RaiseEmpty: the empty hand rises, and the interaction is signaled at the top.
    /// 3 LowerNew: the new item is put away. 4 RaiseHeld: the hand rises with what it held before.
    /// Looking away before the interaction reverses to RaiseHeld. After the interaction the sequence always plays through.
    /// Firing is ignored by the sequence, and BlocksFire tells the shooter to hold fire while it plays. The sequence never repeats.
    /// </remarks>
    public sealed class HalfReachLogic
    {
        private readonly float outSeconds;
        private readonly float backSeconds;
        private bool repeat;
        private bool peakSignaled;
        private bool peakPending;

        /// <summary>The current phase. Idle when nothing is playing.</summary>
        public ReachPhase Phase { get; private set; }
        /// <summary>The style of the animation that is playing, or that played last.</summary>
        public ReachStyle Style { get; private set; }
        /// <summary>
        /// How far the hand has moved, 0 to 1. For Reach, 1 is the half-way point; for LowerRise, 1 is the lowest point of the hand.
        /// </summary>
        public float Amount { get; private set; }
        /// <summary>How many reach cycles have started since Start. It stays 1 unless the reach repeats.</summary>
        public int Cycles { get; private set; }
        /// <summary>Whether an animation is playing.</summary>
        public bool Active { get { return Phase != ReachPhase.Idle; } }
        /// <summary>True while the occupied hand holds nothing, during RaiseEmpty and LowerNew.</summary>
        public bool HandEmpty { get { return Phase == ReachPhase.RaiseEmpty || Phase == ReachPhase.LowerNew; } }
        /// <summary>True while a LowerRise sequence plays. The shooter holds fire during it.</summary>
        public bool BlocksFire { get { return Active && Style == ReachStyle.LowerRise; } }

        /// <summary>
        /// Creates the timing rules. Both times are at least 0.01 seconds.
        /// </summary>
        /// <param name="outSeconds">Seconds for the reach out, and for each rise in the four-step sequence.</param>
        /// <param name="backSeconds">Seconds for the reach back, and for each lowering step in the four-step sequence.</param>
        public HalfReachLogic(float outSeconds, float backSeconds)
        {
            this.outSeconds = Math.Max(0.01f, outSeconds);
            this.backSeconds = Math.Max(0.01f, backSeconds);
        }

        /// <summary>
        /// Starts a reach or a sequence. It does nothing while one is already playing.
        /// </summary>
        /// <param name="repeat">Whether the reach repeats until it is cancelled. It is ignored for LowerRise.</param>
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

        /// <summary>
        /// Returns true once after the peak of the reach or the interaction point of the sequence, then clears it.
        /// </summary>
        public bool ConsumePeak()
        {
            bool p = peakPending;
            peakPending = false;
            return p;
        }

        /// <summary>
        /// Stops any repeat and turns the animation back: an outgoing reach goes back, and a sequence that has not yet signaled the interaction reverses to RaiseHeld.
        /// </summary>
        public void Cancel()
        {
            repeat = false;
            if (Phase == ReachPhase.Out) Phase = ReachPhase.Back;
            else if ((Phase == ReachPhase.Lower || Phase == ReachPhase.RaiseEmpty) && !peakSignaled) Phase = ReachPhase.RaiseHeld;
        }

        /// <summary>
        /// Advances the animation by dt seconds. Looking away or firing cancels a Reach; looking away before the interaction cancels a LowerRise, and firing does not change it.
        /// </summary>
        /// <param name="targetValid">False when the player looked away from the target.</param>
        /// <param name="fired">True when the player fired this frame.</param>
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