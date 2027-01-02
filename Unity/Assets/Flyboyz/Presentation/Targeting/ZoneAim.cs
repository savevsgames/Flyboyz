using System;
using Flyboyz.Core;

namespace Flyboyz.Presentation.Targeting
{
    /// <summary>
    /// Turns vertical mouse movement in slow time into a place to hit: high, middle or low on the target. Starts at
    /// the middle, which is also the widest. Degrees, up positive. No engine calls.
    /// </summary>
    public sealed class ZoneAim
    {
        /// <summary>Movement past this has no effect, so turning back answers at once.</summary>
        public const float Limit = 15f;

        /// <summary>Up to this far from the centre is the middle.</summary>
        public const float Middle = 6f;

        private float degrees;

        /// <summary>From -1 (lowest) to 1 (highest).</summary>
        public float Height => degrees / Limit;

        public StrikeZone Zone =>
            degrees > Middle ? StrikeZone.High : degrees < -Middle ? StrikeZone.Low : StrikeZone.Middle;

        public void Add(float up) => degrees = Math.Max(-Limit, Math.Min(Limit, degrees + up));

        public void Centre() => degrees = 0f;
    }
}
