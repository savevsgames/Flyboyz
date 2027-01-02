using System;
using System.Collections.Generic;
using Flyboyz.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using V = System.Numerics.Vector3;

namespace Flyboyz.Runtime
{
    // Start explicitly after the pilot and room are ready. One fight per pilot.
    [DisallowMultipleComponent, RequireComponent(typeof(SparringDefense))]
    public sealed class BanditoEncounter : MonoBehaviour
    {
        [SerializeField, Min(.4f)] private float retreatSeconds = 1.6f;
        private readonly List<PracticeEnemy> enemies = new List<PracticeEnemy>();
        private FlightController pilot;
        private SparringDefense defense;
        private Bounds room;
        private EnemyGroup<PracticeEnemy> group;
        private EnemyWaves waves;
        private Vector3[] anchors;
        private bool spawning;
        internal bool RecoverStrays { get; set; }
        private float[] inaccessible;
        private float landing;
        public int Wave => waves == null ? 0 : waves.Index + 1;
        public int Remaining => waves?.Remaining ?? 0;
        public bool Cleared => !spawning && waves != null && waves.Cleared;
        internal bool NoticedPilot
        {
            get
            {
                foreach (var enemy in enemies)
                    if (enemy != null && (enemy.Awareness.Alert || enemy.IsKnockedOut)) return true;
                return false;
            }
        }
        public event Action FightCleared;

        private static V Point(Vector3 p) => new V(p.x, p.y, p.z);

        public void Begin(Bounds bounds, Vector3[] spawnPoints, params int[] waveSizes) =>
            StartWaves(bounds, spawnPoints, waveSizes, false);

        internal void BeginEntrance(Bounds bounds, Vector3[] slots) =>
            StartWaves(bounds, slots, new[] { slots.Length - 1 }, true);

        public void BeginSwarm(Bounds bounds, int count = FruitSwarm.DefaultCount)
        {
            var points = FruitSwarm.Anchors(Point(bounds.center), count);
            StartWaves(bounds, Array.ConvertAll(points, p => new Vector3(p.X, p.Y, p.Z)), new[] { count }, true);
        }

        private void StartWaves(Bounds bounds, Vector3[] spawnPoints, int[] waveSizes, bool swarm)
        {
            if (!isActiveAndEnabled) throw new InvalidOperationException("Enable the encounter before starting");
            var plan = new EnemyWaves(waveSizes);
            var brain = new EnemyGroup<PracticeEnemy>(Point(bounds.min), Point(bounds.max), retreatSeconds) { IsSwarm = swarm };
            if (spawnPoints == null || spawnPoints.Length <= plan.Capacity)
                throw new ArgumentException("Provide a spare spawn point in case the pilot occupies one");
            for (int i = 0; i < spawnPoints.Length; ++i)
            {
                var p = Point(spawnPoints[i]);
                if (p != brain.Ring.Clamp(p) || Physics.CheckCapsule(spawnPoints[i] - Vector3.up * .175f,
                    spawnPoints[i] + Vector3.up * .385f, .54f, 1 << 6,
                    QueryTriggerInteraction.Ignore)) throw new ArgumentException("Spawn outside usable room");
                for (int j = 0; j < i; ++j)
                    if (Vector3.Distance(spawnPoints[i], spawnPoints[j]) < 2.5f)
                        throw new ArgumentException("Space spawn points at least 2.5 units apart");
            }

            StopFight();
            pilot = GetComponent<FlightController>();
            defense = GetComponent<SparringDefense>();
            if (!defense.isActiveAndEnabled || !defense.PressureEnabled)
                throw new InvalidOperationException("Enable pilot defense and pressure");
            room = bounds;
            anchors = (Vector3[])spawnPoints.Clone();
            waves = plan;
            if (RecoverStrays) inaccessible = new float[anchors.Length];
            group = brain;
            pilot.PoseReset += Restart;
            Restart();
        }

        private void Restart()
        {
            if (spawning) defense.ExitGroup(group);
            RemoveEnemies();
            group.Reset();
            waves.Reset();
            defense.EnterGroup(group, room);
            spawning = true;
        }

        // Defer transitions until all impact and reset callbacks have returned.
        private void LateUpdate()
        {
            if (!spawning) return;
            if (RecoverStrays && waves.Remaining > 0) Recover(Time.deltaTime);
            if (waves.Remaining == 0)
            {
                // Score KOs immediately. Give the last thrown bodies time to finish
                // their sweeps before clearing the room or exposing a new wave.
                landing += Time.deltaTime;
                if (!RecoverStrays || landing < 2)
                    foreach (var enemy in enemies)
                        if (enemy != null && enemy.isActiveAndEnabled && enemy.IsThrown) return;
                RemoveEnemies();
                group.Reset();
                if (!waves.Advance())
                {
                    spawning = false;
                    pilot.PoseReset -= Restart;
                    defense.ExitGroup(group);
                    FightCleared?.Invoke();
                    return;
                }
            }
            if (enemies.Count != 0 || !room.Contains(transform.position)) return;
            foreach (var at in anchors)
            {
                if (Vector3.Distance(at, transform.position) < 1.2f) continue;
                Spawn(at, waves.Index, enemies.Count);
                if (enemies.Count == waves.Remaining) break;
            }
        }

        // Opening arenas have open sight lines. Bring an unreachable foe back to
        // a spare surveyed point without resetting its health or awarding a KO.
        private void Recover(float dt)
        {
            const int world = 1 << 6;
            const QueryTriggerInteraction ignore = QueryTriggerInteraction.Ignore;
            for (int i = 0; i < enemies.Count; i++)
            {
                var enemy = enemies[i];
                if (enemy == null || !enemy.isActiveAndEnabled || enemy.IsKnockedOut)
                {
                    waves.KnockOut(waves.Index, i); // idempotent even after a normal KO
                    continue;
                }
                Vector3 here = enemy.transform.position;
                if (!room.Contains(transform.position) || enemy.IsThrown || enemy.IsSnared ||
                    (room.Contains(here) && !Physics.CheckSphere(here, .25f, world, ignore) &&
                    !Physics.Linecast(transform.position, here, world, ignore)))
                {
                    inaccessible[i] = 0;
                    continue;
                }
                inaccessible[i] += dt;
                if (inaccessible[i] < 2) continue;
                foreach (var at in anchors)
                {
                    if (Vector3.Distance(at, transform.position) < 2 ||
                        Physics.CheckCapsule(at - Vector3.up * .175f, at + Vector3.up * .385f, .54f, world, ignore) ||
                        Physics.Linecast(transform.position, at, world, ignore)) continue;
                    bool free = true;
                    foreach (var other in enemies)
                        if (other != null && other != enemy && !other.IsKnockedOut &&
                            Vector3.Distance(other.transform.position, at) < 1.9f) { free = false; break; }
                    if (!free) continue;
                    enemy.transform.position = at;
                    enemy.Velocity = Vector3.zero;
                    inaccessible[i] = 0;
                    break;
                }
            }
        }

        private void Spawn(Vector3 at, int wave, int slot)
        {
            var root = new GameObject(group.IsSwarm ? $"Fruit Fly {slot + 1}" : $"Mosquito Bandito {wave + 1}-{slot + 1}");
            SceneManager.MoveGameObjectToScene(root, gameObject.scene);
            root.transform.position = at;
            root.transform.LookAt(transform.position);
            Body(root.transform, group.IsSwarm);
            var enemy = root.AddComponent<PracticeEnemy>();
            if (group.IsSwarm)
            {
                enemy.IsLightweight = true;
                enemy.StartingHealth = FruitSwarm.Health(slot);
            }
            enemy.Configure(pilot, at);
            enemies.Add(enemy);
            group.Join(enemy);
            enemy.Hit += (_, __) => group.Hurt(enemy, pilot.EnemyTime);
            enemy.KnockedOut += () =>
            {
                if (waves.KnockOut(wave, slot)) enemy.HideWhenLanded();
            };
        }

        private void RemoveEnemies()
        {
            foreach (var enemy in enemies)
                if (enemy != null)
                {
                    enemy.gameObject.SetActive(false);
                    Destroy(enemy.gameObject);
                }
            enemies.Clear();
            landing = 0;
            if (inaccessible != null) Array.Clear(inaccessible, 0, inaccessible.Length);
        }

        private void OnDisable() => StopFight();

        public void StopFight()
        {
            if (pilot != null) pilot.PoseReset -= Restart;
            if (spawning && defense != null) defense.ExitGroup(group);
            spawning = false;
            RemoveEnemies();
            waves = null;
            group = null;
        }

        internal static void FruitFly(Transform root) => Body(root,true);

        private static void Body(Transform root, bool swarm)
        {
            void Part(string label, Vector3 position, Vector3 scale)
            {
                var part = FlightPrimitive.Make(PrimitiveType.Sphere);
                part.name = label;
                part.GetComponent<Collider>().enabled = false;
                part.transform.SetParent(root, false);
                part.transform.localPosition = position;
                part.transform.localScale = scale;
            }
            Part("Abdomen", new Vector3(0, -.12f, -.18f), new Vector3(.34f, .49f, .7f));
            Part("Head", new Vector3(0, .12f, .18f), Vector3.one * .46f);
            if (swarm)
            {
                root.localScale = Vector3.one * .72f;
                Part("Eyes", new Vector3(0, .16f, .32f), new Vector3(.56f, .3f, .26f));
            }
            else Part("Proboscis", new Vector3(0, .1f, .57f), new Vector3(.045f, .045f, .61f));
            for (int sign = -1; sign <= 1; sign += 2)
                Part("Wing", new Vector3(sign * .32f, .25f, -.15f), new Vector3(.56f, .065f, .35f));
        }
    }
}
