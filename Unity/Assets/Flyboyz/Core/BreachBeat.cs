using System;

namespace Flyboyz.Core
{
    // A cosmetic, one-shot lead-in. Only the subsequent Interact can seal 05.
    public sealed class BreachBeat
    {
        private readonly float duration;
        private bool started;
        public float Fraction { get; private set; }
        public bool Playing => started && Fraction < 1;
        public bool Ready => Fraction == 1;
        public BreachBeat(float seconds)
        {
            if (!(seconds > 0) || float.IsInfinity(seconds)) throw new ArgumentOutOfRangeException(nameof(seconds));
            duration = seconds;
        }

        public void Restore(bool assembled)
        {
            started = assembled;
            Fraction = assembled ? 1 : 0;
        }

        public bool Step(bool atSeal, bool suspended, bool skip, float seconds)
        {
            if (!atSeal || suspended || Ready) return false;
            started = true;
            Fraction = skip ? 1 : Math.Min(1, Fraction + Math.Max(0, seconds) / duration);
            return true;
        }
    }
}
