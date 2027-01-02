using System;

namespace Flyboyz.Core
{
    // Input time is game time: the menu can scale both lanes together.
    public sealed class FlyTime
    {
        public const float FocusRate = .25f, PlayerRate = 1f, DrainPerSecond = .25f;
        public bool RequiresLock { get; set; } = true;
        public bool Active { get; private set; }
        public float EnemyRate => Active ? FocusRate : 1;
        public event Action<bool> Changed;
        private bool mustRelease;
        private double origin, elapsed;
        public double EnemyTime(double now) => elapsed + (now - origin) * EnemyRate;
        public double PlayerDeadline(double now, double enemyDeadline) =>
            now + (enemyDeadline - EnemyTime(now)) / EnemyRate;

        public void Set(double now, bool held, bool locked, bool available)
        {
            if (!held) mustRelease = false;
            if (held && !available) mustRelease = true;
            bool next = held && (!RequiresLock || locked) && available && !mustRelease;
            if (next == Active) return;
            elapsed = EnemyTime(now);
            origin = now;
            Active = next;
            Changed?.Invoke(next);
        }
    }
}
