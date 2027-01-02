using System;

namespace Flyboyz.Core
{
    // Slot order matches SquadFormation.Actor and the pod numbers.
    public enum Veteran { Second, Tiny, Jackpot, Scout }
    public enum Duty { Away, Following, Fighting }
    public enum SupportMove { None, Call, Hold, Trap, Ambush }

    public sealed class SquadRoles
    {
        public const float CallRange = 18, HoldRange = 2.4f, TrapRange = 9, AmbushRange = 2.2f;
        public const float HoldSeconds = 1.25f, TrapSeconds = 1.8f, ShieldRange = 3.5f, ShieldRecovery = 3;
        public const float RearDot = -.6f;
        private static readonly float[] Ranges = { CallRange, HoldRange, TrapRange, AmbushRange };
        private static readonly float[] Recharge = { 4, 3, 5, 2 };
        private readonly Duty[] duty = new Duty[SquadFormation.Count];
        private readonly double[] ready = new double[SquadFormation.Count];
        private double shield;
        public int Interceptions { get; private set; }
        public Duty State(Veteran who) => duty[(int)who];
        public bool Concealed(double now) => State(Veteran.Scout) == Duty.Fighting && now >= ready[(int)Veteran.Scout];

        public void Leave(Veteran who) => duty[(int)who] = Duty.Away;
        public void Rally(Veteran who) => duty[(int)who] = Duty.Following;
        public bool Engage(Veteran who)
        {
            if (State(who) == Duty.Away) return false;
            duty[(int)who] = Duty.Fighting;
            return true;
        }

        public void Retry()
        {
            shield = 0;
            Interceptions = 0;
            Array.Clear(ready, 0, ready.Length);
            for (int i = 0; i < duty.Length; i++)
                if (duty[i] == Duty.Fighting) duty[i] = Duty.Following;
        }

        public bool Intercept(double now, float distance, bool clear)
        {
            if (!clear || State(Veteran.Tiny) != Duty.Fighting || now < shield ||
                !(distance >= 0 && distance <= ShieldRange)) return false;
            shield = now + ShieldRecovery;
            Interceptions++;
            return true;
        }

        public SupportMove Act(Veteran who, double now, float distance, bool clear, float facingDot)
        {
            int slot = (int)who;
            if (!clear || State(who) != Duty.Fighting || now < ready[slot] ||
                !(distance >= 0 && distance <= Ranges[slot]) ||
                (who == Veteran.Scout && !(facingDot <= RearDot))) return SupportMove.None;
            ready[slot] = now + Recharge[slot];
            return who switch
            {
                Veteran.Second => SupportMove.Call,
                Veteran.Tiny => SupportMove.Hold,
                Veteran.Jackpot => SupportMove.Trap,
                _ => SupportMove.Ambush
            };
        }
    }
}
