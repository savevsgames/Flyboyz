using System;
using System.Numerics;

namespace Flyboyz.Core
{
    // All positions in world coordinates. Keep a full adult envelope inside the open doorway too.
    public sealed class SparringRing
    {
        private readonly Vector3 low, high;
        private static readonly Vector3 Margin = new Vector3(.64f, .92f, .64f);
        public const float Separation = 1.85f, PilotSpacing = 1.18f;

        public const float EvadeDuration = .20f;

        // A standing dodge normally covers 3.5 U. When it would end inside a
        // yielding swarm, clear the outer edge of a 3.84 U orbit in the same time.
        public static float EvadeSpeed(float speed, bool breakthrough) =>
            Math.Max(speed, breakthrough ? 26f : 17.5f);

        public static bool Yields(bool lightweight, bool staggered, bool thrown) =>
            lightweight || staggered || thrown;

        public static Vector3 Slide(Vector3 at, Vector3 remaining, Vector3 partner)
        {
            Vector3 normal = at - partner;
            float length = normal.LengthSquared();
            if (length < 1e-10f) return remaining;
            return remaining - normal * (Math.Min(0, Vector3.Dot(remaining, normal)) / length);
        }

        // Entry fraction against a stationary partner during this pilot substep.
        // Even a sweep with two clear endpoints can cross the whole body.
        public static float PilotFraction(Vector3 from, Vector3 travel, Vector3 partner)
        {
            Vector3 offset = partner - from;
            float ahead = Vector3.Dot(offset, travel);
            if (ahead <= 0) return 1; // tangential, stationary or already separating
            float lengthSquared = travel.LengthSquared();
            float room = offset.LengthSquared() - PilotSpacing * PilotSpacing;
            if (room <= 0) return 0;
            double discriminant = (double)ahead * ahead - (double)lengthSquared * room;
            if (discriminant <= 0) return 1;
            // Use the conjugate root to avoid cancellation near contact.
            double entry = room / (ahead + Math.Sqrt(discriminant));
            return entry >= 1 ? 1 : (float)Math.Max(0, entry - .0001 / Math.Sqrt(lengthSquared));
        }

        public int Turn { get; private set; }
        private double phase;
        private float pursuit;

        public SparringRing(Vector3 min, Vector3 max)
        {
            low = min + Margin;
            high = max - Margin;
            if (low.X >= high.X || low.Y >= high.Y || low.Z >= high.Z)
                throw new ArgumentException("Training volume too small");
        }

        public void Reset()
        {
            phase = pursuit = 0;
            Turn = 0;
        }

        public void Pass(int count)
        {
            Turn = count == 0 ? 0 : (Turn + 1) % count;
            pursuit = 0;
        }

        public void Step(float dt, int count, bool committed, bool reached, float orbitSpeed)
        {
            if (count == 0) { Reset(); return; }
            Turn %= count;
            phase += dt * orbitSpeed;
            if (committed || reached) pursuit = 0;
            else if ((pursuit += dt) >= 2.5f) Pass(count);
        }

        public Vector3 Goal(int index, int count, Vector3 player, Vector3 current, float reach, float radius)
        {
            double angle = phase / radius + index * (2 * Math.PI / count);
            Vector3 radial = new Vector3((float)Math.Cos(angle), 0, (float)Math.Sin(angle));
            Vector3 goal;
            if (index == Turn)
            {
                Vector3 away = current - player;
                if (away.LengthSquared() < .001f) away = radial;
                goal = player + Vector3.Normalize(away) * reach;
            }
            else
            {
                // Bring the orbit centre inward near a corner instead of stacking the wingmen on a wall.
                Vector3 border = Vector3.Min(new Vector3(radius, 0, radius), (high - low) * .5f);
                Vector3 center = Vector3.Clamp(player, low + border, high - border);
                goal = center + radial * radius + Vector3.UnitY * (float)Math.Sin(angle * 2 + index);
            }
            return Vector3.Clamp(goal, low, high);
        }

        public Vector3 Clamp(Vector3 point) => Vector3.Clamp(point, low, high);

        public Vector3 Next(Vector3 current, Vector3 goal, float distance)
        {
            Vector3 delta = goal - current;
            float length = delta.Length();
            return length <= distance ? goal : current + delta * (distance / length);
        }

        // Test the segment, not just its endpoint. Let already overlapping actors separate.
        public static bool Clear(Vector3 from, Vector3 to, Vector3 actor, float spacing)
        {
            var step = to - from;
            float ahead = Vector3.Dot(actor - from, step);
            if (ahead <= 0) return true;
            Vector3 closest = from + step * Math.Min(1, ahead / step.LengthSquared());
            return Vector3.DistanceSquared(actor, closest) >= spacing * spacing;
        }
    }
}
