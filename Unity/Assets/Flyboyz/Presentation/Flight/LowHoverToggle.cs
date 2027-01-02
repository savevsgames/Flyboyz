using Flyboyz.Core;

namespace Flyboyz.Presentation.Flight
{
    /// <summary>
    /// The near-ground hover key turns the hover on and off. Anything that takes him away from the floor also turns it
    /// off, so it cannot surprise him at the next one. No engine calls.
    /// </summary>
    public sealed class LowHoverToggle
    {
        public bool On { get; private set; }

        /// <param name="leaving">Boosting, climbing, or flying forward while looking up to take off.</param>
        /// <param name="gap">Gap under the soles, FlightGround.Range or more when there is no floor in reach.</param>
        public bool Step(bool pressed, bool leaving, float gap)
        {
            On = On != pressed && !leaving && gap < FlightGround.Range;
            return On;
        }

        public void Clear() => On = false;
    }
}
