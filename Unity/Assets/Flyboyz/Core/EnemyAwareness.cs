using System;
using System.Numerics;

namespace Flyboyz.Core
{
    public enum DetectionCue { None, Sight, Sound, Impact }

    // One observer owns one warning. Losing all cues stops pursuit immediately.
    public sealed class EnemyAwareness
    {
        public const float Sight = 14, LookoutSight = 44, Hearing = 18, LoudSpeed = 40, CoverFactor = .35f;
        public const float HalfAngleCos = .5f, WarningSeconds = .8f, ImpactSeconds = 1.5f;
        private double elapsed, impact;
        public DetectionCue Cue { get; private set; }
        public float WarningFraction => (float)Math.Min(1, elapsed / WarningSeconds);
        public bool Alert => Cue != DetectionCue.None && elapsed >= WarningSeconds;

        public void Reset()
        {
            Cue = DetectionCue.None;
            elapsed = impact = 0;
        }

        public void Struck() => impact = ImpactSeconds;

        public static DetectionCue Sense(Vector3 offset, Vector3 facing, float speed, bool covered, float scale, float sight = Sight)
        {
            float distance = offset.Length();
            if (!covered && distance <= sight * scale &&
                Vector3.Dot(offset, facing) >= HalfAngleCos * distance * facing.Length())
                return DetectionCue.Sight;
            float noise = Hearing * Math.Clamp(speed / LoudSpeed, 0, 1) * scale;
            if (covered) noise *= CoverFactor;
            return noise > 0 && distance <= noise ? DetectionCue.Sound : DetectionCue.None;
        }

        public void Step(DetectionCue cue, double seconds)
        {
            if (!(seconds >= 0) || double.IsInfinity(seconds)) throw new ArgumentOutOfRangeException(nameof(seconds));
            if (seconds == 0) return;
            if (impact > 0)
            {
                impact = Math.Max(0, impact - seconds);
                cue = DetectionCue.Impact;
            }
            // Start timing only after the first warning frame, even across a hitch.
            elapsed = cue == DetectionCue.None || Cue == DetectionCue.None ? 0 : elapsed + seconds;
            Cue = cue;
        }
    }
}
