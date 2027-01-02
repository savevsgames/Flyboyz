using Flyboyz.Core;
using Flyboyz.Presentation.Menu;
using Flyboyz.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;
using V = System.Numerics.Vector3;

namespace Flyboyz.Presentation.Flight
{
    [DisallowMultipleComponent, RequireComponent(typeof(FlightController))]
    public sealed class CurtainRailSpy : MonoBehaviour
    {
        [SerializeField] private Transform dad;
        private FlightController pilot;
        private FlightInputDriver driver;
        private GameMenu menu;
        private readonly RailSpy memory = new RailSpy();
        public int Heard => memory.Heard;
        public int Retries => memory.Retries;
        private readonly Transform[] heads = new Transform[2];
        private Transform home;
        private float reassurance;
        private bool resetting;
        public static Vector3 Spawn => World(RailSpy.Start);
        public void Configure(Transform father) => dad = father;
        private static Vector3 World(V p) => new Vector3(p.X, p.Y, p.Z);

        private void Start()
        {
            pilot = GetComponent<FlightController>();
            driver = GetComponent<FlightInputDriver>();
            menu = driver.GetComponent<GameMenu>();
            pilot.PoseReset += Restart;
            BuildStudy();
            Restart();
        }

        private void OnDestroy()
        {
            if (pilot != null) pilot.PoseReset -= Restart;
            if (home != null) Destroy(home.gameObject);
        }

        private void Restart()
        {
            resetting = false;
            if (StoryPlayer.Active != null && memory.Done) return;
            memory.Reset();
            dad.position = Spawn + Vector3.left * 1.5f;
        }

        private bool Covered(int i) => Physics.Linecast(World(RailSpy.Eyes(i)), transform.position,
            1 << 6, QueryTriggerInteraction.Ignore);

        private void Update()
        {
            if (!memory.Done || StoryPlayer.Active == null || !driver || driver.Paused || (menu && menu.IsOpen)) return;
            if (Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame)
                StoryPlayer.Active.Finish(StoryChapter.Safehouse);
        }

        private void FixedUpdate()
        {
            if (resetting || !driver || driver.Paused || (menu && menu.IsOpen)) return;
            var p = transform.position;
            float dt = Time.fixedDeltaTime;
            reassurance = Mathf.Max(0, reassurance - dt);
            bool complete = memory.Done;
            if (memory.Tick(new V(p.x, p.y, p.z), pilot.Velocity.magnitude, Covered(0), Covered(1), dt))
            {
                reassurance = 2;
                resetting = true;
                pilot.RequestSpawn(Spawn);
            }
            if (!complete && memory.Done) StoryPlayer.Active?.Remember(memory);
            for (int i = 0; i < heads.Length; i++) heads[i].forward = World(memory.Facing(i));
            // Dad crosses only once the kid has found the next fold.
            Vector3 perch = World(RailSpy.Perch((memory.Heard + 1) / 2));
            dad.position = Vector3.MoveTowards(dad.position, perch + Vector3.left * 1.5f, 15 * dt);
        }

        private void BuildStudy()
        {
            home = new GameObject("Curtain study").transform;
            var pipe = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
            Transform Shape(string label, PrimitiveType mesh, Transform parent, Vector3 at, Vector3 size, Color tint,
                bool solid = false)
            {
                var obj = GameObject.CreatePrimitive(mesh);
                obj.name = label;
                obj.transform.SetParent(parent, false);
                obj.transform.localPosition = at;
                obj.transform.localScale = size;
                if (solid) obj.layer = 6;
                else obj.GetComponent<Collider>().enabled = false;
                var surface = obj.GetComponent<Renderer>();
                if (pipe != null) surface.sharedMaterial = pipe.defaultMaterial;
                var paint = new MaterialPropertyBlock();
                paint.SetColor("_BaseColor", tint);
                paint.SetColor("_Color", tint);
                surface.SetPropertyBlock(paint);
                return obj.transform;
            }

            var brass = new Color(.9f,.52f,.14f);
            var velvet = new Color(.22f,.12f,.34f);
            var ink = new Color(.05f,.06f,.12f);
            var rod = Shape("Brass rod", PrimitiveType.Cylinder, home, Vector3.down * 1.8f,
                new Vector3(1.6f, 22, 1.6f), brass, true);
            rod.localRotation = Quaternion.Euler(0, 0, 90);
            for (int i = 0; i < 3; i++)
            {
                var at = World(RailSpy.Fold(i));
                Shape("Fold", PrimitiveType.Cube, home, at, World(RailSpy.FoldSize), velvet, true);
                Shape("Braid", PrimitiveType.Cube, home, at + new Vector3(0, 2.2f, -.26f),
                    new Vector3(6,.23f,.05f), brass);
                Shape("Drape", PrimitiveType.Cube, home, at + Vector3.down * 35,
                    new Vector3(6,65,.5f), velvet);
            }
            Shape("Wallpaper", PrimitiveType.Cube, home, new Vector3(0,-20,78),
                new Vector3(240,150,1), new Color(.45f,.68f,.65f));
            Shape("Table", PrimitiveType.Cube, home, new Vector3(0,-47,28), new Vector3(95,3,55), brass);
            Shape("Newspaper", PrimitiveType.Cube, home, new Vector3(-14,-45,19), new Vector3(20,.2f,14), Color.white);
            for (int i = 0; i < 2; i++)
            {
                Color cloth = i == 0 ? new Color(.14f,.37f,.65f) : Color.white;
                var eyes = World(RailSpy.Eyes(i));
                var head = heads[i] = new GameObject(i == 0 ? "Reporter" : "Lab worker").transform;
                head.SetParent(home, false);
                head.position = eyes;
                head.forward = World(memory.Facing(i));
                Shape("Shirt", PrimitiveType.Capsule, home, eyes + new Vector3(0,-27,6), new Vector3(24,20,19), cloth);
                Shape("Head", PrimitiveType.Sphere, head, Vector3.back * 8, new Vector3(19,23,18),
                    i == 0 ? new Color(.67f,.35f,.21f) : new Color(.93f,.62f,.42f));
                Shape("Hair", PrimitiveType.Sphere, head, new Vector3(0,7,-9), new Vector3(20,12,19), ink);
                foreach (int side in new[] { -1, 1 })
                    Shape("Eye", PrimitiveType.Sphere, head, new Vector3(side * 3.8f,0,.5f), Vector3.one * 1.9f, ink);
            }
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || !driver || driver.Paused || (menu && menu.IsOpen)) return;
            var style = new GUIStyle(GUI.skin.box) { fontSize = Mathf.Clamp(Screen.height / 43, 14, 24),
                alignment = TextAnchor.MiddleCenter, wordWrap = true };
            string cue = memory.Warning > 0 ? $"Noticed {memory.Warning:P0}   Hide behind a fold!" :
                memory.InCover ? "Hidden" : memory.Looking ? "Looking up" : "Looking away";
            string task = memory.Done ? (StoryPlayer.Active != null ?
                "The lab leak   /   Enter to visit the lab" : "The lab leak   /   R to replay") :
                memory.Listening ? $"Listening   {memory.Progress:P0}" : "Fly to the marked fold and hover quietly";
            GUI.Box(new Rect(18, 16, Screen.width - 36, 58), $"AT HOME   /   {cue}   /   {task}", style);
            string line = memory.Done || memory.Listening ? memory.Line : reassurance > 0 ?
                "DRAFT | DAD   Easy, kid. We can try again." :
                "DRAFT | DAD   Watch their eyes. When they turn away, move to the next fold.";
            GUI.Box(new Rect(18, Screen.height - 100, Screen.width - 36, 80), line, style);
            if (memory.Done || memory.Listening || !Camera.main) return;
            var goal = World(memory.Goal);
            Vector3 point = Camera.main.WorldToScreenPoint(goal);
            GUI.Box(new Rect(Mathf.Clamp(point.x - 65, 12, Screen.width - 142),
                Mathf.Clamp(Screen.height - point.y, 82, Screen.height - 152), 130, 42),
                (point.z < 0 ? "Turn  " : "") + $"{Vector3.Distance(goal, transform.position):0.0} U", style);
        }
    }
}
