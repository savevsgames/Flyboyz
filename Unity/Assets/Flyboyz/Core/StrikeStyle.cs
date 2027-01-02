using System;

namespace Flyboyz.Core
{
    [Flags]
    public enum StrikeZone { None = 0, High = 1, Middle = 2, Low = 4, All = 7 }
    public enum StrikeWeight { Light, Heavy }

    public readonly struct StrikeRow
    {
        public readonly string Clip;
        public readonly StrikeKind Kind;
        public readonly double Contact;

        public StrikeRow(string clip, StrikeKind kind, double contact)
        {
            Clip = clip;
            Kind = kind;
            Contact = contact;
        }
    }

    public sealed class ZoneCover
    {
        public const float Seconds = 1;
        private StrikeZone zone;
        private double until;
        public void Reset() { zone = StrikeZone.None; until = 0; }
        public StrikeZone At(double now) => now < until ? zone : StrikeZone.None;

        public AttackOutcome Contact(EnemyState state, StrikeZone aim, StrikeWeight weight, double now, float duration)
        {
            var result = StrikeStyle.Resolve(state, aim, weight);
            if (result == AttackOutcome.GuardBroken) Reset();
            if (result != AttackOutcome.Hit || aim == StrikeZone.None) return result;
            if (At(now) == aim)
            {
                if (weight != StrikeWeight.Heavy) return AttackOutcome.Blocked;
                Reset();
                return AttackOutcome.GuardBroken;
            }
            zone = aim;
            until = now + duration;
            return result;
        }
    }

    public static class StrikeStyle
    {
        public const int AimBonus = 1;
        public const double BrokenSeconds = .90;
        public const string Id = "fly_kwan_do";
        private static StrikeRow Punch(string clip, double at = .18) => new StrikeRow(clip, StrikeKind.Punch, at);
        private static StrikeRow Kick(string clip, double at = .20) => new StrikeRow(clip, StrikeKind.Kick, at);
        // Rows are plain, high, middle and low. Columns follow the two punches and kick.
        private static readonly StrikeRow[,] Light =
        {
            { Punch("StrikePunch"), Punch("StrikePunchLeft"), Kick("StrikeSide") },
            { Punch("StrikeHighPunch"), Punch("StrikeHighPunch"), Kick("StrikeSide") },
            { Punch("StrikeHookRight", .22), Punch("StrikeHookLeft", .22), Kick("StrikeSide") },
            { Punch("StrikeLowPunch"), Punch("StrikeLowPunch"), Kick("StrikeLowKick") }
        };
        private static readonly StrikeRow[] Heavy =
            { Punch("HeavyPunch", .20), Punch("HeavyPunch", .20), Kick("HeavyKick", .28) };

        public static StrikeZone Aim(bool focused, StrikeZone selected) =>
            focused && (selected == StrikeZone.High || selected == StrikeZone.Middle || selected == StrikeZone.Low)
                ? selected : StrikeZone.None;

        public static StrikeRow Select(StrikeZone zone, StrikeWeight weight, int count)
        {
            if (count < 1) throw new ArgumentOutOfRangeException(nameof(count));
            int column = (count - 1) % 3;
            int row = zone == StrikeZone.High ? 1 : zone == StrikeZone.Middle ? 2 : zone == StrikeZone.Low ? 3 : 0;
            return weight == StrikeWeight.Heavy ? Heavy[column] : Light[row, column];
        }

        public static StrikeZone Guarded(EnemyState state) => state switch
        {
            EnemyState.Open => StrikeZone.None,
            EnemyState.Blocking or EnemyState.Attacking => StrikeZone.High | StrikeZone.Middle,
            _ => StrikeZone.All
        };

        public static AttackOutcome Resolve(EnemyState state, StrikeZone zone, StrikeWeight weight)
        {
            if (state == EnemyState.Parrying) return AttackOutcome.Parried;
            if (state == EnemyState.Open || (zone != StrikeZone.None && (Guarded(state) & zone) == 0))
                return AttackOutcome.Hit;
            return weight == StrikeWeight.Heavy ? AttackOutcome.GuardBroken : AttackOutcome.Blocked;
        }
    }

    // Each press has its own generation. A later click cannot charge an earlier queued one.
    public sealed class StrikeButton
    {
        public const double Threshold = .15, MissSeconds = .5;
        public int Generation { get; private set; }
        private double pressed, released;
        private bool down;
        public void Sample(double now, bool press, bool held)
        {
            if (press)
            {
                Generation++;
                pressed = now;
                down = true;
            }
            if (down && !held)
            {
                down = false;
                released = now;
            }
        }

        public bool Held(int id) => id == Generation && down;
        public double Duration(int id, double now) =>
            id > 0 && id == Generation ? Math.Max(0, (down ? now : released) - pressed) : 0;
        public bool Heavy(int id, double now) => id > 0 && id == Generation &&
            (down ? now : released) >= pressed + Threshold;
    }
}
