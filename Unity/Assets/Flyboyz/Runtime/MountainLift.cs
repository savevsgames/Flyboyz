using System;
using Flyboyz.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using V = System.Numerics.Vector3;

namespace Flyboyz.Runtime
{
    [DisallowMultipleComponent, RequireComponent(typeof(FlightController))]
    public sealed class MountainLift : MonoBehaviour
    {
        [SerializeField] private Transform room;
        private FlightController pilot;
        private PilotWeaponry gear;
        private Targetable target;
        private FlyPaperLine line;
        private Transform root, torso, head;
        private readonly Transform[] loads = new Transform[2];
        private readonly Transform[] legs = new Transform[6];
        private const int Pieces = 32;
        private readonly Transform[] coils = new Transform[Pieces * LegWrap.Laps];
        private double clock;
        private GUIStyle label;
        public LiftMission Mission { get; private set; }
        public bool Attached => line && !line.Loaded;
        public event Action Escaped;
        public void Configure(Transform shell) => room = shell;
        private static V Point(Vector3 p) => new V(p.x,p.y,p.z);
        private static Vector3 World(V p) => new Vector3(p.X,p.Y,p.Z);

        private void Start()
        {
            pilot = GetComponent<FlightController>();
            Mission = new LiftMission(id => Point(room.Find("socket." + id).position));
            if (!TryGetComponent(out gear)) gear = gameObject.AddComponent<PilotWeaponry>();
            var story = StoryPlayer.Active;
            gear.Bind(story?.Ledger ?? new CampaignProgress(), null);
            // The reel is mandatory. Repair missing prerequisites if its lesson row moved.
            bool changed = gear.Teach(Weapon.Staff);
            changed |= gear.Teach(Weapon.Pebble);
            changed |= gear.Teach(Weapon.Reel);
            if (changed) story?.Save();
            if (story != null)
                GetComponent<SparringDefense>().BindHealth(story.Ledger, () =>
                {
                    story.Stats.Retry();
                    pilot.RequestSpawn(World(Mission.Entry));
                });
            root = new GameObject("Stiltz at the lift").transform;
            root.SetParent(room, false);
            root.position = World(Mission.Centre);
            torso = Part("Thorax", new Vector3(20,3,4), new Color(.48f,.31f,.11f));
            head = Part("Head", new Vector3(4,4,4), new Color(.65f,.42f,.12f));
            for (int i = 0; i < 2; i++)
            {
                var eye = Part("Eye", Vector3.one, Color.red);
                eye.SetParent(head,false);
                eye.localScale = Vector3.one*.26f;
                eye.localPosition = new Vector3(.4f,.24f,i == 0 ? .42f : -.42f);
            }
            for (int i = 0; i < legs.Length; i++)
                legs[i] = Part("Leg " + i, Vector3.one, new Color(.7f,.46f,.2f));
            for (int i = 0; i < coils.Length; i++)
            {
                float angle = 2*Mathf.PI*i/Pieces;
                var strip = Part("Fly paper", new Vector3(.18f,.35f,2.25f), Color.cyan);
                strip.localPosition = new Vector3(11*Mathf.Cos(angle),4+i*.04f,11*Mathf.Sin(angle));
                strip.localRotation = Quaternion.Euler(0,-angle*Mathf.Rad2Deg,0);
                coils[i] = strip;
            }
            for (int i = 0; i < loads.Length; ++i) loads[i] = Delivery(i);
            target = Part("Catch",Vector3.one*1.2f,Color.yellow).gameObject.AddComponent<Targetable>();
            target.Impact += Hit;
            pilot.PoseReset += ResetLift;
            ResetLift();
        }

        private Transform Delivery(int index)
        {
            var group = new GameObject("Flask team " + index).transform;
            group.SetParent(room, false);
            Part("Flask", new Vector3(2,2,2), new Color(.14f,.93f,.58f), group);
            Part("Stopper", Vector3.one, Color.yellow, group).localPosition = Vector3.up;
            for (int i = 0; i < 4; ++i)
            {
                var corner = new Vector3(i < 2 ? -1 : 1, 0, i%2 == 0 ? -1 : 1);
                Part("Sling", new Vector3(.09f,1.5f,.09f), Color.white, group).localPosition =
                    corner + Vector3.up*1.5f;
                var fly = new GameObject("Carrier " + i).transform;
                fly.SetParent(group,false);
                BanditoEncounter.FruitFly(fly);
                fly.localPosition = corner + Vector3.up*2.3f;
                fly.localRotation = Quaternion.Euler(0,90,0);
            }
            return group;
        }

        private Transform Part(string id, Vector3 size, Color color, Transform parent = null)
        {
            var obj = FlightPrimitive.Make(PrimitiveType.Cube, color);
            obj.name = id;
            obj.GetComponent<Collider>().enabled = false;
            obj.transform.SetParent(parent ? parent : root,false);
            obj.transform.localScale = size;
            return obj.transform;
        }

        internal bool Accepts(Targetable contact) => isActiveAndEnabled && target == contact &&
            Mission.Stage == LiftStage.Orbit;
        internal void Attach(FlyPaperLine paper) => line = paper;
        public void Read(InputActionMap gameplay) => gear?.Read(gameplay);
        private void Release()
        {
            if (Attached) line.Release();
            line = null;
        }

        private void ResetLift()
        {
            Release();
            Mission.Reset(StoryPlayer.Active?.Ledger);
            clock = pilot.EnemyTime;
            gear.Select(Weapon.Reel);
            Pose();
        }

        private void OnDestroy()
        {
            if (pilot) pilot.PoseReset -= ResetLift;
            if (target) target.Impact -= Hit;
            Release();
            if (root) Destroy(root.gameObject);
            foreach (var team in loads) if (team) Destroy(team.gameObject);
        }

        private void Hit(StrikeKind kind, Vector3 direction, int bonus, float distance)
        {
            bool standing = Mission.Health > 0;
            Mission.Hit((kind == StrikeKind.Kick ? 2 : 1) + bonus, target.LastWeight);
            if (standing && Mission.Health == 0 && StoryPlayer.Active != null)
            {
                var story = StoryPlayer.Active;
                story.Stats.BossBeaten();
                if (story.Ledger.MarkOnce(LiftMission.Stiltz)) story.Save();
            }
            Pose();
        }

        private void LateUpdate()
        {
            double now = pilot.EnemyTime;
            var here = Point(transform.position);
            if (Attached && Mission.Radius(here) > LiftMission.SoftEdge) Release();
            bool finished = Mission.Stage == LiftStage.Complete;
            Mission.Step(here, Attached, Math.Max(0, now-clock));
            clock = now;
            if (Mission.Stage != LiftStage.Orbit) Release();
            Pose();
            if (!finished && Mission.Stage == LiftStage.Complete)
            {
                Escaped?.Invoke();
                StoryPlayer.Active?.Finish(StoryChapter.Lift);
            }
        }

        private void Pose()
        {
            for (int i = 0; i < loads.Length; ++i)
            {
                var at = Mission.Shipment(i == 1);
                loads[i].position = World(at) + Vector3.up * (.25f*Mathf.Sin((float)clock*3+i));
                loads[i].gameObject.SetActive(at.X < Mission.Centre.X + 64);
            }
            root.position = World(Mission.Centre) + Vector3.left * (65 * Mission.Departure);
            root.localRotation = Quaternion.Euler(0,180 * Mission.Rise,0);
            root.gameObject.SetActive(Mission.Departure < 1);
            var stage = Mission.Stage;
            float fall = stage switch
            {
                LiftStage.Orbit or LiftStage.Clear => 0,
                LiftStage.Falling => 1 - (float)(Mission.Left/LiftMission.DropSeconds),
                _ => 1 - Mission.Rise
            };
            torso.localPosition = Vector3.Lerp(Vector3.up*22,new Vector3(1.5f,3,0),fall);
            head.localPosition = Vector3.Lerp(new Vector3(11,22,0),World(Mission.Head-Mission.Centre),fall);
            for (int i = 0; i < legs.Length; i++)
            {
                var foot = World(Mission.Feet[i] - Mission.Centre);
                float stride = (i%2 == 0 ? 1 : -1)*Mathf.Sin((float)clock*3)*(1-fall);
                var hip = torso.localPosition + new Vector3(foot.x*1.2f,0,foot.z*.2f);
                foot += new Vector3(0,Mathf.Max(0,stride)*.45f,stride*.6f);
                var leg = legs[i];
                leg.localPosition = (foot+hip)*.5f;
                leg.localRotation = Quaternion.FromToRotation(Vector3.up,hip-foot);
                leg.localScale = new Vector3(.7f,(hip-foot).magnitude,.7f);
            }
            for (int i=0; i<coils.Length; i++)
                coils[i].gameObject.SetActive(Mission.Health > 0 && fall < .75f && i < Pieces*Mission.Turns);
            target.transform.position = World(stage == LiftStage.Down ? Mission.Head + V.UnitX*2 :
                Attached ? Mission.Centre + V.UnitY*8 : Mission.Hook);
            target.gameObject.SetActive(stage == LiftStage.Orbit || stage == LiftStage.Down);
        }

        private string Objective()
        {
            var p = Point(transform.position);
            switch (Mission.Stage)
            {
                case LiftStage.Orbit:
                    if (!Attached) return "4   Reel    •    Approach the yellow catch and click within 18 U";
                    string hint = Mission.OnCourse(p) ? "Right click to lock, then strafe" : "Return to radius 16–30 and height 4–16";
                    return $"{hint}    •    {Mission.LapsLeft} laps left    •    Radius {Mission.Radius(p):0}    Height {p.Y:0}";
                case LiftStage.Clear: return "Line free! Fly to the east stud before he falls.";
                case LiftStage.Falling: return "Stay east. Stiltz is falling!";
                case LiftStage.Down: return $"1   Fists    •    Close on the yellow catch. Heavy damage ×2    •    {Mission.Health} HP    {Mission.Left:0.0} s";
                case LiftStage.Lane: return "Stiltz down! Follow the east lane around him.";
                case LiftStage.Exit: return "DRAFT | The fruit flies have both flasks! Head for the farms!";
                default: return "DRAFT | The shipment is gone. R   Replay";
            }
        }

        private void OnGUI()
        {
            var cam = Camera.main;
            if (Mission == null || !cam || Time.timeScale < .5f) return;
            label ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            label.fontSize = Mathf.Clamp(Screen.width / 80,12,25);
            GUI.Box(new Rect(Screen.width*.08f,10,Screen.width*.84f,label.fontSize*3.5f),
                "R2    MOUNTAIN LIFT    /    " + gear.Selected + "    /    R   Retry\n" + Objective(), label);
            if (Attached || Mission.Stage == LiftStage.Complete || Mission.Stage == LiftStage.Falling) return;
            Vector3 at = Mission.Stage == LiftStage.Down ? target.transform.position : World(Mission.Goal);
            var mark = cam.WorldToScreenPoint(at);
            float x = mark.z < 0 ? (mark.x > Screen.width*.5f ? 0 : Screen.width) : mark.x;
            float y = mark.z < 0 ? Screen.height*.5f : Screen.height - mark.y;
            GUI.Box(new Rect(Mathf.Clamp(x-56,4,Screen.width-116),Mathf.Clamp(y-20,85,Screen.height-56),112,42),
                (mark.z < 0 ? "Turn " : "+ ") + Vector3.Distance(transform.position,at).ToString("0.0"),label);
        }
    }
}
