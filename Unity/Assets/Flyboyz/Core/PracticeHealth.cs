namespace Flyboyz.Core
{
    // A practice partner gets a turn after a short uninterrupted string of contacts.
    public sealed class PartnerPressure
    {
        public const int Limit = 2;
        public const double ChainGap = .8, GuardDuration = .65;
        public const float CloseSpeed = 6, AssistRange = 9;
        private int hits;
        private double last, until;

        public void Reset()
        {
            hits = 0;
            last = until = double.NegativeInfinity;
        }

        public bool Guarding(double now) => now < until;

        public bool Record(double now)
        {
            if (Guarding(now)) return false;
            if (now - last > ChainGap) hits = 0;
            last = now;
            if (++hits < Limit) return false;
            hits = 0;
            until = now + GuardDuration;
            return true;
        }
    }

    public sealed class PracticeHealth
    {
        public const int Maximum = 4;
        public const double StaggerSeconds = .3;
        public int Remaining { get; private set; } = Maximum;
        public bool KnockedOut => Remaining == 0;
        private double staggerUntil;

        public bool IsStaggered(double now) => !KnockedOut && now < staggerUntil;

        public bool Apply(StrikeKind kind, double now, int bonus = 0)
        {
            if (KnockedOut) return false;
            Remaining = System.Math.Max(0, Remaining - System.Math.Max(0, bonus) - (kind == StrikeKind.Kick ? 2 : 1));
            staggerUntil = now + StaggerSeconds;
            return true;
        }

        public void Reset()
        {
            Remaining = Maximum;
            staggerUntil = 0;
        }
    }
}
