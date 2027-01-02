using System;
using Flyboyz.Core;
using UnityEngine;
using V = System.Numerics.Vector3;

namespace Flyboyz.Runtime
{
    [DefaultExecutionOrder(1200), DisallowMultipleComponent, RequireComponent(typeof(FlightController), typeof(SparringDefense))]
    public sealed class MantisEncounter : MonoBehaviour
    {
        [SerializeField] private Transform duel;
        private FlightController pilot;
        private SparringDefense defense;
        private Targetable boss;
        private Renderer eye;
        private Transform left, right;
        private MaterialPropertyBlock tint;
        private static readonly Color Shell = new Color(.18f,.6f,.22f);
        private static readonly Color Amber = new Color(1,.57f,.04f);
        private static readonly Color Signal = new Color(1,.08f,.02f);
        public MantisDuel Fight { get; private set; }
        public event Action Retreated;
        public float Rate => pilot.Clock.EnemyRate;
        public void Configure(Transform room) => duel = room;
        private static V Point(Vector3 p) => new V(p.x,p.y,p.z);
        private static Vector3 World(V p) => new Vector3(p.X,p.Y,p.Z);
        public float Distance => Vector3.Distance(transform.position, boss.transform.position);

        private void Start()
        {
            pilot = GetComponent<FlightController>();
            defense = GetComponent<SparringDefense>();
            Fight = new MantisDuel(id => Point(duel.Find("socket." + id).position));
            var body = new GameObject("Evil Mantis");
            body.transform.SetParent(duel, false);
            boss = body.AddComponent<Targetable>();
            body.AddComponent<SphereCollider>().radius = .85f;
            var art = Resources.Load<GameObject>("EvilMantis");
            if (art) Dress(Instantiate(art, body.transform, false).GetComponent<IMantisBody>());
            else PlainShapes(body.transform); // before Flyboyz > Import Evil Mantis has run
            boss.Hit += Contact;
            pilot.PoseReset += ResetDuel;
            ResetDuel();
        }

        private void Dress(IMantisBody look)
        {
            eye = look.RightEye;
            look.Show(this);
        }

        private void PlainShapes(Transform body)
        {
            Part("Thorax", body, new Vector3(0,-.56f,0), new Vector3(.65f,1.6f,.6f), Shell);
            Part("Head", body, new Vector3(0,.35f,.06f), new Vector3(1.17f,.64f,.66f), Shell);
            foreach (int side in new[] {-1, 1})
            {
                var lens = Part("Eye", body, new Vector3(.48f*side,.48f,.25f), Vector3.one*.43f, Amber);
                if (side > 0) eye = lens;
                var whisker = Part("Antenna", body, new Vector3(.29f*side,.89f,0),
                    new Vector3(.045f,.74f,.045f), Color.black, true);
                whisker.transform.localRotation = Quaternion.Euler(0,0,-18*side);
                var arm = new GameObject("Scythe").transform;
                arm.SetParent(body, false);
                arm.localPosition = new Vector3(side*.48f,-.2f,0);
                Part("Forearm", arm, new Vector3(0,0,.48f), new Vector3(.16f,.22f,1), Shell, true);
                Part("Blade", arm, new Vector3(-.16f*side,.07f,.93f), new Vector3(.45f,.16f,.15f),
                    Color.white, true);
                if (side < 0) left = arm;
                else right = arm;
            }
        }

        private Renderer Part(string name, Transform parent, Vector3 at, Vector3 size, Color color, bool box = false)
        {
            var p = FlightPrimitive.Make(box ? PrimitiveType.Cube : PrimitiveType.Sphere);
            p.name = name;
            p.GetComponent<Collider>().enabled = false;
            p.transform.SetParent(parent, false);
            p.transform.localPosition = at;
            p.transform.localScale = size;
            var renderer = p.GetComponent<Renderer>();
            Paint(renderer, color);
            return renderer;
        }

        private void Paint(Renderer part, Color color)
        {
            tint ??= new MaterialPropertyBlock();
            tint.SetColor("_BaseColor", color);
            tint.SetColor("_Color", color);
            part.SetPropertyBlock(tint);
        }

        private void OnDestroy()
        {
            if (pilot != null) pilot.PoseReset -= ResetDuel;
            if (boss != null) Destroy(boss.gameObject);
        }

        private void ResetDuel()
        {
            Fight.Reset();
            boss.gameObject.SetActive(true);
            boss.enabled = true;
            RenderPose();
        }

        private void Contact(StrikeKind kind)
        {
            Fight.Strike(boss.LastWeight, boss.LastZone, Distance);
            RenderPose();
        }

        public void Read(TargetLock targeting)
        {
            if (Fight == null || Fight.Done) return;
            var guard = targeting.Current == boss ? defense.Guard : GuardState.None;
            bool clear = !Physics.Linecast(transform.position, boss.transform.position, 1 << 6, QueryTriggerInteraction.Ignore);
            Fight.Tick(Time.deltaTime * pilot.Clock.EnemyRate, Distance, clear, guard, pilot.IsEvading);
            RenderPose();
            if (Fight.Phase == MantisPhase.Won) Retreated?.Invoke();
        }

        private void RenderPose()
        {
            var root = boss.transform;
            root.position = World(Fight.Position);
            Vector3 facing = Fight.EyeDark && Fight.Progress >= .35f ? Vector3.right : transform.position - root.position;
            if (facing.sqrMagnitude > .001f) root.rotation = Quaternion.LookRotation(facing);
            bool warning = Fight.Beat == MantisBeat.Windup;
            bool opening = Fight.Beat == MantisBeat.Opening;
            bool second = opening && Fight.Phase == MantisPhase.Reach;
            bool redirect = opening && Fight.Phase == MantisPhase.Redirect;
            float reach = Fight.Phase == MantisPhase.Reach ? MantisDuel.LongArm : MantisDuel.Inside;
            float jab = warning ? Mathf.Pow(Fight.Progress, 6) : 0;
            if (left) // the plain shapes
            {
                left.localScale = new Vector3(1,1,Mathf.Lerp(1, reach, jab));
                left.localRotation = Quaternion.Euler(redirect ? -105 : warning ? -45*(1-jab) : 16,0,0);
                right.localScale = new Vector3(1,1, second ? Mathf.Lerp(1,reach,Mathf.Pow(Fight.Progress,6)) :
                    Fight.Beat == MantisBeat.Counter ? Mathf.Lerp(2,1,Fight.Progress) : 1);
                right.localRotation = Quaternion.Euler(redirect ? 75 : second ? -50*(1-Fight.Progress) : -22,0,0);
            }
            Paint(eye, Fight.EyeDark ? Color.black : redirect ? Color.white : warning ? Signal : Amber);
            boss.enabled = !Fight.Done;
            if (Fight.Phase == MantisPhase.Won) boss.gameObject.SetActive(false);
        }

        private string Cue()
        {
            if (Fight.Phase == MantisPhase.Lost) return "Out of the fight. R to retry.";
            if (Fight.Phase == MantisPhase.Won) return "You took his eye. Mantis escaped through the rocks. R to replay.";
            if (Fight.EyeDark) return "One eye goes dark. Mantis retreats.";
            if (Fight.Beat == MantisBeat.Counter) return "Countered! Wait for an opening.";
            if (Fight.Beat == MantisBeat.Moving) return "He’s falling back. Follow him!";
            if (Fight.Beat == MantisBeat.Rest) return "Let him reset.";
            if (Fight.Beat == MantisBeat.Opening)
                return Fight.Phase == MantisPhase.Redirect
                    ? "Redirect! Close to 2 U. Hold Left Ctrl, aim HIGH, hold left click then release."
                    : Fight.Phase == MantisPhase.Reach ? "Get inside and hit before his second swing!"
                    : "Guard open! Close to 2 U and left click.";
            if (Fight.Phase == MantisPhase.Reach) return "Keep 10–12 U away until the first swing. Then rush in.";
            if (Fight.Phase == MantisPhase.Redirect) return "Close to 2 U. While locked, tap right click in the last 0.25 real seconds to redirect.";
            return "Right click to lock. Bait a swing at 5–7 U. Wait for his guard to open.";
        }

        // Frame the passage between the rocks from its far side while he retreats.
        // Only the connected finale supplies a burning club. Leave the trial camera alone.
        public Transform BurningClub { get; set; }
        private void LateUpdate()
        {
            if (!BurningClub || Fight == null || !Fight.EyeDark || !Camera.main) return;
            Vector3 gate = duel.Find("socket.flight.5").position;
            Vector3 origin = duel.Find("socket.retreat").position;
            Vector3 eyePoint = gate + (gate-origin).normalized*9 + Vector3.up*.4f;
            Vector3 retreat = (World(Fight.Position)-eyePoint).normalized;
            Vector3 flame = (BurningClub.position-eyePoint).normalized;
            float blend = Fight.Done ? .62f : Mathf.Lerp(.18f,.62f,Fight.Progress);
            Camera.main.transform.SetPositionAndRotation(eyePoint,
                Quaternion.LookRotation(Vector3.Slerp(retreat,flame,blend)));
        }

        private GUIStyle label;
        private void OnGUI()
        {
            if (Fight == null || !boss) return;
            label ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            label.fontSize = Mathf.Clamp(Screen.width / 73, 13, 26);
            var view = Camera.main;
            if (view != null && !Fight.Done)
            {
                Vector3 uv = view.WorldToViewportPoint(boss.transform.position);
                if (uv.z < 0 || uv.x < .06f || uv.x > .94f || uv.y < .1f || uv.y > .9f || Distance > 12)
                {
                    float x = uv.z < 0 ? (uv.x > .5f ? 0 : Screen.width) : uv.x*Screen.width;
                    float y = uv.z < 0 ? Screen.height*.5f : (1-uv.y)*Screen.height;
                    HudPanel.Marker(new Rect(Mathf.Clamp(x-55,0,Screen.width-110),
                        Mathf.Clamp(y+20,145,Screen.height-45),110,42),"Mantis",label);
                }
            }
            string time = Fight.Beat == MantisBeat.Windup || Fight.Beat == MantisBeat.Opening ?
                $"   {Fight.Left / pilot.Clock.EnemyRate:0.00} s" : "";
            string header = Fight.Done ? "EVIL MANTIS" :
                $"EVIL MANTIS    {Fight.Phase}     {Distance:0.0} U    Lives {Fight.Lives}    {Fight.Beat}{time}";
            HudPanel.Instructions(header + "\n" + Cue());
        }
    }
}
