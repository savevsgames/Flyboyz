namespace Flyboyz.Core
{
    public enum AttackOutcome { None, Warning, Interrupted, Countered, Evaded, Hit }

    // One attacker owns the warning until it resolves. Do not catch up multiple attacks after a hitch.
    public sealed class AttackWindow
    {
        public const double Windup = .70, Recovery = 1.20, CounterTime = .25, EvadeTime = .35;
        public bool Pending { get; private set; }
        public double Contact { get; private set; }
        private double next;

        public void Reset()
        {
            Pending = false;
            Contact = next = 0;
        }

        public AttackOutcome Step(double now, bool eligible, bool counter, bool evade)
        {
            if (!Pending)
            {
                if (!eligible || now < next) return AttackOutcome.None;
                Pending = true;
                Contact = now + Windup;
                return AttackOutcome.Warning;
            }

            AttackOutcome result;
            if (!eligible) result = AttackOutcome.Interrupted;
            else if (now >= Contact) result = AttackOutcome.Hit;
            else if (counter && now >= Contact - CounterTime) result = AttackOutcome.Countered;
            else if (evade && now >= Contact - EvadeTime) result = AttackOutcome.Evaded;
            else return AttackOutcome.None;
            Pending = false;
            next = now + Recovery;
            return result;
        }
    }
}
