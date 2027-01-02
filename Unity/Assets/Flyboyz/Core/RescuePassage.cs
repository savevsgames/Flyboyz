using System;
using System.Numerics;

namespace Flyboyz.Core
{
    // Axis-aligned #63 survey. Positions are relative to the centre of socket.crossing.
    public sealed class RescuePassage
    {
        private const float HalfDepth = .30f;
        private bool entered;
        private Vector3 previous;

        public void Reset(Vector3 kid)
        {
            entered = false;
            previous = kid;
        }

        private static bool Fits(Vector3 p) =>
            Math.Abs(p.Z) <= .825f - .39f && p.Y >= -1.05f + .504f && p.Y <= 1.05f - .676f;

        // Validate both faces and every in-slab sample, even if a single step crosses the whole leaf.
        public bool Sample(RescueMission mission, Vector3 kid)
        {
            Vector3 from = previous;
            previous = kid;
            if (!mission.CanUseCrack(RescueMission.Kid)) return false;
            float sign = mission.Across ? -1 : 1;
            float a = from.X * sign, b = kid.X * sign;
            if (b <= -HalfDepth) { entered = false; return false; }
            if (a <= -HalfDepth && b > -HalfDepth)
                entered = Fits(Vector3.Lerp(from, kid, (-HalfDepth - a) / (b - a)));
            if (!entered) return false;
            if (b < HalfDepth)
            {
                entered = Fits(kid);
                return false;
            }
            entered = false;
            return a < HalfDepth && Fits(Vector3.Lerp(from, kid, (HalfDepth - a) / (b - a))) &&
                mission.Cross(RescueMission.Kid, !mission.Across);
        }

        public static bool MayPass(RescueMission mission, string actor, Vector3 from, Vector3 to)
        {
            if (mission.DoorOpen || mission.CanUseCrack(actor)) return true;
            if (Math.Min(from.X, to.X) > HalfDepth || Math.Max(from.X, to.X) < -HalfDepth) return true;
            // Includes the service corridor only. Unrelated rooms can share the plane.
            return Math.Min(from.Y, to.Y) > 5 || Math.Max(from.Y, to.Y) < -5 ||
                Math.Min(from.Z, to.Z) > 5 || Math.Max(from.Z, to.Z) < -5;
        }

        // Blocked veterans must not hold up the story once the kid waits at the lift.
        public const float GatherSeconds = 2f;

        public static bool InReunion(Vector3 offset) =>
            Math.Abs(offset.X) <= 2.4f && Math.Abs(offset.Y) <= 2 && Math.Abs(offset.Z) <= 2.4f;

        // The kid may stop anywhere in the bay, also against the closed exit, the floor or a wall.
        public static bool KidAtLift(Vector3 offset) =>
            offset.X >= -2.4f && offset.X <= 3.2f && Math.Abs(offset.Y) <= 5 && offset.Z >= -6 && offset.Z <= 4;

        // Submit exits first to avoid transient completion on a same-tick handover.
        public static bool Occupancy(RescueMission mission, int mask)
        {
            if (mission.Checkpoint != RescueCheckpoint.Released) return false;
            for (int pass = 0; pass < 2; pass++)
            for (int i = 0; i <= SquadFormation.Count; i++)
            {
                bool inside = (mask & (1 << i)) != 0;
                if (inside == (pass == 1))
                    mission.SetPresent(i == SquadFormation.Count ? RescueMission.Kid : SquadFormation.Actor(i), inside);
            }
            return mission.Checkpoint == RescueCheckpoint.Regrouped;
        }
    }
}
