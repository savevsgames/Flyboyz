using System;
using System.Numerics;

namespace Flyboyz.Core
{
    public enum ReelWeight { Weak, Equal, Heavy }

    public readonly struct ReelProfile
    {
        public readonly float Interrupt, Pull, Down, Tow, Sway;
        public ReelProfile(float interrupt, float pull, float down, float tow, float sway)
        {
            Interrupt = interrupt;
            Pull = pull;
            Down = down;
            Tow = tow;
            Sway = sway;
        }
    }

    // One model per rope. A hooked rope remains in the world while the spool reloads.
    public sealed class FlyPaperReel
    {
        public const float Duration = 3.5f, HookSeconds = 2, Slack = 1.85f, TieSpeed = 9;
        private static readonly ReelProfile[] Profiles =
        {
            new ReelProfile(.28f, 7, 8, 0, 0),   // light
            new ReelProfile(.32f, 12, 0, 0, 0), // equal
            new ReelProfile(.25f, 0, 0, 16, 4)   // heavy resumes flying off balance
        };

        public ReelWeight Weight { get; private set; }
        public ReelProfile Profile => Profiles[(int)Weight];
        public bool Active { get; private set; }
        public bool Hooked { get; private set; }
        public bool Loaded => !Active || Hooked;
        private double elapsed;

        public bool Snare(ReelWeight weight)
        {
            if (Active || (uint)weight >= Profiles.Length) return false;
            elapsed = 0;
            Weight = weight;
            Active = true;
            Hooked = false;
            return true;
        }

        public bool Hook()
        {
            if (!Active || Hooked) return false;
            Hooked = true;
            elapsed = 0;
            return true;
        }

        private static Vector3 Pull(Vector3 delta, float speed, float dt)
        {
            float range = delta.Length();
            return range <= Slack ? default : delta * (Math.Min(range - Slack, speed * dt) / range);
        }

        // Offset runs from the snared body to the free end. Only a moving
        // heavyweight can tow the pilot. Hooking always removes pilot tension.
        public void Step(Vector3 offset, float dt, out Vector3 enemy, out Vector3 pilot)
        {
            enemy = pilot = default;
            if (!(dt >= 0) || float.IsInfinity(dt)) throw new ArgumentOutOfRangeException(nameof(dt));
            if (!Active || dt == 0) return;
            double start = elapsed;
            elapsed = Math.Min(elapsed + dt, Hooked ? HookSeconds : Duration);
            Active = elapsed < (Hooked ? HookSeconds : Duration);
            float moving = (float)(elapsed - Math.Max(start, Hooked ? 0 : Profile.Interrupt));
            if (moving <= 0) return;
            if (Hooked) { enemy = Pull(offset, TieSpeed, moving); return; }
            if (Weight == ReelWeight.Weak) offset.Y = 0;
            enemy = Pull(offset, Profile.Pull, moving) - Vector3.UnitY * (Profile.Down * moving);
            pilot = Pull(-offset, Profile.Tow, moving);
            if (Profile.Sway > 0)
            {
                var side = Vector3.Cross(Vector3.UnitY, offset);
                if (side.LengthSquared() < .001f) side = Vector3.UnitX;
                enemy += Vector3.Normalize(side) * (Profile.Sway * moving * (float)Math.Sin((elapsed - Profile.Interrupt) * 8));
            }
        }
    }
}
