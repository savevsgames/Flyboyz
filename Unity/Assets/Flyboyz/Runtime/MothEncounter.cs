using System;
using Flyboyz.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using V = System.Numerics.Vector3;

namespace Flyboyz.Runtime
{
    // Mount on the pilot. The supplied centre sits just in front of the entrance.
    [DisallowMultipleComponent, RequireComponent(typeof(SparringDefense), typeof(TargetLock))]
    public sealed class MothEncounter : MonoBehaviour
    {
        private readonly MothEclipse eclipse = new MothEclipse();
        private readonly Targetable[] moths = new Targetable[MothEclipse.Count];
        private readonly Vector3[] slots = new Vector3[MothEclipse.Count];
        private FlightController pilot;
        private SparringDefense defense;
        private SquadSupport support;
        private TargetLock targeting;
        private EnemyGroup<PracticeEnemy> group;
        private Quaternion facing;
        private int remaining;
        public bool Revealed => eclipse.Revealed;
        public float Focus => eclipse.Focus;
        public event Action EntranceRevealed;
        public event Action FightCleared;

        private static V Point(Vector3 position) => new V(position.x, position.y, position.z);

        public void Begin(Bounds room, Transform centre)
        {
            if (centre == null || !isActiveAndEnabled) throw new ArgumentException("Supply a live entrance.");
            var next = new EnemyGroup<PracticeEnemy>(Point(room.min), Point(room.max), MothEclipse.RetreatSeconds);
            var points = new Vector3[moths.Length];
            for (int i = 0; i < points.Length; i++)
            {
                V at = MothEclipse.Slot(i);
                points[i] = centre.position + centre.rotation * new Vector3(at.X, at.Y, at.Z);
                if (next.Ring.Clamp(Point(points[i])) != Point(points[i]) ||
                    Physics.CheckSphere(points[i], .92f, 1 << 6, QueryTriggerInteraction.Ignore))
                    throw new ArgumentException("Keep the six moths inside the arena and clear of walls.");
            }
            StopFight();
            pilot = GetComponent<FlightController>();
            defense = GetComponent<SparringDefense>();
            targeting = GetComponent<TargetLock>();
            if (!defense.isActiveAndEnabled || !defense.PressureEnabled)
                throw new InvalidOperationException("Enable pressure before starting.");
            defense.EnterGroup(next, room);
            group = next;
            facing = centre.rotation;
            points.CopyTo(slots, 0);
            pilot.PoseReset += Restart;
            support = GetComponent<SquadSupport>();
            if (support != null) support.Acted += Assist;
            Restart();
        }

        private void Restart()
        {
            RemoveMoths();
            eclipse.Reset();
            group.Reset();
            remaining = moths.Length;
            for (int i = 0; i < moths.Length; i++)
            {
                var root = CreateVisual(gameObject.scene, i + 1, slots[i], facing);
                moths[i] = root.AddComponent<Targetable>();
            }
        }

        internal static GameObject CreateVisual(Scene scene, int number, Vector3 position, Quaternion facing)
        {
            var root = new GameObject("Moth Assassin " + number);
            SceneManager.MoveGameObjectToScene(root, scene);
            root.transform.SetPositionAndRotation(position, facing);
            Part(root.transform, "Body", PrimitiveType.Sphere, Vector3.zero, new Vector3(.56f, 1, .56f));
            var wings = new GameObject("Wings").transform;
            wings.SetParent(root.transform, false);
            for (int side = -1; side <= 1; side += 2)
                Part(wings, "Wing", PrimitiveType.Cube, Vector3.right * (.62f * side), new Vector3(1.31f, 2.56f, .1f));
            return root;
        }

        private static void Part(Transform parent, string label, PrimitiveType shape, Vector3 position, Vector3 size)
        {
            var go = GameObject.CreatePrimitive(shape);
            go.name = label;
            go.GetComponent<Collider>().enabled = false;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = size;
            var tint = new MaterialPropertyBlock();
            tint.SetColor("_BaseColor", shape == PrimitiveType.Cube ? new Color(.13f, .08f, .2f) : Color.yellow);
            go.GetComponent<Renderer>().SetPropertyBlock(tint);
        }

        private void Assist(SupportMove move, Targetable target)
        {
            if (move != SupportMove.None && Array.IndexOf(moths, target) >= 0) TryBreak(target, true);
        }

        private void TryBreak(Targetable target, bool assist)
        {
            if (group == null || Revealed || !target) return;
            Vector3 point = target.Aim.position;
            if (!eclipse.Step(assist ? 0 : Time.deltaTime, !assist, assist, Vector3.Distance(transform.position, point),
                !Physics.Linecast(transform.position, point, 1 << 6, QueryTriggerInteraction.Ignore))) return;

            foreach (var moth in moths)
            {
                moth.transform.Find("Wings").localScale = new Vector3(.43f, .19f, 1);
                var enemy = moth.gameObject.AddComponent<PracticeEnemy>();
                enemy.Configure(pilot, moth.transform.position);
                group.Join(enemy);
                enemy.Hit += (_, __) => group.Hurt(enemy, pilot.EnemyTime);
                enemy.KnockedOut += () =>
                {
                    enemy.HideWhenLanded();
                    remaining--;
                };
            }
            EntranceRevealed?.Invoke();
        }

        private void LateUpdate()
        {
            if (group == null) return;
            if (remaining == 0)
            {
                foreach (var m in moths) if (m != null && m.gameObject.activeSelf) return;
                StopFight();
                FightCleared?.Invoke();
                return;
            }
            if (Revealed) return;
            if (pilot.Clock.Active && targeting != null && targeting.Current &&
                Array.IndexOf(moths, targeting.Current) >= 0) TryBreak(targeting.Current, false);
            else eclipse.Step(0, false, false, 0, false);
        }

        private void RemoveMoths()
        {
            for (int i = 0; i < moths.Length; i++)
            {
                if (!moths[i]) continue;
                moths[i].gameObject.SetActive(false);
                Destroy(moths[i].gameObject);
                moths[i] = null;
            }
        }

        private void OnDisable() => StopFight();

        public void StopFight()
        {
            if (pilot != null) pilot.PoseReset -= Restart;
            if (support != null) support.Acted -= Assist;
            if (group != null && defense != null) defense.ExitGroup(group);
            group = null;
            RemoveMoths();
        }
    }
}
