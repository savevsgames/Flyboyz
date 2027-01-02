namespace Flyboyz.Core
{
    public sealed class PracticeHealth
    {
        public const int Maximum = 4;
        public const double StaggerSeconds = .3;
        public int Remaining { get; private set; } = Maximum;
        public bool KnockedOut => Remaining == 0;
        private double staggerUntil;

        public bool IsStaggered(double now) => !KnockedOut && now < staggerUntil;

        public bool Apply(StrikeKind kind, double now)
        {
            if (KnockedOut) return false;
            Remaining = System.Math.Max(0, Remaining - (kind == StrikeKind.Kick ? 2 : 1));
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
