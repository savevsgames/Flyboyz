using System;
using System.IO;
using Flyboyz.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Flyboyz.Runtime
{
    // Opt-in, standalone mitt at identity. Never run two campaign writers.
    [DisallowMultipleComponent, RequireComponent(typeof(FlightController), typeof(PilotWeaponry), typeof(BanditoEncounter))]
    public sealed class JackpotLesson : MonoBehaviour
    {
        [SerializeField] private Transform mitt;
        private readonly Targetable[] studs = new Targetable[3];
        private readonly Renderer[] faces = new Renderer[3];
        private Transform coach, stance;
        private GameObject proxy;
        private CampaignProgress ledger;
        private StaffLesson lesson;
        private PilotWeaponry gear;
        private BanditoEncounter encounter;
        private string slot, error;
        private bool fighting, dirty;
        private Bounds arena;

        public void Configure(Transform room) => mitt = room;

        private void Start()
        {
            if (mitt == null || GetComponent<OpeningDirector>() != null || GetComponent<PracticeMenu>() != null)
                throw new InvalidOperationException("Use a standalone mitt with a dedicated kid pilot");
            slot = OpeningDirector.TestSavePath ?? Path.Combine(Application.persistentDataPath, "opening-v1.save");
            try { ledger = StoryPlayer.Active?.Ledger ?? ProgressFile.Load(slot); }
            catch (Exception e) when (StorageError(e)) { error = e.Message; return; }
            lesson = new StaffLesson(ledger);
            gear = GetComponent<PilotWeaponry>();
            gear.Bind(ledger, Save);
            encounter = GetComponent<BanditoEncounter>();
            encounter.FightCleared += Cleared;
            var pilot = GetComponent<FlightController>();
            coach = mitt.Find("socket.coach");
            stance = mitt.Find("socket.staff");
            var half = StaffLesson.HalfSize;
            arena = new Bounds(coach.position + coach.forward * StaffLesson.ArenaOffset,
                new Vector3(half.X, half.Y, half.Z) * 2);
            GetComponent<SparringDefense>().BindHealth(ledger, () => {
                StoryPlayer.Active?.Stats.Retry();
                pilot.RequestSpawn(lesson.Ready ? stance.position : mitt.Find("socket.plan.2").position); });
            proxy = FlightPrimitive.Make(PrimitiveType.Capsule, new Color(.24f,.4f,.16f));
            proxy.name = "Jackpot";
            proxy.GetComponent<Collider>().enabled = false;
            proxy.transform.SetParent(coach, false);
            proxy.transform.localScale = new Vector3(.8f, .7f, .8f);
            for (int i = 0; i < studs.Length; i++)
            {
                int index = i;
                Transform stud = mitt.Find("staff.hit." + i);
                faces[i] = stud.GetComponent<Renderer>();
                // Solid studs hide their centres from the normal visibility ray.
                var aim = new GameObject("Staff face " + i).transform;
                aim.SetParent(stud, false);
                aim.position = stud.position - stance.forward * (stud.lossyScale.z * .5f + StaffLesson.FaceGap);
                studs[i] = aim.gameObject.AddComponent<Targetable>();
                studs[i].LessonHit += weapon =>
                {
                    if (!lesson.Strike(index, weapon)) return;
                    Refresh();
                    dirty = true; // one write even if one sweep touches all three
                };
            }
            Refresh();
        }

        private static bool StorageError(Exception e) => e is IOException || e is InvalidDataException ||
            e is UnauthorizedAccessException || e is NotSupportedException;

        private void Save()
        {
            if (StoryPlayer.Active != null) { dirty = false; StoryPlayer.Active.Save(); return; }
            try { ProgressFile.Save(slot, ledger); dirty = false; error = null; }
            catch (Exception e) when (StorageError(e)) { error = e.Message; dirty = true; }
        }

        private void LateUpdate()
        {
            if (dirty && error == null) Save();
        }

        private void Refresh()
        {
            for (int i = 0; i < studs.Length; i++)
            {
                bool lit = lesson.Lit(i);
                studs[i].enabled = lesson.Learned && !lit;
                if (!lit) continue;
                var tint = new MaterialPropertyBlock();
                tint.SetColor("_BaseColor", Color.cyan);
                tint.SetColor("_Color", Color.cyan);
                faces[i].SetPropertyBlock(tint);
            }
        }

        public void Read(InputActionMap map)
        {
            if (lesson == null) return;
            bool press = map.FindAction("Interact", true).WasPressedThisFrame();
            if (error != null) { if (press) Save(); return; }
            gear.Read(map);
            if (lesson.CanLearn(press, Vector3.Distance(transform.position, coach.position)) &&
                gear.Teach(Weapon.Staff))
            {
                gear.Select(Weapon.Staff);
                Refresh();
            }
            if (lesson.Ready && !fighting && arena.Contains(transform.position))
            {
                encounter.BeginSwarm(arena, StaffLesson.SwarmSize);
                fighting = true;
            }
        }

        private void Cleared()
        {
            if (!fighting) return;
            fighting = false;
            if (lesson.ClearSwarm()) { Save(); StoryPlayer.Active?.EnterMemory(); }
        }

        private void OnEnable()
        {
            if (proxy != null) { proxy.SetActive(true); Refresh(); }
        }

        private void OnDisable()
        {
            if (dirty && error == null) Save();
            if (fighting && encounter != null) encounter.StopFight();
            fighting = false;
            if (proxy != null) proxy.SetActive(false);
            foreach (var stud in studs) if (stud != null) stud.enabled = false;
        }

        private void OnDestroy()
        {
            if (encounter != null) encounter.FightCleared -= Cleared;
            if (proxy != null) Destroy(proxy);
            foreach (var stud in studs) if (stud != null) Destroy(stud.gameObject);
            foreach (var face in faces) if (face != null) face.SetPropertyBlock(null);
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            if (error != null)
            {
                GUI.Box(new Rect(16, 16, Screen.width - 32, 60),
                    "Save unavailable   " + error + (dirty ? "   E  Retry" : "   Reload after repair"));
                return;
            }
            if (lesson == null) return;
            string text = lesson.Done ? "DRAFT | Jackpot: Now you know why I kept that toothpick." :
                !lesson.Learned ? "E   Meet Jackpot at the capsule to learn the toothpick staff." :
                !lesson.Ready ? $"DRAFT | Jackpot: Equip the staff (2). Aim at the middle stud and click.   {lesson.Count}/3" :
                fighting ? $"Clear the practice swarm.   {encounter.Remaining} left" : "Return to the range for a swarm.";
            GUI.Box(new Rect(16, 16, Screen.width - 32, 36), text);
            if (lesson.Done || (fighting && arena.Contains(transform.position)) || Camera.main == null) return;
            var goal = lesson.Learned ? stance : coach;
            if (lesson.Learned && Vector3.Distance(transform.position, goal.position) < 2) return;
            Vector3 p = Camera.main.WorldToScreenPoint(goal.position);
            float x = p.z < 0 ? Screen.width * .5f : p.x;
            float y = p.z < 0 ? Screen.height * .5f : Screen.height - p.y;
            GUI.Box(new Rect(Mathf.Clamp(x - 80, 0, Screen.width - 160), Mathf.Clamp(y, 58, Screen.height - 32), 160, 32),
                (p.z < 0 ? "Turn   " : "") + (lesson.Learned ? "Staff" : "Jackpot") +
                $"   {Vector3.Distance(goal.position, transform.position):0.0} U");
        }
    }
}
