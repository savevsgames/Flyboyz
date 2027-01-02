using System;
using System.Numerics;

namespace Flyboyz.Core
{
    // The wings overlap until a continuous focus or one squad action opens the sightline.
    public sealed class MothEclipse
    {
        public const int Count = 6;
        public const float Spacing = 2.5f, FocusSeconds = .55f, Reach = 18f, RetreatSeconds = 1.6f;
        public float Focus { get; private set; }
        public bool Revealed { get; private set; }

        public static Vector3 Slot(int index)
        {
            if (index < 0 || index >= Count) throw new ArgumentOutOfRangeException(nameof(index));
            return new Vector3(index % 3 - 1, index / 3 - .5f, 0) * Spacing;
        }

        public void Reset() { Focus = 0; Revealed = false; }

        // True only on the frame of dispersal. Use pilot time, independent of enemy rate.
        public bool Step(float seconds, bool slowLock, bool assisted, float distance, bool clear)
        {
            if (Revealed) return false;
            if (!(seconds >= 0 && seconds < float.PositiveInfinity)) throw new ArgumentOutOfRangeException(nameof(seconds));
            bool near = clear && distance >= 0 && distance <= Reach;
            Focus = near && slowLock ? Math.Min(FocusSeconds, Focus + seconds) : 0;
            Revealed = near && (assisted || Focus >= FocusSeconds);
            return Revealed;
        }
    }
}
