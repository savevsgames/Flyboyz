using System;

namespace Flyboyz.Presentation.SpeedEffect
{
    /// <summary>
    /// How strongly the speed effect shows, from 0 to 1. No engine calls, so tests can step it directly.
    /// It follows real speed, so a wall or an empty stamina meter ends it even with boost held.
    /// </summary>
    public sealed class SpeedEffectAmount
    {
        // Above cruise and below boost on both flight profiles (cruise 20 and 24, boost 40 and 52).
        public const float StartSpeed = 26f;
        public const float FullSpeed = 36f;

        private const float RiseSeconds = 0.2f;
        private const float FallSeconds = 0.3f;

        // Longer than a dodge, so a quick burst without boost never flashes the effect. Long strike dashes still show it.
        private const float BurstSeconds = 0.25f;

        private float fastFor;

        public float Value { get; private set; }

        public void Reset()
        {
            Value = fastFor = 0f;
        }

        /// <param name="boosting">Boost shows the effect at once. Other fast movement has to last first.</param>
        public float Step(float speed, bool boosting, float deltaTime)
        {
            fastFor = speed > StartSpeed ? fastFor + deltaTime : 0f;
            float target = Math.Min(Math.Max((speed - StartSpeed) / (FullSpeed - StartSpeed), 0f), 1f);
            if (!boosting && fastFor < BurstSeconds)
            {
                // Keeps what already shows, such as a dodge straight out of boost.
                target = Math.Min(target, Value);
            }

            float step = deltaTime / (target > Value ? RiseSeconds : FallSeconds);
            Value = target > Value ? Math.Min(Value + step, target) : Math.Max(Value - step, target);
            return Value;
        }
    }
}
