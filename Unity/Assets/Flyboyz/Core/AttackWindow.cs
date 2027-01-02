namespace Flyboyz.Core
{
    public enum AttackOutcome { None, Warning, Interrupted, Countered, Evaded, Hit, Blocked, Parried, GuardBroken }
    public enum EnemyState { Open, Blocking, Parrying, Attacking }
    public enum GuardState { None, Parry, Block }

    public sealed class GuardWindow
    {
        private double parryUntil, ready;
        private bool held;
        public void Reset() { held = false; parryUntil = ready = 0; }
        public void RewardParry() => ready = 0;

        // Read before acquisition. Changing targets while held requires a fresh press.
        public GuardState Step(double now, bool sameLock, bool press, bool down)
        {
            if (!sameLock) { held = false; parryUntil = 0; }
            else if (press)
            {
                if (now >= ready)
                {
                    parryUntil = now + AttackWindow.CounterTime;
                    ready = now + .50;
                }
                held = down;
            }
            else held &= down;
            return At(now);
        }

        public GuardState At(double now)
        {
            return now < parryUntil ? GuardState.Parry : held ? GuardState.Block : GuardState.None;
        }
    }

    // One attacker owns the warning until it resolves.
    public sealed class AttackWindow
    {
        public const double Windup = .70, Recovery = 1.20, CounterTime = .25;
        public const double CounteredRecovery = 1.55;
        private static double Duration(bool countered) => countered ? CounteredRecovery : Recovery;
        public bool Pending { get; private set; }
        public double Contact { get; private set; }
        private double next;

        public void Reset()
        {
            Pending = false;
            Contact = next = 0;
        }

        public AttackOutcome Step(double now, bool eligible, GuardState guard, bool evading, double recovery = Recovery)
        {
            if (!Pending)
            {
                if (!eligible || now < next || evading) return AttackOutcome.None;
                Pending = true;
                Contact = now + Windup;
                return AttackOutcome.Warning;
            }
            if (eligible && now < Contact) return AttackOutcome.None;
            Pending = false;
            next = now + (!evading && eligible && guard == GuardState.Parry ? CounteredRecovery : recovery);
            if (evading) return AttackOutcome.Evaded;
            if (!eligible) return AttackOutcome.Interrupted;
            if (guard == GuardState.Parry) return AttackOutcome.Countered;
            return guard == GuardState.Block ? AttackOutcome.Blocked : AttackOutcome.Hit;
        }

        // Resolution of an interrupted swing starts a recovery clock of its own.
        // It must never shorten an existing guard break on the same enemy clock.
        public static EnemyState AfterSwing(double now, double resolvedAt, bool countered,
            double brokenUntil, bool pressured)
        {
            if (now < brokenUntil) return EnemyState.Open;
            return pressured ? EnemyState.Blocking : RecoveryState(now - resolvedAt, countered);
        }

        public static EnemyState RecoveryState(double elapsed, bool countered = false)
        {
            if (elapsed < (countered ? .95 : .60) || elapsed >= Duration(countered)) return EnemyState.Open;
            return elapsed < Duration(countered) - CounterTime ? EnemyState.Blocking : EnemyState.Parrying;
        }

        public static AttackOutcome Defend(EnemyState state) =>
            state == EnemyState.Open ? AttackOutcome.Hit :
            state == EnemyState.Parrying ? AttackOutcome.Parried : AttackOutcome.Blocked;
    }
}
