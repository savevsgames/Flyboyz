using System;
using System.Numerics;

namespace Flyboyz.Core
{
    // Pilot positions are relative to the midpoint of the walker's feet.
    public sealed class LegWrap
    {
        public const int Laps = 3;
        public const float Knee = 4f, LegOffset = 1.4f, Clearance = .78f, DownSeconds = 5;
        private const double Turn = Math.PI * 2;
        private Vector3 previous;
        private bool tracking;
        private double angle;
        private double until;
        public bool Fallen { get; private set; }
        public double Turns => Math.Abs(angle) / Turn;
        public int Left => Fallen ? 0 : Laps - (int)(Turns + 1e-6);
        public int Damage(int ordinary, StrikeWeight weight) =>
            Fallen && weight == StrikeWeight.Heavy ? 2 * ordinary : ordinary;

        private void Lose() { tracking = false; angle = 0; }
        public void Reset() { Lose(); Fallen = false; }

        public bool Step(double now, Vector3 relative, bool attached)
        {
            if (Fallen && now < until) return false;
            if (Fallen) Reset();
            if (!attached || relative.Y < 0 || relative.Y > Knee) { Lose(); return false; }
            relative.Y = 0;
            Vector3 before = tracking ? previous : relative;
            Vector3 leg = Vector3.UnitX * LegOffset;
            if (relative.LengthSquared() < LegOffset * LegOffset ||
                Vector3.Distance(relative, leg) < Clearance || Vector3.Distance(relative, -leg) < Clearance ||
                !SparringRing.Clear(before,relative,leg,Clearance) ||
                !SparringRing.Clear(before,relative,-leg,Clearance) ||
                !SparringRing.Clear(before,relative,Vector3.Zero,LegOffset))
            {
                Lose();
                return false;
            }
            previous = relative;
            tracking = true;
            double delta = Math.Atan2(before.X * relative.Z - before.Z * relative.X, Vector3.Dot(before,relative));
            if (Math.Abs(delta) < 1e-6) return false;
            // Reversing starts a new wrap. A jump or near-diameter chord cannot earn a lap.
            if (delta * angle < 0 || Math.Abs(delta) > Math.PI / 2) { angle = 0; return false; }
            angle += delta;
            if (Left > 0) return false;
            Fallen = true;
            until = now + DownSeconds;
            return true;
        }
    }
}
