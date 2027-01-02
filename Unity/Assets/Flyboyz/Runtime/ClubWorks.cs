using System;
using Flyboyz.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using V = System.Numerics.Vector3;

namespace Flyboyz.Runtime
{
    // The standalone survey gets an isolated kit. Story keeps its existing loadout.
    [DisallowMultipleComponent, RequireComponent(typeof(FlightController))]
    public sealed class ClubWorks : MonoBehaviour
    {
        [SerializeField] private Transform ranks, duel;
        private readonly Targetable[] valves = new Targetable[2];
        private FlightController pilot;
        private Camera view;
        private PilotWeaponry gear;
        private Transform fire;
        private const float FlashSeconds = .26f;
        private float flashStart;
        private Material amber, red;
        private Transform[] bursts;
        public ClubEscape Mission { get; private set; }
        public event Action Escaped;
        private static V Point(Vector3 p) => new V(p.x,p.y,p.z);
        private static Vector3 World(V p) => new Vector3(p.X,p.Y,p.Z);

        public void Configure(Transform works, Transform lookout)
        {
            ranks = works;
            duel = lookout;
        }

        private void Start()
        {
            pilot = GetComponent<FlightController>();
            view = Camera.main;
            Mission = new ClubEscape(id => Point(ranks.Find(id).position), id => Point(duel.Find(id).position));
            if (!TryGetComponent(out gear)) gear = gameObject.AddComponent<PilotWeaponry>();
            gear.Bind(StoryPlayer.Active?.Ledger ?? new CampaignProgress(), null);
            if (StoryPlayer.Active == null)
            {
                gear.Teach(Weapon.Staff);
                gear.Teach(Weapon.Pebble);
            }
            gear.Select(Weapon.Pebble);
            red = ranks.Find("band.0").GetComponent<Renderer>().sharedMaterial;
            amber = ranks.Find("run.0").GetComponent<Renderer>().sharedMaterial;
            fire = ranks.Find("glow");
            for (int i = 0; i < valves.Length; ++i)
            {
                int slot = i;
                var seal = Orb("Tank seal " + i, World(Mission.Valve(i)), red);
                seal.localScale = Vector3.one * 1.5f;
                valves[i] = seal.gameObject.AddComponent<Targetable>();
                valves[i].Hit += kind => Strike(slot, kind);
            }
            pilot.PoseReset += Restart;
            Refresh();
        }

        private Transform Orb(string label, Vector3 position, Material material)
        {
            var orb = FlightPrimitive.Make(PrimitiveType.Sphere);
            orb.GetComponent<Collider>().enabled = false;
            orb.name = label;
            orb.transform.SetParent(ranks, false);
            orb.transform.position = position;
            orb.GetComponent<Renderer>().sharedMaterial = material;
            return orb.transform;
        }

        private void Strike(int slot, StrikeKind kind)
        {
            var seal = valves[slot];
            if (!Mission.Hit(slot, kind, seal.LastWeight, Point(transform.position))) return;
            if (Mission.Integrity(slot) == 0) seal.gameObject.SetActive(false);
            else seal.GetComponent<Renderer>().sharedMaterial = amber;
            if (Mission.Step != ClubStep.Escape) return;
            bursts = new Transform[Mission.Chain.Count];
            for (int i = 0; i < bursts.Length; ++i)
            {
                var burst = Mission.Chain[i];
                bursts[i] = Orb("Burst " + burst.Part, World(burst.Center), i % 2 == 0 ? amber : red);
                bursts[i].gameObject.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (pilot != null) pilot.PoseReset -= Restart;
        }

        private void Restart()
        {
            Mission.Reset();
            if (Mission.Step == ClubStep.Tanks)
            {
                if (bursts != null)
                    foreach (var orb in bursts) Destroy(orb.gameObject);
                bursts = null;
                foreach (var valve in valves)
                {
                    valve.gameObject.SetActive(true);
                    valve.GetComponent<Renderer>().sharedMaterial = red;
                }
            }
            Refresh();
        }

        public static void SetProductionLine(Transform factory, bool intact)
        {
            factory.Find("glow").gameObject.SetActive(!intact);
            for (int i = 0; i < 2; ++i)
                foreach (string part in new[] { "tank.", "band.", "header." })
                    factory.Find(part + i).gameObject.SetActive(intact);
            for (int i = 0; i < 4; ++i)
                foreach (string part in new[] { "run.", "straw.", "gum.", "cup.", "crate." })
                    factory.Find(part + i).gameObject.SetActive(intact);
        }

        private void Show(string id, bool value)
        {
            var part = ranks.Find(id).gameObject;
            if (part.activeSelf != value) part.SetActive(value);
        }

        private void Refresh()
        {
            bool burning = Mission.Time >= ClubEscape.Flashover;
            fire.gameObject.SetActive(burning);
            if (bursts == null)
            {
                // A replay after reaching the lookout rebuilds the production line.
                SetProductionLine(ranks, true);
                return;
            }

            for (int i = 0; i < bursts.Length; ++i)
            {
                ClubBurst burst = Mission.Chain[i];
                float size = burst.Size(Mission.Time);
                bool active = size > 0;
                Transform pulse = bursts[i];
                // Keep destroyed props gone. Never freeze the view inside a blast sphere.
                bool drawBurst = active && !Mission.Failed;
                if (pulse.gameObject.activeSelf != drawBurst) pulse.gameObject.SetActive(drawBurst);
                if (active) pulse.localScale = Vector3.one * (size * 2);
                if (burst.Part == "aisle") continue;
                Show(burst.Part, !active);
                if (burst.Part.StartsWith("tank.", StringComparison.Ordinal))
                {
                    Show("band." + burst.Part[5], !active);
                    Show("header." + burst.Part[5], !active);
                }
                if (burst.Part.StartsWith("cup.", StringComparison.Ordinal))
                {
                    Show("gum." + burst.Part[4], !active);
                    Show("straw." + burst.Part[4], !active);
                }
            }
        }

        // The input driver owns R, the cursor and menu suspension. Return the
        // appropriate pose before it processes a retry on this same frame.
        public Vector3 Read(InputActionMap map)
        {
            gear.Read(map);
            var at = transform.position;
            var eye = view.transform;
            var step = Mission.Step;
            if (step != ClubStep.Tanks && step != ClubStep.Complete && !Mission.Failed)
            {
                bool clear = !Physics.Linecast(eye.position, fire.position, 1 << 6, QueryTriggerInteraction.Ignore);
                Mission.Tick(Time.deltaTime, Point(at), Point(eye.position), Point(eye.forward), clear);
                if (Mission.Step == ClubStep.Caught) flashStart = Time.unscaledTime;
                Refresh();
                if (Mission.Step == ClubStep.Complete) Escaped?.Invoke();
            }
            return World(Mission.RetryPosition);
        }

        private string TaskText()
        {
            if (Mission.Failed) return Mission.Step == ClubStep.Caught
                ? "Caught in the blast. R retries the escape." : "Vent lost. R retries the escape.";
            return Mission.Step switch
            {
                ClubStep.Tanks => "Hit both red seals below the tank bands. Two punches or one heavy each.",
                ClubStep.Escape => $"VENT     {Mission.Remaining:0.0} s     Fly east under the straws. Stay clear of the bursts!",
                ClubStep.Outside => "Clear the bridge. Dive toward the reflector.",
                ClubStep.Lookout => "Reach the lookout and turn back toward the fire.",
                _ => "The cargo burned. Nothing ships. R to replay."
            };
        }

        private GUIStyle panel;
        private void OnGUI()
        {
            if (Mission == null || !view || Time.timeScale < .5f) return;
            float scale = Mathf.Min(Screen.width / 1600f, Screen.height / 900f);
            if (scale <= 0) return;
            if (Mission.Step == ClubStep.Caught && Time.unscaledTime-flashStart < FlashSeconds)
            {
                float alpha = 1-(Time.unscaledTime-flashStart)/FlashSeconds;
                var old = GUI.color;
                GUI.color = new Color(1,.06f,.02f,.7f*alpha);
                float edge = Screen.height*.055f;
                GUI.DrawTexture(new Rect(0,0,Screen.width,edge),Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(0,Screen.height-edge,Screen.width,edge),Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(0,edge,edge,Screen.height-2*edge),Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(Screen.width-edge,edge,edge,Screen.height-2*edge),Texture2D.whiteTexture);
                GUI.color = old;
            }
            HudPanel.Instructions("INFUSION CHAMBERS\n"+TaskText());
            var matrix = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(Vector3.one * scale);
            float width = Screen.width / scale, height = Screen.height / scale;
            panel ??= new GUIStyle(GUI.skin.box) { fontSize = 23, alignment = TextAnchor.MiddleCenter };
            if (Mission.Step == ClubStep.Tanks)
            {
                HudPanel.Marker(new Rect((width-800)/2, height-80, 800, 50),
                    $"1  Fists     2  Staff     3  Pebble      /     {gear.Selected} equipped     /     Left click to strike", panel);
                for (int i = 0; i < valves.Length; ++i)
                    if (Mission.Integrity(i) > 0)
                        Pin(Mission.Valve(i), $"Tank {i+1}   {Mission.Integrity(i)}/2", width, height);
            }
            if (Mission.Step == ClubStep.Escape) Pin(Mission.Vent, "VENT", width, height);
            if (Mission.Step == ClubStep.Outside) Pin(Mission.Exit, "Ledge", width, height);
            if (Mission.Step == ClubStep.Lookout)
            {
                if (V.Distance(Point(transform.position), Mission.Lookout) > 8) Pin(Mission.Lookout, "Lookout", width, height);
                else Pin(Mission.Fire, "Club", width, height);
            }
            GUI.matrix = matrix;
        }

        private void Pin(V point, string label, float width, float height)
        {
            Vector3 p = World(point), uv = view.WorldToViewportPoint(p);
            float x = uv.z <= 0 ? (uv.x > .5f ? 0 : width) : uv.x * width;
            float y = uv.z <= 0 ? height / 2 : (1 - uv.y) * height;
            float distance = Vector3.Distance(transform.position, p);
            HudPanel.Marker(new Rect(Mathf.Clamp(x - 125, 8, width - 258), Mathf.Clamp(y + 30, 94, height - 140), 250, 43),
                $"{label}   {distance:0} U", panel);
        }
    }
}
