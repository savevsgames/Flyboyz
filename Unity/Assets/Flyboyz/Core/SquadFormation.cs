using System;
using System.Numerics;

namespace Flyboyz.Core
{
    // The level adapter tests the full veteran envelope, present hazards and mission permissions.
    // False also means no clearance across a closed door, even when the kid fits.
    public delegate bool SquadClearance(string actor, Vector3 from, Vector3 to);

    public enum SquadMotion { Holding, Following, Regrouping, Detouring, Blocked }

    public readonly struct SquadStep
    {
        public readonly Vector3 Position;
        public readonly SquadMotion Motion;
        internal SquadStep(Vector3 position, SquadMotion motion)
        {
            Position = position;
            Motion = motion;
        }
    }

    // Fixed-step guidance for four roots. Always feed back the actual swept positions.
    public sealed class SquadFormation
    {
        public const int Count = 4;
        public const string Scout = "actor.veteran_04";
        public const float Arrival = .15f;
        private const float RetryDelay = .5f;
        private readonly Member[] members = new Member[Count];

        private struct Member
        {
            public Vector3 Previous, Waypoint, Goal;
            public float Stalled;
            public bool HasSample, Detouring;
        }

        public static string Actor(int slot) => slot switch
        {
            0 => "actor.veteran_01", 1 => "actor.veteran_02", 2 => "actor.veteran_03",
            3 => Scout, _ => throw new ArgumentOutOfRangeException(nameof(slot))
        };

        // Veteran 04 is the Scout. Other roles and names are not assigned here.
        public static bool HasStealth(string actor) => actor == Scout;
        public static string Pronouns(string actor) => actor == Scout ? "she/her" : null;

        // Facing is planar so a dive cannot turn the formation upside down.
        public static Vector3 Slot(int slot, Vector3 leader, Vector3 heading, bool regroup, bool narrow = false)
        {
            _ = Actor(slot);
            heading.Y = 0;
            var forward = heading.LengthSquared() > .0001f ? Vector3.Normalize(heading) : Vector3.UnitZ;
            var right = Vector3.Cross(Vector3.UnitY, forward);
            float side = slot % 2 == 0 ? -1 : 1;
            bool rear = slot >= 2;
            // A full rear wing is 8.28 U across with adult skins. Fold both ranks
            // before entering an 8 U throat, leaving more than 1.9 U between peers.
            float lateral = narrow && !regroup ? 1.1f : regroup ? 1.8f : rear ? 3.6f : 1.8f;
            float along = regroup ? (rear ? -1.8f : 1.8f) : rear ? -5 : -2.5f;
            return leader + right * (side * lateral) + forward * along;
        }

        // Rank the actual roots once, before anyone moves. Only destinations change,
        // never actor IDs, clearances, support roles or the order of the roots.
        private readonly int[] places = { 0, 1, 2, 3 };
        private bool assigned;

        public void AssignRegroup(Vector3[] positions, Vector3 heading)
        {
            if (assigned) return;
            if (positions == null || positions.Length != Count) throw new ArgumentException(nameof(positions));
            heading.Y = 0;
            var forward = heading.LengthSquared() > .0001f ? Vector3.Normalize(heading) : Vector3.UnitZ;
            var right = Vector3.Cross(Vector3.UnitY, forward);
            // Stable ties preserve pod order. Each pair keeps its nearer side.
            for (int i = 0; i < Count; i++)
            {
                int rank = 0;
                for (int j = 0; j < Count; j++)
                {
                    float ahead = Vector3.Dot(positions[j] - positions[i], forward);
                    if (ahead > 0 || (ahead == 0 && j < i)) rank++;
                }
                places[i] = rank;
            }
            for (int i = 0; i < Count; i++)
            for (int j = i+1; j < Count; j++)
            {
                if (places[i]/2 != places[j]/2) continue;
                bool left = Vector3.Dot(positions[i] - positions[j], right) <= 0;
                int pair = places[i] / 2 * 2;
                places[i] = pair + (left ? 0 : 1);
                places[j] = pair + (left ? 1 : 0);
            }
            assigned = true;
        }

        public Vector3 Goal(int actor, Vector3 leader, Vector3 heading, bool regroup) =>
            Slot(regroup ? places[actor] : actor, leader, heading, regroup);

        public void Reset()
        {
            Array.Clear(members, 0, Count);
            for (int i = 0; i < Count; i++) places[i] = i;
            assigned = false;
        }

        public bool Regrouped(Vector3[] positions, Vector3 leader, Vector3 heading)
        {
            if (positions == null || positions.Length != Count) return false;
            for (int i = 0; i < Count; i++)
                if (!(Vector3.DistanceSquared(positions[i], Goal(i, leader, heading, true)) <= Arrival * Arrival))
                    return false;
            return true;
        }

        // Pass a formation slot or an authored hold point. No formation order overrides a mission gate.
        public SquadStep Step(int slot, Vector3 current, Vector3 goal, bool regroup, float dt, SquadClearance clear)
        {
            string id = Actor(slot);
            if (clear == null) throw new ArgumentNullException(nameof(clear));
            if (!(dt > 0 && dt <= .1f)) throw new ArgumentOutOfRangeException(nameof(dt));
            if (!(Vector3.DistanceSquared(current, goal) < float.PositiveInfinity)) throw new ArgumentException("Invalid root");
            ref Member member = ref members[slot];
            float gap = Vector3.Distance(current, goal);
            bool moving = member.HasSample && goal != member.Goal &&
                Vector3.Distance(goal, member.Goal) <= 60f * dt;
            member.Goal = goal;
            if (gap <= (moving ? .00001f : Arrival))
            {
                member = new Member { HasSample = true, Previous = current, Goal = goal };
                return new SquadStep(current, SquadMotion.Holding);
            }

            bool stalled = member.HasSample && current == member.Previous && gap > Arrival;
            member.Stalled = stalled ? member.Stalled + dt : 0;
            member.HasSample = true;
            member.Previous = current;
            if (member.Detouring && (Vector3.Distance(current, member.Waypoint) <= Arrival ||
                !clear(id, current, member.Waypoint))) member.Detouring = false;

            if (member.Stalled + 1e-6f >= RetryDelay)
            {
                member.Stalled = 0;
                member.Detouring = TryDetour(id, current, goal, regroup, clear, out member.Waypoint);
            }

            Vector3 target = member.Detouring ? member.Waypoint : goal;
            Vector3 offset = target - current;
            float speed = regroup ? 22f : 14f;
            // Catch up with a boosting pilot without accelerating into a stationary hold.
            if (moving && !member.Detouring)
                speed += (60f - speed) * Math.Clamp((gap - 2) / 4, 0, 1);
            Vector3 next = current + offset * Math.Min(1, speed * dt / offset.Length());
            if (!clear(id, current, next)) return new SquadStep(current, SquadMotion.Blocked);
            var mode = regroup ? SquadMotion.Regrouping : SquadMotion.Following;
            return new SquadStep(next, member.Detouring ? SquadMotion.Detouring : mode);
        }

        // One short local bypass. Require BOTH legs clear before leaving the route.
        // A sealed passage needs a new waypoint or a door release, never a teleport.
        private static bool TryDetour(string id, Vector3 from, Vector3 goal, bool regroup, SquadClearance clear, out Vector3 via)
        {
            Vector3 axis = Vector3.Normalize(goal - from);
            Vector3 side = Vector3.Normalize(Vector3.Cross(
                Math.Abs(axis.Y) < .95f ? Vector3.UnitY : Vector3.UnitZ, axis));
            Vector3 up = Vector3.Cross(axis, side);
            Vector3 mid = (from + goal) * .5f;
            for (int i = 0; i < 8; i++)
            {
                Vector3 direction = i % 4 < 2 ? side : up;
                float distance = (i < 4 ? 2f : 4f) * (i % 2 == 0 ? 1 : -1);
                via = mid + direction * distance;
                if (clear(id, from, via) && clear(id, via, goal)) return true;
            }
            // A centred detour can still clip the near jamb. Try stepping
            // laterally on this side before committing to the crossing.
            side = Math.Abs(side.X) > Math.Abs(side.Z) ? Vector3.UnitX : Vector3.UnitZ;
            for (int i=0; regroup && i<4; i++)
            {
                via = from + side * (i < 2 ? 1f : 2f) * (i % 2 == 0 ? 1 : -1);
                if (clear(id, from, via) && clear(id, via, goal)) return true;
            }
            via = default;
            return false;
        }
    }
}
