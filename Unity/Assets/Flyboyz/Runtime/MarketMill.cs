using System;
using Flyboyz.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using V = System.Numerics.Vector3;

namespace Flyboyz.Runtime
{
    // Story runs resume by the switch. A directly opened preview always starts at the approach.
    [DisallowMultipleComponent, RequireComponent(typeof(FlightController), typeof(SparringDefense))]
    public sealed class MarketMill : MonoBehaviour
    {
        [SerializeField] private Transform room;
        private FlightController pilot;
        private SparringDefense defense;
        private PilotWeaponry gear;
        private Camera view;
        private readonly PracticeEnemy[] guards = new PracticeEnemy[2];
        private readonly Transform[] carts = new Transform[3], cargo = new Transform[5];
        private readonly Vector3[] origins = new Vector3[3];
        private Transform lever, stream;
        private Vector3 leverStart;
        private float rolling;
        private InputAction interact;
        public MillMission Mission { get; private set; }
        public event Action Escaped;

        public void Configure(Transform shell) => room = shell;

        private static V Point(Vector3 v) => new V(v.x,v.y,v.z);
        private static Vector3 World(V v) => new Vector3(v.X,v.Y,v.Z);
        private Transform Part(string id) => room.Find(id) ?? throw new InvalidOperationException("Missing mill part " + id);
        private Transform Mark(string id) => Part("socket." + id);

        private void Start()
        {
            pilot = GetComponent<FlightController>();
            defense = GetComponent<SparringDefense>();
            view = Camera.main;
            lever = Part("switch");
            leverStart = lever.position;
            stream = Part("bypass.flow");
            // Upper west edge of the active chute, visible from Atlas's reveal mark.
            var lip = stream.TransformPoint(new Vector3(-.5f, .44444445f, 0));
            Mission = new MillMission(id => Point(Mark(id).position), Point(lip));

            var progress = StoryPlayer.Active?.Ledger ?? new CampaignProgress();
            gear = gameObject.AddComponent<PilotWeaponry>();
            gear.Bind(progress, null);
            if (StoryPlayer.Active == null)
            {
                gear.Teach(Weapon.Staff);
                gear.Teach(Weapon.Pebble);
                gear.Teach(Weapon.Reel);
            }
            defense.SetArena(new Bounds(room.position, new Vector3(96,56,132)));
            defense.BindHealth(progress, () => { StoryPlayer.Active?.Stats.Retry(); pilot.RequestSpawn(RetryPosition); });
            defense.DetectionEnabled = true;
            defense.Resolved += Resolved;
            for (int i = 0; i < guards.Length; ++i)
            {
                Transform watch = Mark("watch." + i);
                var guard = new GameObject(i == 0 ? "Mill guard" : "Yard guard");
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(guard, gameObject.scene);
                guard.transform.SetPositionAndRotation(watch.position, watch.rotation);
                BanditoEncounter.FruitFly(guard.transform);
                var enemy = guard.AddComponent<PracticeEnemy>();
                enemy.Lookout = false;
                enemy.ReelWeight = MillMission.GuardWeight(i);
                enemy.Configure(pilot, watch.position);
                guards[i] = enemy;
            }
            MakeLine();
            pilot.PoseReset += ResetMill;
            ResetMill();
            if (Saved) pilot.RequestSpawn(RetryPosition);
        }

        private void MakeLine()
        {
            for (int i = 0; i < carts.Length; ++i)
            {
                var rig = new GameObject("Cart axle " + i).transform;
                rig.SetParent(room, false);
                rig.position = Part("trolley." + i).position;
                foreach (string id in new[] { "trolley." + i, "load." + i, "wheel." + i + ".0", "wheel." + i + ".1" })
                    Part(id).SetParent(rig, true);
                carts[i] = rig;
                origins[i] = rig.position;
            }
            // The second stream runs throughout, including while the primary carts stop.
            for (int i = 0; i < cargo.Length; ++i)
            {
                var grain = FlightPrimitive.Make(PrimitiveType.Cube);
                grain.name = "Bypass load " + i;
                grain.GetComponent<Collider>().enabled = false;
                grain.transform.SetParent(room, false);
                grain.transform.localScale = new Vector3(2,1,1.5f);
                grain.GetComponent<Renderer>().sharedMaterial = Part("handle").GetComponent<Renderer>().sharedMaterial;
                cargo[i] = grain.transform;
            }
        }

        private bool Saved => StoryPlayer.Active?.Ledger.HasSeen(MillMission.StopFact) == true;
        public Vector3 RetryPosition => World(Saved ? Mission.Switch : Mission.Start);

        private void ResetMill()
        {
            Mission.Reset(Saved);
            rolling = 0;
            MoveLine();
        }

        private void OnDestroy()
        {
            if (pilot != null) pilot.PoseReset -= ResetMill;
            if (defense != null) defense.Resolved -= Resolved;
        }

        private void Resolved(Targetable target, AttackOutcome outcome)
        {
            if (outcome == AttackOutcome.Hit) Mission.Hit();
        }

        // Called only on live control frames, before the driver's strike and guard reads.
        public void Read(InputActionMap map)
        {
            if (!isActiveAndEnabled || Mission == null || Mission.Complete) return;
            gear.Read(map);
            interact ??= map.FindAction("Interact", true);
            Vector3 at = transform.position;
            bool aim = Mission.Step == MillStep.Reveal || Mission.Step == MillStep.Aim;
            var mark = World(aim ? Mission.Bypass : Mission.Switch);
            const int world = 1 << 6;
            bool clear = !Physics.Linecast(at, mark, world, QueryTriggerInteraction.Ignore) &&
                (!aim || !Physics.Linecast(view.transform.position, mark, world, QueryTriggerInteraction.Ignore));
            Mission.Tick(Point(at), Time.deltaTime, interact.WasPressedThisFrame(), clear,
                Point(view.transform.position), Point(view.transform.forward));
            if (Mission.Stopped && StoryPlayer.Active?.Ledger.MarkOnce(MillMission.StopFact) == true) StoryPlayer.Active.Save();
            // The powered switch alerts the mill guard even after a silent approach.
            // Shared Detection still supplies a warning before the first attack.
            if (Mission.Step == MillStep.Hold && !guards[0].IsKnockedOut) guards[0].Awareness.Struck();
            if (Mission.Complete)
            {
                defense.Suspend();
                Escaped?.Invoke();
                StoryPlayer.Active?.Finish(StoryChapter.Mill);
            }
        }

        private void FixedUpdate()
        {
            if (Mission == null) return;
            if (!Mission.Stopped) rolling += Time.fixedDeltaTime;
            MoveLine();
        }

        private void MoveLine()
        {
            lever.position = leverStart + Vector3.down * (.45f * Mission.Diverted);
            for (int i = 0; i < carts.Length; i++)
            {
                // Local offsets from the authored coordinates. The middle cart moves
                // onto the siding as the lever sinks, leaving the loaded lane clear.
                carts[i].position = origins[i] + new Vector3(i == 1 ? 12 * Mission.Diverted : 0,
                    0, Mathf.Sin(rolling * 2 + i) * 1.4f);
            }
            for (int i = 0; i < cargo.Length; i++)
                cargo[i].position = stream.position + new Vector3((i % 3 - 1) * 2.5f,
                    9 - Mathf.Repeat(Time.time * 10 + i * 3.6f, 18), -.85f);
        }

        private GUIStyle label;
        private void OnGUI()
        {
            if (Mission == null || !view || Time.timeScale < .5f) return;
            label ??= new GUIStyle(GUI.skin.box) { fontSize = 22, alignment = TextAnchor.MiddleCenter };
            var matrix = GUI.matrix;
            float scale = Mathf.Min(Screen.width / 1600f, Screen.height / 900f);
            if (scale <= 0) return;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            float width = Screen.width / scale, height = Screen.height / scale;
            GUI.Box(new Rect((width - 940) / 2, 12, 940, 76),
                $"R1   MARKET MILL    /    {Mission.Objective}\n{Mission.Line}", label);
            var hint = Mission.SawBypass ? "SECOND CHUTE ACTIVE" : "Check the supply line";
            if (guards[0].IsSnared || guards[1].IsSnared)
                hint = "Aim at a wall and click again to hook the line";
            else if (gear.Selected == Weapon.Reel && !Mission.Complete)
                hint = Mission.SawBypass ? "The yard guard can tow you" : "Snare the mill guard to drag him down";
            GUI.Box(new Rect((width - 880) / 2, height - 84, 880, 66),
                $"1 Fists    2 Staff    3 Pebble    4 Reel       •       {gear.Selected}       •       R Retry\n" +
                $"Diversion {Mission.Diverted:P0}       •       {hint}", label);
            if (!Mission.Complete)
            {
                bool yard = Mission.Step == MillStep.Yard;
                Pin(Mission.Goal, yard ? "Rush" : Mission.Step.ToString(), yard ? Color.red : Color.yellow, width, height);
                if (yard) Pin(Mission.Cover, "Cover", Color.cyan, width, height);
            }
            GUI.matrix = matrix;
        }

        private void Pin(V point, string text, Color tint, float width, float height)
        {
            var p = World(point);
            var uv = view.WorldToViewportPoint(p);
            float x = uv.z <= 0 ? (uv.x > .5f ? 0 : width) : uv.x * width;
            float y = uv.z <= 0 ? height / 2 : (1 - uv.y) * height;
            Color prior = GUI.contentColor;
            GUI.contentColor = tint;
            GUI.Box(new Rect(Mathf.Clamp(x - 84, 8, width - 176), Mathf.Clamp(y + 28, 98, height - 132), 168, 40),
                $"{text}   {Vector3.Distance(transform.position, p):0} U", label);
            GUI.contentColor = prior;
        }
    }
}
