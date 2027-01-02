using System;

namespace Flyboyz.Presentation.SpeedEffect
{
    /// <summary>
    /// How strongly the speed effect shows, from 0 to 1. No engine calls, so tests can step it directly.
    /// It follows real speed, so a wall or an empty stamina meter ends it even with boost held.
    /// </summary>
    public sealed class SpeedEffectAmount
    {
        // Above cruise and below boost on both flight profiles (cruise 10 and 12, boost 20 and 26).
        public const float StartSpeed = 13f;
        public const float FullSpeed = 18f;

        private const float RiseSeconds = 0.2f;
        private const float FallSeconds = 0.3f;

        public float Value { get; private set; }

        public void Reset()
        {
            Value = 0f;
        }

        public float Step(float speed, float deltaTime)
        {
            float target = Math.Min(Math.Max((speed - StartSpeed) / (FullSpeed - StartSpeed), 0f), 1f);
            float step = deltaTime / (target > Value ? RiseSeconds : FallSeconds);
            Value = target > Value ? Math.Min(Value + step, target) : Math.Max(Value - step, target);
            return Value;
        }
    }
}
