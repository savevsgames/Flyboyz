using System.Collections.Generic;
using Flyboyz.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using V = System.Numerics.Vector3;

namespace Flyboyz.Runtime
{
    // Damage may already have retired the target. In that case a short-lived
    // primitive carries the same momentum without restoring its lock or HP.
    internal sealed class EnemyThrow : MonoBehaviour
    {
        private readonly HashSet<PracticeEnemy> struck = new HashSet<PracticeEnemy>();
        private FlightController pilot;
        private PracticeEnemy actor;
        private Vector3 direction;
        private float remaining;
        private double last;
        private const int World = 1 << 6;

        internal static EnemyThrow StartFlight(FlightController pilot, PracticeEnemy enemy, Vector3 direction, float distance)
        {
            bool retired = enemy.IsKnockedOut;
            var root = retired ? GameObject.CreatePrimitive(PrimitiveType.Sphere) : new GameObject();
            if (retired)
            {
                root.GetComponent<Collider>().enabled = false;
                root.transform.localScale = Vector3.one * .72f;
            }
            root.name = "Thrown body";
            SceneManager.MoveGameObjectToScene(root, pilot.gameObject.scene);
            root.transform.position = enemy.transform.position;
            var flight = root.AddComponent<EnemyThrow>();
            flight.pilot = pilot;
            if (!retired) flight.actor = enemy;
            flight.direction = direction;
            flight.remaining = distance;
            flight.last = pilot.EnemyTime;
            pilot.PoseReset += flight.Stop;
            return flight;
        }

        private static V Point(Vector3 p) => new V(p.x,p.y,p.z);

        private void LateUpdate()
        {
            if (pilot == null || !pilot.isActiveAndEnabled ||
                (!ReferenceEquals(actor, null) && (actor == null || !actor.isActiveAndEnabled || actor.IsKnockedOut)))
            {
                Stop();
                return;
            }
            double now = pilot.EnemyTime;
            float dt = (float)(now - last);
            last = now;
            if (dt <= 0) return;
            Vector3 from = transform.position;
            float step = HeavyStrike.Travel(remaining, dt);
            var a = from - Vector3.up * .175f;
            var b = from + Vector3.up * .385f;
            const QueryTriggerInteraction ignore = QueryTriggerInteraction.Ignore;
            if (Physics.CheckCapsule(a, b, HeavyStrike.Radius, World, ignore)) { Stop(); return; }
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
            transform.position = next;
            if (actor != null) actor.transform.position = next;
            for (int i = Targetable.Active.Count - 1; i >= 0; --i)
            {
                var target = Targetable.Active[i];
                if (!target.TryGetComponent<PracticeEnemy>(out var other) || other == actor ||
                    !other.TrainsWith(pilot) || struck.Contains(other)) continue;
                Vector3 at = target.Aim.position;
                if (HeavyStrike.Crosses(Point(from), Point(next), Point(at), target.Radius) &&
                    !Physics.Linecast(next, at, World, ignore))
                {
                    struck.Add(other);
                    other.KnockDown();
                }
            }
            remaining -= step;
            if (remaining <= .0001f || wall) Stop();
        }

        internal void Stop()
        {
            enabled = false;
            Destroy(gameObject);
        }

        private void OnDisable()
        {
            if (pilot != null) pilot.PoseReset -= Stop;
        }
    }
}
