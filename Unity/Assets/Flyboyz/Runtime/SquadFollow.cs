using System;
using Flyboyz.Core;
using UnityEngine;
using V = System.Numerics.Vector3;

namespace Flyboyz.Runtime
{
    // Attach to the leader. This is the sole movement owner of four independent visual roots.
    [DisallowMultipleComponent, DefaultExecutionOrder(50)]
    public sealed class SquadFollow : MonoBehaviour
    {
        internal SquadSupport Support { get; set; }
        private readonly SquadFormation formation = new SquadFormation();
        private readonly V[] positions = new V[SquadFormation.Count];
        private readonly SquadMotion[] motion = new SquadMotion[SquadFormation.Count];
        private Transform[] roots, holds;
        private FlightController pilot;
        private SquadClearance clear;
        private V heading, previous;
        private int checking;
        private float folded;
        // Left behind this far for this long, a veteran catches up through the level
        // and the others. Permission still applies, so closed mission gates hold.
        private const float LostGap = 6, LostSeconds = 3;
        private readonly float[] lost = new float[SquadFormation.Count];
        public SquadClearance Permission { get; set; }
        internal VeteranExit Exit { get; set; }
        public bool Regroup { get; private set; }
        public bool Regrouped { get; private set; }
        public SquadMotion Motion(int slot) => motion[slot];

        private static V CorePosition(Vector3 p) => new V(p.x, p.y, p.z);
        private static Vector3 World(V p) => new Vector3(p.X, p.Y, p.Z);

        private void OnEnable()
        {
            clear = Clear;
            pilot = GetComponent<FlightController>();
            if (pilot != null) pilot.PoseReset += ResetRoute;
            ResetRoute();
        }

        private void OnDisable()
        {
            if (pilot != null) pilot.PoseReset -= ResetRoute;
            Regrouped = false;
        }

        private void ResetRoute()
        {
            formation.Reset();
            folded = 0;
            Array.Clear(motion, 0, motion.Length);
            Array.Clear(lost, 0, lost.Length);
            previous = CorePosition(transform.position);
            heading = CorePosition(transform.forward);
            Regrouped = false;
        }

        public void Configure(Transform[] veterans)
        {
            if (veterans == null || veterans.Length != SquadFormation.Count)
                throw new ArgumentException("Expected four veterans in pod order.");
            foreach (var root in veterans)
            {
                if (root == null || root.IsChildOf(transform) || transform.IsChildOf(root))
                    throw new ArgumentException("Veterans must be independent of the leader.");
                int ancestors = 0;
                foreach (var other in veterans)
                    if (other != null && root.IsChildOf(other)) ancestors++;
                if (ancestors != 1) throw new ArgumentException("Veterans must be independent of each other.");
            }
            roots = (Transform[])veterans.Clone();
            Follow(false);
        }

        public void Follow(bool regroup)
        {
            holds = null;
            Regroup = regroup;
            folded = 0;
            Array.Clear(lost, 0, lost.Length);
            formation.Reset();
            Regrouped = false;
        }

        public void HoldAt(Transform[] points)
        {
            if (points == null || points.Length != SquadFormation.Count || Array.Exists(points, t => t == null))
                throw new ArgumentException("Expected four hold points.");
            Follow(false);
            holds = (Transform[])points.Clone();
        }

        private void FixedUpdate()
        {
            Regrouped = false;
            if (roots == null) return;
            var leader = CorePosition(transform.position);
            V travel = leader - previous;
            previous = leader;
            travel.Y = 0;
            if (travel.LengthSquared() > .000001f) heading = V.Normalize(travel);
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i] == null || (holds != null && holds[i] == null)) return;
                positions[i] = CorePosition(roots[i].position);
            }
            if (Regroup) formation.AssignRegroup(positions, heading);
            else if (holds == null)
            {
                // Probe both the wing and its path up to the pilot. Start folding
                // while the rear rank still has room to move in from the sides.
                folded = Mathf.Max(0, folded - Time.fixedDeltaTime);
                for (int i = 2; i < roots.Length; i++)
                {
                    var wing = SquadFormation.Slot(i, leader, heading, false);
                    if (!Free(SquadFormation.Actor(i), wing) ||
                        Physics.SphereCast(World(wing), .5f + FlightCapsule.Skin, World(heading),
                            out _, 5f, 1 << 6, QueryTriggerInteraction.Ignore))
                    {
                        folded = .5f;
                        break;
                    }
                }
            }
            for (int i = 0; i < roots.Length; i++)
            {
                if (Support != null && Support.State((Veteran)i) == Duty.Away) continue;
                if (Exit != null && !Exit.Joined(i)) continue;
                checking = i;
                var goal = holds != null ? CorePosition(holds[i].position) :
                    folded > 0 ? SquadFormation.Slot(i, leader, heading, false, true) :
                    formation.Goal(i, leader, heading, Regroup);
                if (Support != null && !Regroup && holds == null) goal = CorePosition(Support.Goal(i, World(goal)));
                float gap = V.Distance(positions[i], goal);
                if (holds != null) lost[i] = 0;
                else if (lost[i] < LostSeconds) lost[i] = gap > LostGap ? lost[i] + Time.fixedDeltaTime : 0;
                // Aim at the pilot's own free place, since the slot itself can lie in a wall.
                else if (V.Distance(positions[i], leader) < 4 && Free(SquadFormation.Actor(i), positions[i])) lost[i] = 0;
                else goal = leader;
                var step = formation.Step(i, positions[i], goal, Regroup, Time.fixedDeltaTime, clear);
                motion[i] = step.Motion;
                roots[i].position = World(step.Position);
                positions[i] = CorePosition(roots[i].position);
            }
            Regrouped = Regroup && formation.Regrouped(positions, leader, heading);
        }

        // Conservative spheres enclose the adult capsules. Allow separation after a leader overlap.
        private static bool Passes(V from, V delta, V actor, float clearance = 1.9f)
        {
            V offset = actor - from;
            float ahead = V.Dot(offset, delta);
            if (ahead <= 0) return true;
            V nearest = delta * Math.Min(1, ahead / delta.LengthSquared());
            return V.DistanceSquared(offset, nearest) >= clearance * clearance;
        }

        private static bool Free(string id, V at)
        {
            var body = new FlightCapsule(FlightBuild.Adult, id == SquadFormation.Scout ? .705f : .762f);
            Vector3 center = World(at) + Vector3.up * body.CenterY;
            Vector3 axis = Vector3.up * (body.Height * .5f - body.Radius);
            return !Physics.CheckCapsule(center - axis + Vector3.up * FlightMotor.WallInset, center + axis,
                body.Radius + FlightCapsule.Skin, 1 << 6, QueryTriggerInteraction.Ignore);
        }

        private bool Clear(string id, V from, V to)
        {
            if (Permission != null && !Permission(id, from, to)) return false;
            if (lost[checking] >= LostSeconds) return true;
            V delta = to - from;
            if (!Passes(from, delta, previous, pilot != null && pilot.Build == FlightBuild.Adult ? 1.9f : 1.65f)) return false;
            for (int i = 0; i < positions.Length; i++)
                if (i != checking && (Support == null || Support.State((Veteran)i) != Duty.Away) && !Passes(from, delta, positions[i])) return false;

            var body = new FlightCapsule(FlightBuild.Adult, id == SquadFormation.Scout ? .705f : .762f);
            float radius = body.Radius + FlightCapsule.Skin;
            Vector3 center = World(from) + Vector3.up * body.CenterY;
            Vector3 axis = Vector3.up * (body.Height * .5f - body.Radius);
            // PhysX includes exact floor contact in CheckCapsule. Lift just the sole
            // by the flight sweep inset, retaining full side and helmet clearance.
            Vector3 a = center - axis + Vector3.up * FlightMotor.WallInset;
            Vector3 b = center + axis, move = World(delta);
            const int world = 1 << 6;
            const QueryTriggerInteraction ignore = QueryTriggerInteraction.Ignore;
            return !Physics.CheckCapsule(a, b, radius, world, ignore) &&
                !Physics.CapsuleCast(a, b, radius, move.normalized, move.magnitude, world, ignore) &&
                !Physics.CheckCapsule(a + move, b + move, radius, world, ignore);
        }
    }
}
