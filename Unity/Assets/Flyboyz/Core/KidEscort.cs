using System;
using System.Collections.Generic;
using System.Numerics;

namespace Flyboyz.Core
{
    // Track the last stretch of Dad's route by distance, including vertical flight.
    public sealed class KidEscort
    {
        public const float Spacing = 2.5f, StuckSeconds = 2f, CatchUpSpeed = 14f;
        private readonly SquadFormation guidance = new SquadFormation();
        private readonly Queue<Vector3> trail = new Queue<Vector3>();
        private readonly SquadClearance check;
        private SquadClearance permission;
        private Vector3 tail, previous;
        private float length, nearest, idle;
        public bool Active { get; private set; }
        public bool AtMark { get; private set; }

        public KidEscort() => check = Clear;

        // The guidance slot is private scratch space. Mission checks always see the kid.
        private bool Clear(string _, Vector3 from, Vector3 to) =>
            permission(RescueMission.Kid, from, to);

        public void Release()
        {
            Active = AtMark = false;
            trail.Clear();
            guidance.Reset();
            permission = null;
        }

        public void Follow(Vector3 dad, Vector3 forward)
        {
            Release();
            Active = true;
            previous = dad;
            tail = dad - Spacing * (forward.LengthSquared() > .0001f ?
                Vector3.Normalize(forward) : Vector3.UnitZ);
            length = Spacing;
            trail.Enqueue(dad);
        }

        public void WaitAt(Vector3 mark)
        {
            Release();
            Active = true;
            tail = mark;
            nearest = float.PositiveInfinity;
            idle = 0;
        }

        private void Advance(Vector3 dad)
        {
            float distance = Vector3.Distance(previous, dad);
            if (distance < .01f) return;
            previous = dad;
            trail.Enqueue(dad);
            length += distance;
            while (length > Spacing)
            {
                Vector3 next = trail.Peek();
                float segment = Vector3.Distance(tail, next);
                if (segment > length - Spacing)
                {
                    tail += (next - tail) * ((length - Spacing) / segment);
                    length = Spacing;
                    break;
                }
                tail = trail.Dequeue();
                length -= segment;
            }
        }

        // The story waits for him at a mark, so he must always arrive. Without progress
        // for a while, he goes straight there and passes whatever holds him up.
        private bool Stuck(Vector3 kid, float dt)
        {
            if (idle >= StuckSeconds) return true;
            float gap = Vector3.Distance(kid, tail);
            if (gap < nearest - .05f)
            {
                nearest = gap;
                idle = 0;
            }
            else idle += dt;
            return false;
        }

        private SquadStep Slide(Vector3 kid, float dt)
        {
            Vector3 offset = tail - kid;
            float gap = offset.Length(), reach = CatchUpSpeed * dt;
            return new SquadStep(gap <= reach ? tail : kid + offset * (reach / gap), SquadMotion.Following);
        }

        public SquadStep Step(Vector3 kid, Vector3 dad, float dt, SquadClearance clear)
        {
            if (!Active) return new SquadStep(kid, SquadMotion.Holding);
            permission = clear ?? throw new ArgumentNullException(nameof(clear));
            bool waiting = trail.Count == 0;
            if (!waiting) Advance(dad);
            var step = waiting && Stuck(kid, dt) ? Slide(kid, dt) : guidance.Step(0, kid, tail, false, dt, check);
            AtMark = waiting && Vector3.DistanceSquared(step.Position, tail) <=
                SquadFormation.Arrival * SquadFormation.Arrival;
            return step;
        }
    }
}
