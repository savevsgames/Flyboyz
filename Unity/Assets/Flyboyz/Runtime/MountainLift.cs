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
            gear = gameObject.AddComponent<PilotWeaponry>();
            gear.Bind(new CampaignProgress(), null);
            gear.Teach(Weapon.Staff);
            gear.Teach(Weapon.Pebble);
            gear.Teach(Weapon.Reel);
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
            target = Part("Catch",Vector3.one*1.2f,Color.yellow).gameObject.AddComponent<Targetable>();
            target.Impact += Hit;
            pilot.PoseReset += ResetLift;
            ResetLift();
        }

        private Transform Part(string id, Vector3 size, Color color)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = id;
            obj.GetComponent<Collider>().enabled = false;
            obj.transform.SetParent(root,false);
            obj.transform.localScale = size;
            var renderer = obj.GetComponent<Renderer>();
            renderer.sharedMaterial = room.Find("platform").GetComponent<Renderer>().sharedMaterial;
            var paint = new MaterialPropertyBlock();
            paint.SetColor("_BaseColor",color);
            paint.SetColor("_Color",color);
            renderer.SetPropertyBlock(paint);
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
            Mission.Reset();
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
        }

        private void Hit(StrikeKind kind, Vector3 direction, int bonus, float distance)
        {
            Mission.Hit((kind == StrikeKind.Kick ? 2 : 1) + bonus, target.LastWeight);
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
            if (!finished && Mission.Stage == LiftStage.Complete) Escaped?.Invoke();
        }

        private void Pose()
        {
            var stage = Mission.Stage;
            float fall = stage switch
            {
                LiftStage.Orbit or LiftStage.Clear => 0,
                LiftStage.Falling => 1 - (float)(Mission.Left/LiftMission.DropSeconds),
                _ => 1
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
                coils[i].gameObject.SetActive(fall < .75f && i < Pieces*Mission.Turns);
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
                case LiftStage.Exit: return "DRAFT | The second carrier got away. Head for the farms!";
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
