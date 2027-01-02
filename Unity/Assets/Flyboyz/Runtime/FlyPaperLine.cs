using System;
using Flyboyz.Core;
using UnityEngine;
using V = System.Numerics.Vector3;

namespace Flyboyz.Runtime
{
    // Each hooked line lives independently of the newly loaded spool.
    [DefaultExecutionOrder(-45)]
    public sealed class FlyPaperLine : MonoBehaviour
    {
        private const int World = 1 << 6;
        private const QueryTriggerInteraction Ignore = QueryTriggerInteraction.Ignore;
        private readonly FlyPaperReel rope = new FlyPaperReel();
        private FlightController pilot;
        private PracticeEnemy victim, second;
        private Transform end;
        private Vector3 point;
        private GameObject strip;
        private bool released;
        public Targetable Snared { get; private set; }
        public bool Passive { get; private set; }
        public bool Loaded => released || rope.Loaded;
        public string PilotLoop => Passive ? "ReelPayOut" : rope.Weight == ReelWeight.Heavy ? "ReelTow" : "ReelPull";
        public event Action<Vector3> Hooked;
        // For Presentation, which draws the real paper in place of the strip.
        public Vector3 End => rope.Hooked && end != null ? end.TransformPoint(point) : pilot.transform.position;
        public GameObject Strip => strip;
        private static V CorePoint(Vector3 p) => new V(p.x, p.y, p.z);
        private static Vector3 WorldPoint(V p) => new Vector3(p.X, p.Y, p.Z);

        public static FlyPaperLine Fire(FlightController pilot, PracticeEnemy enemy) =>
            Create(pilot, enemy.GetComponent<Targetable>(), enemy);
        public static FlyPaperLine Fire(FlightController pilot, Targetable passive) =>
            Create(pilot, passive, null);

        private static FlyPaperLine Create(FlightController pilot, Targetable target, PracticeEnemy enemy)
        {
            var line = pilot.gameObject.AddComponent<FlyPaperLine>();
            line.pilot = pilot;
            line.Snared = target;
            line.victim = enemy;
            line.Passive = enemy == null;
            line.rope.Snare(enemy != null ? enemy.ReelWeight : ReelWeight.Heavy);
            pilot.PoseReset += line.Release;
            line.strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            line.strip.name = "Fly paper";
            line.strip.transform.SetParent(pilot.transform, false);
            line.strip.GetComponent<Collider>().enabled = false;
            var surface = line.strip.GetComponent<Renderer>();
            var pipeline = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
            if (pipeline != null) surface.sharedMaterial = pipeline.defaultMaterial;
            var paint = new MaterialPropertyBlock();
            paint.SetColor("_BaseColor", Color.yellow);
            paint.SetColor("_Color", Color.yellow);
            surface.SetPropertyBlock(paint);
            if (enemy != null) enemy.Snare(line.rope.Profile.Interrupt);
            line.Draw();
            return line;
        }

        private Vector3 Other => rope.Hooked ? end.TransformPoint(point) : pilot.transform.position;

        public bool TryHook(Targetable candidate, Transform view)
        {
            if (Loaded || Snared == null) return false;
            float range = WeaponRow.For(Weapon.Reel).Reach;
            Vector3 at;
            if (candidate != null && candidate != Snared && candidate.isActiveAndEnabled &&
                candidate.TryGetComponent<PracticeEnemy>(out var actor) && actor.TrainsWith(pilot) &&
                actor.isActiveAndEnabled && !actor.IsKnockedOut && !actor.IsSnared)
            {
                at = candidate.Aim.position;
                end = candidate.Aim;
                second = actor;
            }
            else
            {
                if (!Physics.Raycast(view.position, view.forward, out var hit,
                    range + Vector3.Distance(view.position, transform.position), World, Ignore)) return false;
                at = hit.point + hit.normal * .04f;
                end = hit.transform;
                second = null;
            }
            if (Vector3.Distance(transform.position, at) > range || Vector3.Distance(Snared.Aim.position, at) > range ||
                Physics.Linecast(transform.position, at, World, Ignore) ||
                Physics.Linecast(Snared.Aim.position, at, World, Ignore)) { second = null; return false; }
            point = end.InverseTransformPoint(at);
            rope.Hook();
            if (second != null) second.Snare(FlyPaperReel.HookSeconds);
            Hooked?.Invoke(at);
            return true;
        }

        private void FixedUpdate()
        {
            if (released) return;
            if (pilot == null || !pilot.isActiveAndEnabled || Snared == null || !Snared.isActiveAndEnabled ||
                (rope.Hooked && end == null) || (!Passive && (victim == null || !victim.isActiveAndEnabled ||
                !victim.IsSnared || victim.IsThrown)) ||
                (second != null && (!second.isActiveAndEnabled || second.IsKnockedOut)))
            {
                Release();
                return;
            }
            if (Passive && !rope.Hooked) return;
            Vector3 offset = Other - Snared.Aim.position;
            if (offset.magnitude > WeaponRow.For(Weapon.Reel).Reach * 1.5f ||
                Physics.Linecast(Snared.Aim.position, Other, World, Ignore))
            {
                Release();
                return;
            }
            rope.Step(CorePoint(offset), Time.fixedDeltaTime * pilot.Clock.EnemyRate, out var enemy, out var tow);
            if (!Passive)
            {
                MoveEnemy(WorldPoint(enemy));
                pilot.ReelDrift += WorldPoint(tow);
            }
            if (!rope.Active) Release();
        }

        private void MoveEnemy(Vector3 delta)
        {
            if (delta.sqrMagnitude < 1e-10f) return;
            Vector3 from = victim.transform.position;
            Vector3 a = from - Vector3.up * .175f, b = from + Vector3.up * .385f;
            if (Physics.CheckCapsule(a, b, HeavyStrike.Radius, World, Ignore)) return;
            if (Physics.CapsuleCast(a, b, HeavyStrike.Radius, delta.normalized, out var hit,
                delta.magnitude + HeavyStrike.Skin, World, Ignore))
                delta = delta.normalized * Mathf.Max(0, hit.distance - HeavyStrike.Skin);
            if (pilot.TryGetComponent<SparringDefense>(out var defense) &&
                defense.ClampThrow(from, from + delta) != from + delta) return;
            float fraction = SparringRing.PilotFraction(CorePoint(from), CorePoint(delta), CorePoint(transform.position));
            victim.transform.position = from + delta * fraction;
        }

        private void LateUpdate()
        {
            if (!released && Snared != null && (!rope.Hooked || end != null)) Draw();
        }

        private void Draw()
        {
            Vector3 a = Snared.Aim.position, b = Other;
            strip.transform.position = (a + b) * .5f;
            if ((b - a).sqrMagnitude > .0001f) strip.transform.forward = (b - a).normalized;
            strip.transform.localScale = new Vector3(.05f, .025f, Vector3.Distance(a, b));
        }

        public void Release()
        {
            if (released) return;
            released = true;
            if (pilot != null) pilot.PoseReset -= Release;
            if (victim != null) victim.IsSnared = false;
            if (second != null) second.IsSnared = false;
            if (strip != null) Destroy(strip);
            Destroy(this);
        }

        private void OnDisable() => Release();
    }
}
