using UnityEngine;

namespace Flyboyz.Runtime
{
    // Late enough to frame the actors after the gameplay camera, even while dialogue stops time.
    [DefaultExecutionOrder(1200)]
    public sealed class OpeningShots : MonoBehaviour
    {
        private const float Duration = 2;
        private Transform general, dad, child, door, pod;
        private Renderer[] pilot;
        private float elapsed;
        public bool Sealing { get; private set; }
        public bool Briefing { get; set; }

        private bool waking;

        // The kid as pod 05 opens. The player already waits at staging, so a stand-in sits in the pod.
        public bool Waking
        {
            get => waking;
            set
            {
                value &= !Sealing;
                if (waking == value) return;
                waking = value;
                if (child) child.gameObject.SetActive(value);
                if (value) child.SetPositionAndRotation(pod.position, Quaternion.identity);
            }
        }

        public bool Frozen { get; set; }

        public void Bind(Transform player, Transform kid, Transform briefing, Transform chamber, Transform[] team = null)
        {
            teamRoots = team;
            child = kid;
            pod = chamber;
            pilot = player.Find("PresentationRoot").GetComponentsInChildren<Renderer>(true);
            general = Instantiate(child, briefing.parent);
            general.name = "General Fliesenhover";
            general.localScale *= 1.5f;
            general.SetPositionAndRotation(briefing.position + new Vector3(0,1,1.9f), Quaternion.Euler(0,180,0));
            Trim(general, "Cap", new Vector3(0,.58f,0), new Vector3(.86f,.16f,.73f), Color.black);
            Trim(general, "Peak", new Vector3(0,.51f,.38f), new Vector3(.74f,.05f,.36f), Color.yellow);
            for (int side = -1; side <= 1; side += 2)
                Trim(general, "Moustache", new Vector3(.14f * side,.12f,.4f),
                    new Vector3(.33f,.09f,.09f), Color.white).localRotation = Quaternion.Euler(0,0,-side*16);
            dad = Instantiate(child, chamber.parent);
            // The intact room disappears at seal. Keep Dad and the rim independent of that root.
            dad.SetParent(null, true);
            dad.localScale *= 1f/.72f;
            dad.name = "Commander at pod 05";
            door = Trim(dad,"Locking bar",Vector3.zero,new Vector3(2.2f,.13f,.16f),Color.cyan);
            door.SetParent(null, false);
            dad.gameObject.SetActive(false);
            door.gameObject.SetActive(false);
        }

        private static Transform Trim(Transform parent, string label, Vector3 at, Vector3 size, Color color)
        {
            var part = FlightPrimitive.Make(PrimitiveType.Cube, color);
            part.name = label;
            part.GetComponent<Collider>().enabled = false;
            part.transform.SetParent(parent,false);
            part.transform.localPosition = at;
            part.transform.localScale = size;
            return part.transform;
        }

        public void Seal()
        {
            elapsed = 0;
            Sealing = true;
            child.gameObject.SetActive(true);
            dad.gameObject.SetActive(true);
            door.gameObject.SetActive(true);
            foreach (var part in pilot) if (part) part.forceRenderingOff = true;
        }

        public void Finish()
        {
            if (!Sealing) return;
            Sealing = false;
            if (dad) dad.gameObject.SetActive(false);
            if (door) door.gameObject.SetActive(false);
            if (child) child.gameObject.SetActive(false);
            foreach (var part in pilot) if (part) part.forceRenderingOff = false;
        }

        private const float FlightTime = 5, CloseTime = 8, EndTime = 11;
        private float clock, savedLens;
        private Transform stage, wide, closeUp;
        private Camera lens;
        private Transform[] teamRoots;
        private Transform portrait;
        private const float TitleAt = 2;
        private readonly Transform[] trials = new Transform[3];
        private readonly Transform[] drops = new Transform[3];
        public bool Ending => stage != null;
        // Health, reticle and target marks stay off the picture.
        public static bool HidesHud { get; private set; }

        private static readonly Vector3[] Eyes = { new Vector3(-80,26,-40),
            new Vector3(-118,26,-40),
            new Vector3(-202,32,-40),
            new Vector3(-226,110,-57),
            new Vector3(-239,206,-66),
            new Vector3(-267,222,-44),
            new Vector3(-283,230,17) };
        private static readonly Vector3[] Looks = { new Vector3(-118,26,-40),
            new Vector3(-205,22,-40),
            new Vector3(-334,12,-95),
            new Vector3(-460,50,-60),
            new Vector3(-505,90,0),
            new Vector3(-505,115,20),
            new Vector3(-510,134,25) };

        public void BeginEnding(Transform set)
        {
            lens = Camera.main;
            if (!lens || Ending) return;
            savedLens = lens.fieldOfView;
            HidesHud = true;
            stage = set;
            clock = 0;
            Transform Socket(string id)
            {
                foreach (var t in set.GetComponentsInChildren<Transform>(true))
                    if (t.name == "socket." + id) return t;
                throw new System.InvalidOperationException("Missing cutaway socket " + id);
            }
            wide = Socket("spy.wide");
            closeUp = Socket("spy.close");
            var mantis = Socket("mantis");
            var doctor = Socket("longlegs");
            Trim(mantis,"Mantis",Vector3.zero,new Vector3(1.6f,4,1),Color.green);
            Trim(mantis,"Head",Vector3.up*2,new Vector3(3,1.3f,1),Color.green);
            Trim(doctor,"Dr. Longlegs",Vector3.zero,new Vector3(2,2,1),Color.white);
            for (int side=-1;side<=1;side+=2)
            {
                Trim(mantis,"Guard",new Vector3(side*1.4f,.6f,0),new Vector3(.45f,2,.6f),Color.green)
                    .localRotation = Quaternion.Euler(0,0,side*32);
                for (int j=0;j<4;j++)
                    Trim(doctor,"Leg",new Vector3(side*1.6f,-.55f+j*.35f,.2f*j),new Vector3(2.8f,.14f,.15f),Color.yellow)
                        .localRotation = Quaternion.Euler(0,0,side*(j-2)*17);
            }
            for (int i=0;i<trials.Length;i++)
            {
                Transform socket = Socket("test."+i);
                trials[i] = Trim(socket,"Trial fly",Vector3.zero,Vector3.one*.9f,Color.black);
                foreach (int side in new[] {-1,1})
                    Trim(trials[i],"Wing",new Vector3(side*.64f,.35f,0),new Vector3(.66f,.23f,.25f),Color.white);
                drops[i] = Trim(socket,"Serum",Vector3.up*3,Vector3.one*.36f,Color.cyan);
            }
            var light = Trim(doctor,"Task lamp",new Vector3(0,3,5),Vector3.one*.2f,Color.white).gameObject.AddComponent<Light>();
            light.range = 25;
            light.intensity = 900;
        }

        private void StopEnding()
        {
            HidesHud = false;
            if (!Ending) return;
            if (lens) lens.fieldOfView = savedLens;
            if (portrait) Destroy(portrait.gameObject);
            stage.gameObject.SetActive(false);
            stage = null;
        }

        public bool AdvanceEnding(bool skip)
        {
            if (!Ending) return false;
            clock += Time.unscaledDeltaTime;
            if (!skip && clock < EndTime) return false;
            StopEnding();
            return true;
        }

        // Hold a reverse angle over the chalk. Pose visual copies only so the cut
        // cannot move the flight controller or squad away from their retry pockets.
        private void FrameTitle()
        {
            var eye = Vector3.Lerp(new Vector3(-795,260,-315),new Vector3(-755,260,-355),
                Mathf.InverseLerp(TitleAt,FlightTime,clock));
            lens.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(new Vector3(-430,66,0)-eye));
            lens.fieldOfView = 62;
            if (!portrait)
            {
                portrait = new GameObject("Title flight").transform;
                for (int i = -2; i <= 2; ++i)
                {
                    var body = Instantiate(i == 0 || teamRoots == null ? child : teamRoots[i < 0 ? i+2 : i+1],portrait);
                    body.gameObject.SetActive(true);
                    body.localPosition = new Vector3(i*1.95f,-1.15f+.3f*Mathf.Abs(i),7+Mathf.Abs(i));
                    body.localRotation = Quaternion.Euler(0,180+i*7,-i*6);
                }
            }
            portrait.SetPositionAndRotation(eye,lens.transform.rotation);
        }

        private void FrameEnding()
        {
            if (!lens) return;
            if (clock >= TitleAt && clock < FlightTime) { FrameTitle(); return; }
            if (clock < TitleAt)
            {
                float t = clock / TitleAt * (Eyes.Length-1);
                int j = Mathf.Min((int)t,Eyes.Length-2);
                Vector3 eye = Vector3.Lerp(Eyes[j],Eyes[j+1],t-j);
                Vector3 aim = Vector3.Lerp(Looks[j],Looks[j+1],t-j);
                lens.fieldOfView = 65;
                lens.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(aim-eye));
                return;
            }
            if (portrait) portrait.gameObject.SetActive(false);
            stage.gameObject.SetActive(true);
            bool detail = clock >= CloseTime;
            Transform mark = detail ? closeUp : wide;
            lens.fieldOfView = detail ? 51 : 55;
            lens.transform.SetPositionAndRotation(mark.position,mark.rotation);
            for (int i=0;i<trials.Length;i++)
            {
                float t = Mathf.Clamp01((clock-CloseTime-i*.26f)*1.7f);
                drops[i].localPosition = Vector3.up*3*(1-t);
                drops[i].gameObject.SetActive(t<1);
                if (t >= 1) trials[i].localPosition = Vector3.up*(i==2 ? 1+.25f*Mathf.Sin(clock*15) : -.6f);
            }
        }

        public void DrawEnding()
        {
            if (clock < TitleAt) return;
            bool title = clock < FlightTime;
            var label = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter,
                fontSize = Screen.height / (title ? 12 : 32), fontStyle = FontStyle.Bold };
            label.normal.textColor = Color.white;
            GUI.Box(new Rect(0,Screen.height*(title ? .04f : .8f),Screen.width,Screen.height*.14f),
                title ? "FLYBOYZ" : clock < CloseTime ? "DRAFT | MANTIS     Show me your progress, Doctor." :
                "DRAFT | DR. LONGLEGS     Watch the third one.", label);
        }

        private void OnDisable()
        {
            StopEnding();
            Waking = false;
            Finish();
        }

        private void OnDestroy()
        {
            if (dad) Destroy(dad.gameObject);
            if (door) Destroy(door.gameObject);
            if (general) Destroy(general.gameObject);
        }

        private void LateUpdate()
        {
            if (Ending) { FrameEnding(); return; }
            if (Sealing && !Frozen) elapsed += Time.unscaledDeltaTime;
            if (Sealing && elapsed >= Duration) Finish();
            if (!Sealing && !Briefing && !Waking) return;
            var cam = Camera.main;
            if (!cam) return;
            Vector3 eye, focus;
            if (Sealing)
            {
                Vector3 p = pod.position;
                float close = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.45f,1.45f,elapsed));
                child.SetPositionAndRotation(p + Vector3.forward * Mathf.SmoothStep(1.55f,0,elapsed/.55f),
                    Quaternion.Euler(0,-15,0));
                dad.SetPositionAndRotation(p + new Vector3(-1.15f,0,2.28f),Quaternion.Euler(0,150,0));
                door.position = p + new Vector3(0,Mathf.Lerp(1.1f,-1.95f,close),1.55f);
                eye = p + new Vector3(2.45f,.62f,4.65f);
                focus = p + new Vector3(-.35f,-.12f,1.12f);
            }
            else if (Waking)
            {
                // docs/World/EscapeRing.md: five units out from his face.
                focus = pod.position;
                eye = focus + Vector3.forward * 5;
            }
            else
            {
                focus = general.position + Vector3.up*.17f;
                eye = focus + new Vector3(1.45f,.34f,-2.45f);
            }
            cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(focus-eye));
        }

        // A tinted pane fills down to the moving rim. No shader or external texture dependency.
        public void DrawGlass()
        {
            var cam = Camera.main;
            if (!cam || !Sealing || Event.current.type != EventType.Repaint) return;
            Vector3 top = pod.position + new Vector3(0,1.1f,1.55f);
            for (int i = 0; i < 64; i++)
            {
                Vector3 dx = Vector3.right * (i / 64f - .5f) * 2.2f;
                Vector3 a = cam.WorldToScreenPoint(top + dx);
                Vector3 b = cam.WorldToScreenPoint(door.position + dx);
                Vector3 c = cam.WorldToScreenPoint(top + dx + Vector3.right * (2.2f / 64));
                GUI.color = new Color(.2f,.82f,1,i == 8 || i == 9 ? .52f : .17f);
                GUI.DrawTexture(new Rect(a.x,Screen.height-a.y,Mathf.Abs(c.x-a.x)+.5f,Mathf.Max(0,a.y-b.y)),Texture2D.whiteTexture);
            }
            GUI.color = Color.white;
        }
    }
}
