using Flyboyz.Core;
using Flyboyz.Runtime;
using UnityEngine;
using UnityEngine.InputSystem;
using V = System.Numerics.Vector3;

namespace Flyboyz.Presentation.Flight
{
    // One continuous scene keeps the burning club visible behind the duel.
    public sealed class ClubFinale : MonoBehaviour
    {
        [SerializeField] private Transform floor, ranks, duel;
        private FlightController pilot;
        private FlightInputDriver driver;
        private RecruitmentLine queue;
        private SquadSupport support;
        private readonly Transform[] team = new Transform[SquadFormation.Count];
        private ClubWorks works;
        private PilotWeaponry gear;
        private MantisEncounter finale;
        private GameObject shutter;
        private bool escaped, handedOver;
        public ClubApproach Approach { get; private set; }
        public static Vector3 Spawn(Transform hall) => Socket(hall,"flight.0") - Vector3.forward * ClubApproach.Approach;

        public void Configure(Transform hall, Transform factory, Transform rocks)
        {
            floor = hall;
            ranks = factory;
            duel = rocks;
        }

        private static V Point(Vector3 p) => new V(p.x,p.y,p.z);
        private static Vector3 World(V p) => new Vector3(p.X,p.Y,p.Z);
        private static Vector3 Socket(Transform room, string id) => room.Find("socket." + id).position;

        private Transform Block(string label, Vector3 at, Vector3 size, Color color, bool solid)
        {
            var piece = FlightPrimitive.Make(PrimitiveType.Cube, color);
            piece.name = label;
            piece.transform.SetParent(floor, false);
            piece.transform.position = at;
            piece.transform.localScale = size;
            piece.GetComponent<Collider>().enabled = solid;
            if (solid) piece.layer = 6;
            return piece.transform;
        }

        private void Start()
        {
            pilot = GetComponent<FlightController>();
            driver = GetComponent<FlightInputDriver>();
            Approach = new ClubApproach(id => Point(Socket(floor,id)), id => Point(Socket(ranks,id)));
            var story = StoryPlayer.Active;
            Approach.Restore(story?.Ledger);
            if (story != null)
            {
                if (ClubApproach.IssueWeapons(story.Ledger)) story.Save();
                if (!TryGetComponent(out gear)) gear = gameObject.AddComponent<PilotWeaponry>();
                gear.Bind(story.Ledger, story.Save);
                GetComponent<SparringDefense>().BindHealth(story.Ledger, RetryFront);
            }
            var gap = World(Approach.Gap);
            const float w = ClubApproach.HalfWidth, h = ClubApproach.HalfHeight;
            var gold = new Color(1,.65f,.08f);
            for (int i = -1; i <= 1; i += 2)
            {
                Block("Slit edge", gap + Vector3.right*i*(w+.65f), new Vector3(.2f,2*h+2,.3f), gold, true);
                Block("Slit edge", gap + Vector3.up*i*(h+1), new Vector3(2*w+1.5f,.2f,.3f), gold, true);
            }
            shutter = Block("Recruitment gate", gap, new Vector3(2*w+1.3f,2*h+2,.2f),
                new Color(.12f,.06f,.18f), true).gameObject;
            support = GetComponent<SquadSupport>();
            for (int i = 0; i < team.Length; i++)
                team[i] = Block(((Veteran)i).ToString(), transform.position + new Vector3(i*2-3,0,-3),
                    new Vector3(.65f,.8f,.6f), new Color(.27f,.46f,.19f), false);
            support.Begin(team);
            pilot.PoseReset += Retry;
            if (!TryGetComponent(out queue)) queue = gameObject.AddComponent<RecruitmentLine>();
            queue.EntranceRevealed += Open;
            Physics.SyncTransforms();
            if (!Approach.Through) queue.Begin(Approach);
            else
            {
                LeaveFront();
                if (story.Ledger.HasSeen(ClubApproach.Escaped)) BeginDuel();
                else pilot.RequestSpawn(World(Approach.InsideDoor));
            }
        }

        private void Open()
        {
            Approach.Reveal();
            shutter.SetActive(false);
        }

        private void RetryFront()
        {
            StoryPlayer.Active?.Stats.Retry();
            if (handedOver) pilot.RequestSpawn(Socket(duel, "club.view"));
            else if (works && works.Mission != null) pilot.RequestSpawn(World(works.Mission.RetryPosition));
            else pilot.RequestSpawn(World(Approach.Through ? Approach.InsideDoor : Approach.Start));
        }

        private void Retry()
        {
            Approach.Reset();
            queue.ResetLine();
            shutter.SetActive(true);
            for (int i = 0; i < team.Length; ++i)
                team[i].position = World(Approach.Start) + new Vector3(i*2-3,0,-3);
        }

        public bool OnRadio => Approach?.Radio.HazardsPaused == true;
        public void Answer()
        {
            var keys = Keyboard.current;
            if (keys == null || StoryPlayer.Active == null) return;
            bool skip = keys.backspaceKey.wasPressedThisFrame;
            if ((skip || keys.enterKey.wasPressedThisFrame) && Approach.Answer(StoryPlayer.Active.Ledger, skip))
                StoryPlayer.Active.Save();
        }

        // The driver supplies only live gameplay input, respecting the M menu and pause.
        public void Read(InputActionMap map)
        {
            if (Approach == null || handedOver || works || OnRadio) return;
            if (gear) gear.Read(map);
            if (Approach.Through) return;
            if (driver.Targeting.Current && map.FindAction("Interact",true).WasPressedThisFrame())
                support.Fight(Veteran.Second, driver.Targeting.Current);
        }

        private void LateUpdate()
        {
            if (handedOver || driver.Paused || OnRadio) return;
            if (escaped)
            {
                Checkpoint(ClubApproach.Escaped);
                BeginDuel();
                return;
            }
            if (works) return;
            Approach.Move(Point(transform.position));
            if (Approach.Through && queue.enabled)
            {
                LeaveFront();
                Checkpoint(ClubApproach.Entered);
            }
            if (Approach.Step != ApproachStep.Inside) return;
            var entry = World(Approach.Handoff);
            driver.SetStart(entry);
            pilot.RequestSpawn(entry);
            works = gameObject.AddComponent<ClubWorks>();
            works.Configure(ranks, duel);
            works.Escaped += Escaped;
        }

        private static void Checkpoint(string fact)
        {
            var story = StoryPlayer.Active;
            if (story != null && story.Ledger.MarkOnce(fact)) story.Save();
        }

        private void LeaveFront()
        {
            pilot.PoseReset -= Retry;
            queue.EntranceRevealed -= Open;
            queue.enabled = false;
            support.enabled = false;
            GetComponent<SquadFollow>().enabled = false;
            foreach (var member in team) member.gameObject.SetActive(false);
            shutter.SetActive(false);
            driver.Targeting.Clear();
            driver.SetStart(World(Approach.InsideDoor));
        }

        private void BeginDuel()
        {
            handedOver = true;
            if (works)
            {
                works.Escaped -= Escaped;
                works.enabled = false;
                Destroy(works);
            }
            ClubWorks.SetProductionLine(ranks, false);
            if (TryGetComponent(out PilotWeaponry kit)) kit.enabled = false;
            var at = Socket(duel,"club.view");
            driver.SetStart(at, Quaternion.LookRotation(Socket(duel,"flight.3") - at).eulerAngles.y);
            pilot.RequestSpawn(at);
            finale = gameObject.AddComponent<MantisEncounter>();
            finale.Configure(duel);
            finale.BurningClub = ranks.Find("glow");
            finale.Retreated += Finish;
        }

        private void Finish()
        {
            finale.Retreated -= Finish;
            var story = StoryPlayer.Active;
            if (story == null) return;
            story.Stats.BossBeaten();
            story.Finish(StoryChapter.Club);
        }

        private void Escaped() => escaped = true;

        private void OnDestroy()
        {
            if (finale) finale.Retreated -= Finish;
            if (pilot) pilot.PoseReset -= Retry;
            if (queue) { queue.EntranceRevealed -= Open; }
            if (works) works.Escaped -= Escaped;
        }

        private GUIStyle label;
        private void OnGUI()
        {
            if (Approach == null || works || handedOver || !Camera.main || Time.timeScale < .5f) return;
            if (Approach.Radio.Current is OpeningLine line)
            {
                string who = line.Speaker == AtticMission.Mom ? "MOM" : "DAD";
                HudPanel.Instructions($"WALKIE-TALKIE    /    {who}    •    Enter   Next    Backspace   Skip\n{line.Text}");
                return;
            }
            label ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            label.fontSize = Mathf.Clamp(Screen.width / 80, 13, 24);
            var aim = World(Approach.Goal);
            var uv = Camera.main.WorldToViewportPoint(aim);
            string hint = Approach.Step switch
            {
                ApproachStep.Curtain => $"Lock a recruit. Hold Left Ctrl ({queue.Focus / MothEclipse.FocusSeconds:P0}) or press E to call the squad.",
                ApproachStep.Gap => transform.position.z >= aim.z ? "Circle back outside. Enter the gold slit from the front." :
                    "Fly through the gold slit before the recruits surround you!",
                _ => "Follow the aisle through the club to the tank seals."
            };
            HudPanel.Instructions((Approach.Through ? "CLUB" : "DRAFT | SMITTY & STILTZ    Welcome to Mantis’s army!") + "\n" + hint);
            var pos = new Rect(Mathf.Clamp(uv.x*Screen.width - 76, 4, Screen.width-156),
                Mathf.Clamp((1-uv.y)*Screen.height + 36, 105, Screen.height-48), 152, 42);
            HudPanel.Marker(pos, (uv.z < 0 ? "Turn   " : "+   ") + Vector3.Distance(aim, transform.position).ToString("0.0") + " U", label);
        }
    }
}
