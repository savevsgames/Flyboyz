using System;
using System.Collections.Generic;
using System.Numerics;

namespace Flyboyz.Core
{
    public enum ClubStep { Tanks, Escape, Outside, Lookout, Complete, Caught, Timeout }

    // One expanding pulse per part. Split a long frame at ignition and growth end
    // so a fast pilot can get out before ignition but cannot tunnel through flame.
    public readonly struct ClubBurst
    {
        public readonly string Part;
        public readonly Vector3 Center;
        public readonly float Radius;
        public readonly double Start, Grow;

        public ClubBurst(string part, Vector3 center, float radius, double start, double grow)
        {
            Part = part;
            Center = center;
            Radius = radius;
            Start = start;
            Grow = grow;
        }

        public float Size(double time) => Radius * (float)Math.Clamp((time - Start) / Grow, 0, 1);

        public bool Catches(Vector3 from, Vector3 to, double before, double after)
        {
            if (after <= Start || after <= before) return false;
            var first = Math.Max(before, Start);
            var middle = Math.Clamp(Start + Grow, first, after);
            return Leg(from, to, before, after, first, middle) || Leg(from, to, before, after, middle, after);
        }

        private bool Leg(Vector3 from, Vector3 to, double before, double after, double begin, double end)
        {
            if (begin >= end) return false;
            Vector3 a = Vector3.Lerp(from, to, (float)((begin - before) / (after - before))) - Center;
            Vector3 b = Vector3.Lerp(from, to, (float)((end - before) / (after - before))) - Center;
            float r = Size(begin), s = Size(end);
            if (a.LengthSquared() <= r*r || b.LengthSquared() <= s*s) return true;
            // Minimise squared distance minus squared growing radius on this leg.
            Vector3 v = b - a;
            float dr = s - r;
            float curvature = v.LengthSquared() - dr*dr;
            if (curvature <= 0) return false;
            float t = (r*dr - Vector3.Dot(a,v)) / curvature;
            return t > 0 && t < 1 && (a + t*v).LengthSquared() <= (r + t*dr) * (r + t*dr);
        }
    }

    public sealed class ClubEscape
    {
        public const double Limit = 10, Flashover = 5;
        public const int Seal = 2;
        private readonly Func<string, Vector3> part;
        private readonly List<ClubBurst> chain = new List<ClubBurst>();
        private readonly int[] integrity = { Seal, Seal };
        private int first = -1;
        private Vector3 previous;
        public readonly Vector3 Start, Vent, Exit, Lookout, Fire;
        public IReadOnlyList<ClubBurst> Chain => chain;
        public ClubStep Step { get; private set; }
        public bool Failed => Step == ClubStep.Caught || Step == ClubStep.Timeout;
        public double Time { get; private set; }
        public double Remaining => Math.Max(0, Limit - Time);
        public int Integrity(int tank) => integrity[tank];

        // JanuarySites at identity. Red bands are just outside the steel. Put each
        // strike point below the header, on the aisle-facing side of its tank.
        public ClubEscape(Func<string, Vector3> ranks, Func<string, Vector3> duel)
        {
            part = ranks;
            Start = ranks("socket.flight.5");
            Vent = ranks("socket.vent");
            Exit = duel("socket.flight.1");
            Lookout = duel("socket.club.view");
            Fire = ranks("glow");
            previous = Start;
        }

        public Vector3 Valve(int tank) => part("band." + tank) - new Vector3(0,3,13);
        public Vector3 RetryPosition => Step == ClubStep.Escape || Failed
            ? Valve(1 - first) - new Vector3(0, 4, 9) : Start;

        public void Reset()
        {
            previous = RetryPosition;
            Time = 0;
            if (Step == ClubStep.Escape || Failed)
            {
                Step = ClubStep.Escape;
                return;
            }
            first = -1;
            integrity[0] = integrity[1] = Seal;
            chain.Clear();
            Step = ClubStep.Tanks;
        }

        public bool Hit(int tank, StrikeKind kind, StrikeWeight weight, Vector3 pilot)
        {
            if ((uint)tank >= 2 || Step != ClubStep.Tanks || integrity[tank] == 0) return false;
            int damage = weight == StrikeWeight.Heavy || kind == StrikeKind.Kick ? 2 : 1;
            integrity[tank] = Math.Max(0, integrity[tank] - damage);
            if (integrity[tank] > 0) return true;
            if (first < 0) { first = tank; return true; }
            previous = pilot;
            Step = ClubStep.Escape;
            // Crack the earlier tank first so the player has time to leave the last one.
            chain.Add(new ClubBurst("tank." + first, Valve(first), 11, .55, .6));
            chain.Add(new ClubBurst("tank." + tank, Valve(tank), 13, 2, .75));
            for (int i = 0; i < 4; ++i)
            {
                int cup = first == 0 ? i : 3 - i;
                Add("run." + cup, 8, 2.25 + .18*i);
                Add("cup." + cup, 15, 3.1 + .18*i);
                Add("crate." + cup, 18, 4 + .15*i);
            }
            chain.Add(new ClubBurst("aisle", part("socket.flight.6"), 73, Flashover, Limit - Flashover));
            return true;
        }

        private void Add(string id, float radius, double start) =>
            chain.Add(new ClubBurst(id, part(id), radius, start, .7));

        public void Tick(double dt, Vector3 at, Vector3 view, Vector3 forward, bool fireVisible)
        {
            if (!(dt >= 0) || double.IsInfinity(dt)) throw new ArgumentOutOfRangeException(nameof(dt));
            if (dt == 0 || Step == ClubStep.Tanks || Failed || Step == ClubStep.Complete) return;
            double before = Time;
            Time += dt;
            if (Step == ClubStep.Escape)
            {
                // Resolve a threshold crossing at the instant it happened. No shortcut
                // over the wall or around its end qualifies as entering the vent.
                float t = previous.X < Vent.X && at.X >= Vent.X
                    ? (Vent.X - previous.X) / (at.X - previous.X) : 1;
                Vector3 crossing = Vector3.Lerp(previous, at, t);
                bool through = previous.X < Vent.X && at.X >= Vent.X &&
                    Math.Abs(crossing.Y - Vent.Y) <= 6 && Math.Abs(crossing.Z - Vent.Z) <= 6;
                double end = through ? before + dt*t : Time;
                if (end >= Limit) { Step = ClubStep.Timeout; return; }
                foreach (var burst in chain)
                    if (burst.Catches(previous, through ? crossing : at, before, end))
                    {
                        Step = ClubStep.Caught;
                        return;
                    }
                if (through) Step = ClubStep.Outside;
            }
            if (Step == ClubStep.Outside && Vector3.Distance(at, Exit) <= 10) Step = ClubStep.Lookout;
            if (Step == ClubStep.Lookout && Time >= Flashover && fireVisible &&
                Vector3.Distance(at, Lookout) <= 8 && Vector3.Dot(forward, Vector3.Normalize(Fire - view)) >= .93f)
                Step = ClubStep.Complete;
            previous = at;
        }
    }
}
