using System;
using Flyboyz.Core;
using UnityEngine;
using V = System.Numerics.Vector3;

namespace Flyboyz.Runtime
{
    // Mount on Dad. The independent kid visual has no player motor until Rescue.
    [DisallowMultipleComponent, DefaultExecutionOrder(50)]
    public sealed class KidFollow : MonoBehaviour
    {
        private readonly KidEscort route = new KidEscort();
        private Transform kid;
        private FlightController pilot;
        private SquadClearance clear;
        public SquadClearance Permission { get; set; }
        public SquadMotion Motion { get; private set; }
        public bool AtMark => kid != null && route.AtMark;

        private static V CorePosition(Vector3 p) => new V(p.x, p.y, p.z);
        private static Vector3 World(V p) => new Vector3(p.X, p.Y, p.Z);

        private void OnEnable()
        {
            clear = Clear;
            pilot = GetComponent<FlightController>();
            if (pilot != null) pilot.PoseReset += Follow;
        }

        private void OnDisable()
        {
            if (pilot != null) pilot.PoseReset -= Follow;
            Release();
        }

        public void Configure(Transform childRoot)
        {
            if (childRoot == null || childRoot.IsChildOf(transform) || transform.IsChildOf(childRoot))
                throw new ArgumentException("Expected an independent kid root.");
            kid = childRoot;
            Follow();
        }

        public void Follow()
        {
            if (kid == null) return;
            route.Follow(CorePosition(transform.position), CorePosition(transform.forward));
            Motion = SquadMotion.Holding;
        }

        public void WaitAt(Transform mark)
        {
            if (mark == null) throw new ArgumentNullException(nameof(mark));
            if (kid == null) return;
            route.WaitAt(CorePosition(mark.position));
            Motion = SquadMotion.Holding;
        }

        public void Release()
        {
            kid = null;
            route.Release();
            Motion = SquadMotion.Holding;
        }

        private void FixedUpdate()
        {
            if (kid == null) return;
            var step = route.Step(CorePosition(kid.position), CorePosition(transform.position),
                Time.fixedDeltaTime, clear);
            Motion = step.Motion;
            Vector3 next = World(step.Position);
            Vector3 facing = Vector3.ProjectOnPlane(next - kid.position, Vector3.up);
            if (facing.sqrMagnitude > .000001f) kid.rotation = Quaternion.LookRotation(facing);
            kid.position = next;
        }

        private bool Clear(string actor, V from, V to)
        {
            if (Permission != null && !Permission(actor, from, to)) return false;
            var body = new FlightCapsule(FlightBuild.Kid);
            float radius = body.Radius + FlightCapsule.Skin;
            Vector3 center = World(from) + Vector3.up * body.CenterY;
            Vector3 axis = Vector3.up * (body.Height * .5f - body.Radius);
            // Inset the bottom 0.002 U to allow departure from a flush floor.
            Vector3 a = center - axis + Vector3.up * .002f, b = center + axis, delta = World(to - from);
            const int world = 1 << 6;
            const QueryTriggerInteraction ignore = QueryTriggerInteraction.Ignore;
            return !Physics.CheckCapsule(a, b, radius, world, ignore) &&
                !Physics.CapsuleCast(a, b, radius, delta.normalized, delta.magnitude, world, ignore) &&
                !Physics.CheckCapsule(a + delta, b + delta, radius, world, ignore);
        }
    }
}
