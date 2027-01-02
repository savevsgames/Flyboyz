using System;

namespace Flyboyz.Core
{
    [Serializable]
    public struct BoostTuning
    {
        public float Duration, Delay, Refill, Restart;
        public static BoostTuning Default => new BoostTuning
        {
            Duration = 6f, Delay = .75f, Refill = 3f, Restart = .25f
        };

        public bool Valid => Duration > 0 && Delay >= 0 && Refill > 0 && Restart > 0 &&
            Restart <= 1 && !float.IsInfinity(Duration + Delay + Refill);
    }

    // Decide before movement, charge only after the capsule actually travels.
    public sealed class FlightStamina
    {
        private double remaining = 1, delay;
        public float Value => (float)remaining;
        public bool Available { get; private set; } = true;
        public bool IsBoosting { get; private set; }

        public void Reset()
        {
            remaining = 1;
            delay = 0;
            Available = true;
            IsBoosting = false;
        }

        public bool TrySpend(float cost, BoostTuning tuning, float refillDelay = 0)
        {
            if (!tuning.Valid || !(refillDelay >= 0) || float.IsInfinity(refillDelay) || !(cost >= 0 && cost <= 1)) throw new ArgumentException("Invalid attack cost");
            if (cost == 0) return true;
            if (remaining + 1e-7 < cost) return false;
            remaining -= cost;
            delay = Math.Max(delay, Math.Max(refillDelay, tuning.Delay));
            if (remaining <= 1e-7)
            {
                remaining = 0;
                Available = IsBoosting = false;
            }
            return true;
        }

        public void Step(bool movingBoost, BoostTuning tuning, float dt, bool focused = false)
        {
            if (!tuning.Valid || !(dt > 0) || float.IsInfinity(dt))
                throw new ArgumentException("Invalid stamina timing.");
            if (Available && (movingBoost || focused))
            {
                if (movingBoost) remaining -= (double)dt / tuning.Duration;
                if (focused) remaining -= (double)dt * FlyTime.DrainPerSecond;
                delay = Math.Max(tuning.Delay, delay - dt);
                if (remaining <= 1e-7)
                {
                    remaining = 0;
                    Available = false;
                }
                IsBoosting = Available && movingBoost;
                return;
            }

            IsBoosting = false;
            double wait = Math.Min(dt, delay);
            delay -= wait;
            remaining = Math.Min(1, remaining + (dt - wait) / tuning.Refill);
            if (remaining + 1e-7 >= tuning.Restart) Available = true;
        }
    }
}
