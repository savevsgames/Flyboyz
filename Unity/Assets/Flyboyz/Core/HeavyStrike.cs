using System;
using System.Numerics;

namespace Flyboyz.Core
{
    public static class HeavyStrike
    {
        public const int Bonus = 3;
        public const float RefillDelay = 1.5f, KnockdownRadius = 2.5f;
        public const float Cost = 1f / 3f, Distance = 9f, Speed = 26f, Radius = .54f, Skin = .02f;
        public const double DownSeconds = .85;

        // Resolve the wall first. Test victims only against the actually travelled segment.
        public static float Travel(float remaining, float dt, float obstruction = float.PositiveInfinity) =>
            Math.Min(Math.Min(remaining, Speed * dt), Math.Max(0, obstruction - Skin));

        public static bool Crosses(Vector3 from, Vector3 to, Vector3 victim, float victimRadius, bool heavy = false)
        {
            var segment = to - from;
            float length = segment.LengthSquared();
            if (length <= 1e-10f) return false;
            float t = Math.Clamp(Vector3.Dot(victim - from, segment) / length, 0f, 1f);
            float radius = heavy ? KnockdownRadius : Radius + victimRadius;
            return Vector3.DistanceSquared(from + segment * t, victim) <= radius * radius;
        }
    }
}
