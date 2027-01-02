using System;

namespace Flyboyz.Core
{
    // Track wounds in hit units. Buying toughness adds capacity without healing old hits.
    public sealed class PilotHealth
    {
        public const float BaseHits = 4, Delay = 4, HitsPerSecond = .5f;
        private readonly float capacity, delay, rate;
        private double wounds, wait, carry;
        public CampaignProgress Progress { get; set; }
        public float Maximum => capacity * (Progress?.HealthScale ?? 1);
        public float Remaining => Math.Max(0, Maximum - (float)wounds);
        public bool Defeated { get; private set; }

        public PilotHealth(float hits = BaseHits, float quietSeconds = Delay, float recovery = HitsPerSecond)
        {
            if (!(hits > 0 && quietSeconds >= 0 && recovery >= 0) ||
                float.IsInfinity(hits + quietSeconds + recovery))
                throw new ArgumentException("Invalid pilot health tuning");
            capacity = hits;
            delay = quietSeconds;
            rate = recovery;
        }

        public void Reset()
        {
            wounds = wait = carry = 0;
            Defeated = false;
        }

        public void Resolve(AttackOutcome result)
        {
            if (Defeated || result != AttackOutcome.Hit) return;
            wounds++;
            wait = delay;
            Defeated = wounds >= Maximum;
        }

        public void Step(double dt)
        {
            if (!(dt >= 0) || double.IsInfinity(dt)) throw new ArgumentOutOfRangeException(nameof(dt));
            if (Defeated || wounds == 0) return;
            double quiet = Math.Min(dt, wait);
            wait -= quiet;
            wounds = Math.Max(0, wounds - (dt - quiet) * rate);
        }

        // PracticeHealth takes whole damage. Carry fractional strength between
        // landed blows across opponents instead of rounding every punch down.
        public int ImpactBonus(StrikeKind kind, int bonus)
        {
            int baseDamage = kind == StrikeKind.Kick ? 2 : 1;
            carry += (baseDamage + (double)Math.Max(0, bonus)) * ((Progress?.ImpactScale ?? 1) - 1);
            int extra = (int)carry;
            carry -= extra;
            return bonus + extra;
        }
    }
}
