using System;

namespace Flyboyz.Presentation.Flight
{
    /// <summary>
    /// Picks the flight clip for the current motion. No engine calls, so tests can step it directly.
    /// Each choice is easier to keep than to enter, and every clip has a short minimum hold.
    /// Speeds are units per second and suit both flight profiles (cruise 10 and 12, boost 20 and 26).
    /// </summary>
    public sealed class FlightClipSelector
    {
        // Registered in docs/Names.json.
        public const string Hover = "Hover";
        public const string FlyForward = "FlyForward";
        public const string Boost = "Boost";
        public const string Climb = "Climb";
        public const string Dive = "Dive";
        public const string BankLeft = "BankLeft";
        public const string BankRight = "BankRight";
        public const string BrakeToHover = "BrakeToHover";

        /// <summary>Length of BrakeToHover in Art/Characters/export/Kid.json.</summary>
        public const float BrakeSeconds = 0.75f;

        private const float MinHold = 0.15f;
        private const float MoveAbove = 2.5f;
        private const float StillBelow = 1f;
        private const float SettleSeconds = 0.06f; // a reversal passes through zero faster than this
        private const float BoostAbove = 14f;
        private const float BoostBelow = 12.5f;
        private const float VerticalAbove = 1.25f; // vertical speed over horizontal speed
        private const float VerticalBelow = 0.8f;
        private const float BankAbove = 100f; // degrees per second
        private const float BankBelow = 45f;
        private const float BankMinSpeed = 6f;
        private const float BrakeFrom = 8f;
        private const float BrakeMemory = 0.4f; // longest stop from boost is 0.5 s, at Swift

        private float held;
        private float still;
        private float sinceFast = float.PositiveInfinity;

        public string Clip { get; private set; } = Hover;

        public void Reset()
        {
            Clip = Hover;
            held = still = 0f;
            sinceFast = float.PositiveInfinity;
        }

        /// <param name="horizontal">Horizontal speed, never negative.</param>
        /// <param name="vertical">Upward speed.</param>
        /// <param name="turnRate">Degrees per second, positive to the right.</param>
        public string Step(float horizontal, float vertical, float turnRate, float deltaTime)
        {
            float speed = (float)Math.Sqrt(horizontal * horizontal + vertical * vertical);
            held += deltaTime;
            still = speed < StillBelow ? still + deltaTime : 0f;
            sinceFast = speed >= BrakeFrom ? 0f : sinceFast + deltaTime;

            string next = Choose(horizontal, vertical, turnRate, speed);
            if (next != Clip && held >= MinHold)
            {
                Clip = next;
                held = 0f;
            }

            return Clip;
        }

        private string Choose(float horizontal, float vertical, float turnRate, float speed)
        {
            bool resting = Clip == Hover || Clip == BrakeToHover;
            if (resting && speed < MoveAbove)
            {
                return Clip == BrakeToHover && held < BrakeSeconds ? BrakeToHover : Hover;
            }

            if (speed < StillBelow)
            {
                if (still < SettleSeconds)
                {
                    return Clip;
                }

                return sinceFast <= BrakeMemory ? BrakeToHover : Hover;
            }

            float climb = Math.Abs(vertical);
            string upright = vertical > 0f ? Climb : Dive;
            if (climb > horizontal * (Clip == upright ? VerticalBelow : VerticalAbove))
            {
                return upright;
            }

            if (speed > (Clip == Boost ? BoostBelow : BoostAbove))
            {
                return Boost;
            }

            string bank = turnRate > 0f ? BankRight : BankLeft;
            if (horizontal > BankMinSpeed && Math.Abs(turnRate) > (Clip == bank ? BankBelow : BankAbove))
            {
                return bank;
            }

            return FlyForward;
        }
    }
}
