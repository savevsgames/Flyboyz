using System;
using System.Collections.Generic;
using System.Numerics;

namespace Flyboyz.Core
{
    public static class FruitSwarm
    {
        public const int DefaultCount = 12, PressureCount = 5;
        public const double Handoff = .18;
        public static int Health(int slot) => slot % 3 == 2 ? 2 : 1;
        public static float Orbit(int count) => Math.Max(2.6f, count * .32f);

        // One spare slot lets the pilot occupy a spawn. Keep a clear chord between neighbours.
        public static Vector3[] Anchors(Vector3 centre, int count)
        {
            if (count < 1 || count > 32) throw new ArgumentOutOfRangeException(nameof(count));
            var points = new Vector3[count + 1];
            float radius = Math.Max(6, 1.3f / (float)Math.Sin(Math.PI / points.Length));
            for (int i = 0; i < points.Length; i++)
            {
                double angle = 2 * Math.PI * i / points.Length;
                points[i] = centre + radius * new Vector3((float)Math.Cos(angle), 0, (float)Math.Sin(angle));
            }
            return points;
        }
    }

    // T is the actor handle. Roster indices change on KO, injuries stay with the actor.
    public sealed class EnemyGroup<T>
    {
        private readonly Dictionary<T, double> retiring = new Dictionary<T, double>();
        private readonly double retreatSeconds;
        private int flank = -1;
        public bool IsSwarm { get; set; }
        public SparringRing Ring { get; }
        public int Lead { get; private set; } = -1;

        public EnemyGroup(Vector3 min, Vector3 max, double retreatSeconds)
        {
            if (!(retreatSeconds > 0) || double.IsInfinity(retreatSeconds))
                throw new ArgumentOutOfRangeException(nameof(retreatSeconds));
            this.retreatSeconds = retreatSeconds;
            Ring = new SparringRing(min, max);
        }

        public void Reset()
        {
            Ring.Reset();
            retiring.Clear();
            Lead = flank = -1;
        }

        public void Join(T actor) => retiring.Add(actor, double.NegativeInfinity);
        public bool Contains(T actor) => retiring.ContainsKey(actor);
        public void Hurt(T actor, double now)
        {
            if (Contains(actor)) retiring[actor] = now + retreatSeconds;
        }

        public void Step(IReadOnlyList<T> actors, double now)
        {
            Lead = flank = -1;
            for (int offset = 0; offset < actors.Count; ++offset)
            {
                int slot = (Ring.Turn + offset) % actors.Count;
                if (retiring[actors[slot]] > now) continue;
                if (Lead == -1) Lead = slot;
                else { flank = slot; break; }
            }
            if (Lead >= 0)
                while (Ring.Turn != Lead) Ring.Pass(actors.Count);
        }

        public Vector3 Goal(IReadOnlyList<T> actors, int slot, double now, Vector3 player,
            Vector3 forward, Vector3 at, float reach, float radius)
        {
            if (IsSwarm) radius = FruitSwarm.Orbit(actors.Count);
            if (retiring[actors[slot]] > now)
            {
                Vector3 away = at - player;
                if (away.LengthSquared() < .001f) away = forward;
                return Ring.Clamp(player + Vector3.Normalize(away) * Math.Max(radius, away.Length()));
            }
            if (slot != flank) return Ring.Goal(slot, actors.Count, player, at, reach, radius);

            // Sweep around the pilot to the rear instead of cutting through the centre.
            Vector3 radial = at - player;
            radial.Y = 0;
            Vector3 side = Vector3.Cross(Vector3.UnitY, forward);
            float lateral = Vector3.Dot(radial, side);
            float angle = (float)Math.Atan2(lateral, -Vector3.Dot(radial, forward));
            float turn = Math.Sign(angle) * Math.Max(0, Math.Abs(angle) - .75f);
            Vector3 offset = side * (float)Math.Sin(turn) - forward * (float)Math.Cos(turn);
            return Ring.Clamp(player + offset * radius);
        }
    }

    public sealed class EnemyWaves
    {
        private readonly int[] counts;
        public int Index { get; private set; }
        public int Remaining { get; private set; }
        public int Capacity { get; }
        public bool Cleared => Remaining == 0 && Index == counts.Length - 1;

        public EnemyWaves(params int[] waves)
        {
            if (waves == null || waves.Length == 0) throw new ArgumentException("Supply a wave");
            counts = (int[])waves.Clone();
            foreach (int count in counts)
            {
                if (count <= 0) throw new ArgumentOutOfRangeException(nameof(waves));
                Capacity = Math.Max(Capacity, count);
            }
            Reset();
        }

        public void Reset() { defeated.Clear(); Index = 0; Remaining = counts[0]; }

        // PracticeEnemy emits one knockout per life. Ignore duplicate or late notifications.
        private readonly HashSet<int> defeated = new HashSet<int>();
        public bool KnockOut(int wave, int slot)
        {
            if (Index != wave || slot < 0 || slot >= counts[Index] || !defeated.Add(slot)) return false;
            --Remaining;
            return true;
        }

        public bool Advance()
        {
            if (Remaining > 0 || Cleared) return false;
            defeated.Clear();
            Remaining = counts[++Index];
            return true;
        }
    }
}
