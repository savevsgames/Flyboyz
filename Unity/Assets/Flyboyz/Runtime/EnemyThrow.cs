using System.Collections.Generic;
using Flyboyz.Core;
using UnityEngine;
using V = System.Numerics.Vector3;

namespace Flyboyz.Runtime
{
    // Owned by the enemy. Knockout removes targetability, not the moving body.
    internal sealed class EnemyThrow
    {
        private readonly HashSet<PracticeEnemy> struck = new HashSet<PracticeEnemy>();
        private readonly FlightController pilot;
        private readonly PracticeEnemy actor;
        private readonly Vector3 direction;
        private float remaining;
        private readonly bool heavy;
        private double last;
        private const int World = 1 << 6;

        internal EnemyThrow(FlightController pilot, PracticeEnemy actor, Vector3 direction, float distance, bool heavy)
        {
            this.pilot = pilot;
            this.actor = actor;
            this.direction = direction;
            remaining = distance;
            last = pilot.EnemyTime;
            this.heavy = heavy;
            Vector3 from = pilot.transform.position, to = actor.transform.position;
            if (heavy && (from - to).sqrMagnitude <= HeavyStrike.KnockdownRadius * HeavyStrike.KnockdownRadius)
                Scatter(from, to);
        }

        private static V Point(Vector3 p) => new V(p.x,p.y,p.z);

        internal bool Step()
        {
            if (pilot == null || !pilot.isActiveAndEnabled) return false;
            double now = pilot.EnemyTime;
            float dt = (float)(now - last);
            last = now;
            if (dt <= 0) return true;
            Vector3 from = actor.transform.position;
            float step = HeavyStrike.Travel(remaining, dt);
            var a = from - Vector3.up * .175f;
            var b = from + Vector3.up * .385f;
            const QueryTriggerInteraction ignore = QueryTriggerInteraction.Ignore;
            if (Physics.CheckCapsule(a, b, HeavyStrike.Radius, World, ignore)) return false;
            bool wall = Physics.CapsuleCast(a, b, HeavyStrike.Radius, direction, out var hit,
                step + HeavyStrike.Skin, World, ignore);
            if (wall) step = HeavyStrike.Travel(remaining, dt, hit.distance);
            Vector3 next = from + direction * step;
            if (pilot.TryGetComponent<SparringDefense>(out var defense))
            {
                var bound = defense.ClampThrow(from, next);
                if (bound != next)
                {
                    // Stop at the boundary without snapping sideways along the wall.
                    wall = true;
                    next = from;
                }
            }
            actor.transform.position = next;
            Scatter(from, next);
            remaining -= step;
            return remaining > .0001f && !wall;
        }

        private void Scatter(Vector3 from, Vector3 next)
        {
            for (int i = Targetable.Active.Count - 1; i >= 0; --i)
            {
                var target = Targetable.Active[i];
                if (!target.TryGetComponent<PracticeEnemy>(out var other) || other == actor ||
                    !other.isActiveAndEnabled || !other.TrainsWith(pilot) || struck.Contains(other)) continue;
                Vector3 at = target.Aim.position;
                if (HeavyStrike.Crosses(Point(from), Point(next), Point(at), target.Radius, heavy) &&
                    !Physics.Linecast(next, at, World, QueryTriggerInteraction.Ignore))
                {
                    struck.Add(other);
                    other.KnockDown();
                }
            }
        }
    }
}
