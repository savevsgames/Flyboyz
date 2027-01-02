using System;
using System.IO;
using Flyboyz.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using V = System.Numerics.Vector3;
using static Flyboyz.Core.OpeningMission;

namespace Flyboyz.Runtime
{
    // Presentation supplies its existing action map. Only the generated Opening opts in.
    [DefaultExecutionOrder(120), DisallowMultipleComponent]
    public sealed class OpeningDirector : MonoBehaviour
    {
        [SerializeField] private FlightController pilot;
        [SerializeField] private Transform kid, intact, damaged, closed, cutaway;
        [SerializeField] private Transform[] veterans;
        [SerializeField] private TextAsset opening, flood, attack;
        [SerializeField, Min(.1f)] private float attackSeconds = 1.6f;
        [SerializeField, Range(0,.2f)] private float shake = .08f;
        private BreachBeat beat;
        private OpeningShots shots;
        private GameObject signal;
        private Light beacon;
        [SerializeField] private int[] drillWaves = { 1, 2 };
        private MissionSession run;
        private RescueLevel level;
        private KidFollow escort;
        private BanditoEncounter fight;
        private SquadSupport support;
        private BasketChase chase;
        private GameObject portGate;
        private PilotWeaponry weapons;
        private SparringDefense defense;
        private OpeningInput input;
        private InputActionMap map;
        private Transform trainingWait, kidWait;
        private GameObject gate, guard, ringGate;
        private Transform[] water;
        private FloodSurvey survey;
        private string slot, failure, waitingAt, guidedObjective;
        private bool noticed, drillWon, spawning, menu, paused, suspended, ready;
        private Vector3 previous, physicsPrevious;
        private Vector3[] path;
        private int waypoint;
        private float oldScale;
        public static string TestSavePath { get; set; }
        public OpeningMission Mission => run?.Mission;
        public bool BlockInput => !ready || spawning || failure != null || menu || run.Paused || shots.Ending || shots.Sealing || beat.Playing || Mission.Pilot == null;
        public float SpawnYaw { get; private set; } = 90;
        private static V Point(Vector3 p) => new V(p.x,p.y,p.z);
        private static Vector3 World(V p) => new Vector3(p.X,p.Y,p.Z);
        private static Vector3 World(float[] p) => new Vector3(p[0],p[1],p[2]);

        public void Configure(FlightController pilot, Transform kid, Transform[] veterans, Transform intact,
            Transform damaged, TextAsset opening, TextAsset flood, Transform closed, TextAsset attack, Transform cutaway = null)
        {
            this.pilot = pilot;
            this.kid = kid;
            this.veterans = veterans;
            this.intact = intact;
            this.damaged = damaged;
            this.opening = opening;
            this.flood = flood;
            this.closed = closed;
            this.attack = attack;
            this.cutaway = cutaway;
        }

        private Transform Mark(string id)
        {
            foreach (var t in intact.GetComponentsInChildren<Transform>(true))
                if (t.name == "anchor.shiter." + id) return t;
            throw new InvalidDataException("Missing opening position " + id);
        }

        private void Start()
        {
            slot = TestSavePath ?? Path.Combine(Application.persistentDataPath, "opening-v1.save");
            survey = JsonUtility.FromJson<FloodSurvey>(flood.text);
            trainingWait = Mark("training_wait");
            kidWait = Mark("kid_wait");
            escort = pilot.gameObject.AddComponent<KidFollow>();
            fight = pilot.gameObject.AddComponent<BanditoEncounter>();
            fight.RecoverStrays = true;
            fight.FightCleared += () =>
            {
                if (run.NeedsAmbush)
                {
                    run.ClearAmbush();
                    waypoint = Mathf.Max(0,Array.IndexOf(path,World(MissionSession.Port)));
                }
                else
                {
                    drillWon = true;
                    fight.StopFight();
                }
            };
            pilot.PoseReset += Placed;
            beat = new BreachBeat(attackSeconds);
            if (attack != null) gameObject.AddComponent<BreachView>().Bind(intact,attack,beat,shake);
            shots = gameObject.AddComponent<OpeningShots>();
            shots.Bind(pilot.transform,kid,Mark("briefing"),Mark("pod_05"),veterans);
            MakeHazards();
            Load();
        }

        private void Load()
        {
            try
            {
                run = new MissionSession(StoryPlayer.Active?.Ledger ?? ProgressFile.Load(slot), JsonUtility.FromJson<OpeningRooms>(opening.text), survey);
            }
            catch (Exception e) when (e is IOException || e is InvalidDataException ||
                e is UnauthorizedAccessException || e is NotSupportedException || e is ArgumentException)
            {
                failure = e.Message;
                return;
            }
            level = pilot.gameObject.AddComponent<RescueLevel>();
            level.Bind(closed.Find("SerumLab/room.shiter.serum_lab"), pilot, veterans, null, Mission.Passage);
            level.Exit = run.Exit;
            pilot.GetComponent<SquadFollow>().Exit = run.Exit;
            MakeJobs();
            squadBlocks = new[] { gate.GetComponent<Collider>(), ringGate.GetComponent<Collider>(),
                portGate.GetComponent<Collider>(), floodDoor.GetComponent<Collider>(),
                pipe.GetComponent<Collider>(), braceDoor.GetComponent<Collider>() };
            level.ExtraClearance = VeteranPath;
            level.Applied += Stage;
            run.Changed += Changed;
            weapons = pilot.gameObject.AddComponent<PilotWeaponry>();
            weapons.Bind(run.Progress, Save);
            defense = pilot.GetComponent<SparringDefense>();
            defense.BindHealth(run.Progress, Retry);
            defense.DetectionEnabled = true;
            ready = true;
            RestoreRun();
        }

        private void Save()
        {
            if (StoryPlayer.Active != null) { StoryPlayer.Active.Save(); return; }
            try { ProgressFile.Save(slot, run.Progress); failure = null; }
            catch (Exception e) when (e is IOException || e is InvalidDataException ||
                e is UnauthorizedAccessException || e is NotSupportedException) { failure = e.Message; }
        }

        private void Recover()
        {
            try
            {
                string suffix = ".archive-" + Guid.NewGuid().ToString("N");
                foreach (var name in new[] { slot, slot + ".bak" })
                    if (File.Exists(name)) File.Move(name, name + suffix);
                failure = null;
                if (ready) Save();
                else Load();
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { failure = e.Message; }
        }

        private void Changed()
        {
            Save();
            if (guidedObjective == Mission.Objective) return;
            Guide();
            gate.SetActive(!run.Triggers.GateOpen);
            if (Mission.Objective == Ceremony) { escort.Follow(); waitingAt = null; }
        }

        private void Guide()
        {
            guidedObjective = Mission.Objective;
            path = OpeningGuide.Route(guidedObjective);
            waypoint = 0;
        }

        private void Stage(RescueCheckpoint checkpoint, bool restoring)
        {
            bool prior = checkpoint == RescueCheckpoint.BeforeSeal;
            intact.gameObject.SetActive(prior);
            closed.gameObject.SetActive(!prior && !Mission.Passage.DoorOpen);
            damaged.gameObject.SetActive(Mission.Passage.DoorOpen);
            kid.gameObject.SetActive(prior);
            pilot.transform.Find("PresentationRoot").localScale = Vector3.one * (prior ? 1f / .72f : 1f);
            if (!prior) escort.Release();
            if (level.Pending) spawning = true;
            run.Applied(checkpoint, restoring);
            Physics.SyncTransforms();
        }

        public void Retry()
        {
            StoryPlayer.Active?.Stats.Retry();
            RestoreRun();
        }

        private void RestoreRun()
        {
            if (!ready) return;
            shots.Finish();
            fight.StopFight();
            if (support != null) support.enabled = false;
            waitingAt = null;
            noticed = drillWon = false;
            var at = World(run.Retry());
            if (chase != null) chase.Refresh();
            beat.Restore(Mission.Save.Assembled);
            pilot.CurrentDrift = Vector3.zero;
            SpawnYaw = Mission.Step == OpeningStep.Arrival || Mission.Step >= OpeningStep.Sealed ? 90 :
                Mission.Step == OpeningStep.Ceremony ? 180 : Mission.Objective == Training ? 0 : -90;
            Guide();
            gate.SetActive(!run.Triggers.GateOpen);
            if (run.AtEntrance || run.Progress.HasSeen(MissionSession.Ambush))
                waypoint = Mathf.Max(0,Array.IndexOf(path,run.NeedsAmbush ? new Vector3(-137,-14,0) : World(MissionSession.Port)));
            level.RestorePlacement(Mission.Passage.HandedOff ? at : (Vector3?)null);
            if (Mission.Step < OpeningStep.Sealed)
            {
                for (int i = 0; i < veterans.Length; i++) veterans[i].position = Mark("pod_0" + (i+1)).position;
                spawning = true;
                pilot.RequestSpawn(at, FlightBuild.Adult);
            }
            else if (run.Finished)
            {
                for (int i = 0; i < veterans.Length; i++)
                    veterans[i].position = at + new Vector3(i < 2 ? -2 : -5,0,(i % 2 == 0 ? 1 : -1)*(i < 2 ? 4 : 6));
                pilot.RequestSpawn(at, FlightBuild.Kid);
            }
        }

        private void Placed()
        {
            spawning = false;
            previous = physicsPrevious = pilot.transform.position;
            if (Mission.Step < OpeningStep.Sealed)
            {
                var offset = Quaternion.Euler(0, SpawnYaw, 0) * Vector3.back * KidEscort.Spacing;
                kid.position = Mission.Step == OpeningStep.Ceremony ? kidWait.position :
                    Mission.Objective == Training ? trainingWait.position : previous + offset;
                escort.Configure(kid);
                waitingAt = null;
            }
            if (Mission.Objective == Training && Vector3.Distance(previous,trainingWait.position) < 10)
                waypoint = path.Length - 1;
            if (Mission.Objective == Ceremony && Vector3.Distance(previous,kidWait.position) < 10)
                waypoint = path.Length - 1;
        }

        private void Escort()
        {
            var mark = Mission.WaitMark;
            if (mark == null || mark == waitingAt) return;
            var target = Mission.Step == OpeningStep.Training ? trainingWait : kidWait;
            if (Vector3.Distance(target.position,pilot.transform.position) > 12) return;
            escort.WaitAt(target);
            waitingAt = mark;
        }

        private void Drill(Vector3 p)
        {
            if (Mission.Objective != Training || drillWon) return;
            if (fight.Wave != 0)
            {
                noticed |= fight.Wave > 1 || fight.NoticedPilot;
                return;
            }
            var centre = new Vector3(6,-78,53);
            var arena = new Bounds(centre, new Vector3(26,18,24));
            if (!arena.Contains(p)) return;
            // The approach route ends inside the ring. Never send an early entrant back to the door.
            waypoint = path.Length - 1;
            fight.Begin(arena, new[] { centre + Vector3.left * 6, centre + Vector3.right * 6,
                centre + Vector3.forward * 7, centre - Vector3.forward * 7 }, drillWaves);
        }

        private void EntranceFight()
        {
            if (Mission.Passage.Checkpoint != RescueCheckpoint.Regrouped) return;
            if (support == null) support = pilot.gameObject.AddComponent<SquadSupport>();
            if (support.State(Veteran.Second) == Duty.Away || !support.enabled)
            {
                support.enabled = true;
                support.Begin(veterans);
            }
            if (!run.NeedsAmbush) return;
            if (run.Enter(Point(pilot.transform.position)))
            {
                waypoint = Mathf.Max(0,Array.IndexOf(path,new Vector3(-137,-14,0)));
                spawning = true;
                SpawnYaw = 90;
                pilot.RequestSpawn(World(MissionSession.Formation),FlightBuild.Kid);
                return;
            }
            if (!run.AtEntrance) return;
            if (fight.Wave == 0)
            {
                var team = new[] { new Vector3(-155,-14,-6),
                new Vector3(-155,-14,6),
                new Vector3(-145,-14,-8),
                new Vector3(-145,-14,8) };
                for (int i=0;i<team.Length;i++) veterans[i].position = team[i];
                var room = new Bounds(new Vector3(-137,-14,0), new Vector3(66,24,50));
                fight.BeginEntrance(room, new[] {
                new Vector3(-127,-15,-9),
                new Vector3(-127,-15,-3),
                new Vector3(-127,-15,3),
                new Vector3(-127,-15,9),
                new Vector3(-120,-11,-6),
                new Vector3(-120,-11,0),
                new Vector3(-120,-11,6) });
            }
            if (support.State(Veteran.Second) != Duty.Following) return;
            var focus = pilot.GetComponent<TargetLock>().Current;
            foreach (var target in Targetable.Active)
            {
                if (!target.TryGetComponent<PracticeEnemy>(out var enemy) || !enemy.TrainsWith(pilot)) continue;
                if (target == focus) { support.Fight(Veteran.Second, target); return; }
                if (focus == null && enemy.Awareness.Alert) { support.Fight(Veteran.Second, target); return; }
            }
        }

        public void Controls(InputActionMap gameplay, bool menuOpen, bool cursorFree)
        {
            menu = menuOpen;
            paused = cursorFree;
            if (!paused && !BlockInput) weapons.Read(gameplay);
            if (map == gameplay) return;
            map = gameplay;
            input = null;
        }

        private void Update()
        {
            var keys = Keyboard.current;
            if (failure != null)
            {
                if (StoryPlayer.Active == null && keys != null && keys.nKey.wasPressedThisFrame) Recover();
                else if (ready && keys != null && keys.rKey.wasPressedThisFrame) Save();
                return;
            }
            if (!ready || map == null || defense.Defeated) return;
            run.MenuOpen = menu;
            if (menu)
            {
                if (keys == null) return;
                if (keys.digit1Key.wasPressedThisFrame) run.Spend(Talent.Stealth);
                if (keys.digit2Key.wasPressedThisFrame) run.Spend(Talent.Strength);
                if (keys.digit3Key.wasPressedThisFrame) run.Spend(Talent.Toughness);
                return;
            }
            if (paused || spawning) return;
            if (shots.Ending)
            {
                if (shots.AdvanceEnding(keys != null && keys.backspaceKey.wasPressedThisFrame)) RestoreRun();
                return;
            }
            if (keys != null && keys.rKey.wasPressedThisFrame) { Retry(); return; }
            if (shots.Sealing)
            {
                if (keys != null && keys.backspaceKey.wasPressedThisFrame) shots.Finish();
                return;
            }
            if (run.Dialogue.Current.HasValue && keys != null)
            {
                if (keys.enterKey.wasPressedThisFrame) { run.Dialogue.Advance(); return; }
                if (keys.backspaceKey.wasPressedThisFrame) { run.Dialogue.Skip(); return; }
            }
            if (run.Paused) return;
            if (run.Finished)
            {
                if (StoryPlayer.Active != null && StoryPlayer.Active.Chapter != StoryChapter.Crossing)
                {
                    StoryPlayer.Active.Finish(StoryChapter.Opening);
                    return;
                }
                if (chase == null)
                {
                    chase = pilot.gameObject.AddComponent<BasketChase>();
                    chase.Begin(run);
                }
                chase.Tick(map.FindAction("Interact", true).WasPressedThisFrame());
                if (chase.Complete) StoryPlayer.Active?.Finish(StoryChapter.Crossing);
                return;
            }
            if (beat.Step(Mission.Objective == Seal, false, keys != null &&
                keys.backspaceKey.wasPressedThisFrame, Time.unscaledDeltaTime)) return;
            if (Mission.Step == OpeningStep.Sealed)
            {
                if (map.FindAction("Interact", true).WasPressedThisFrame()) level.Rescue(RescueMission.KidPod);
                return;
            }
            Vector3 p = pilot.transform.position;
            if (Mission.Passage.HandedOff && run.Exit.Count < 4)
            {
                var use = map.FindAction("Interact", true);
                if (run.Exit.Step(Point(p), Time.deltaTime, use.WasPressedThisFrame(), use.IsPressed()))
                    level.FinishBrace();
            }
            EntranceFight();
            if (spawning) return;
            Escort();
            Drill(p);
            input ??= new OpeningInput(map,run.Triggers);
            input.Read(Mission.Pilot, Point(previous), Point(p), pilot.IsGrounded, drillWon,
                escort.AtMark, level.UseFork, SealPod);
            previous = p;
            run.ReachSurface(Point(p));
            if (run.Finished && cutaway) shots.BeginEnding(cutaway);
            if (run.Finished)
            {
                for (int i = 0; i < veterans.Length; i++)
                    veterans[i].position = p + new Vector3(i % 2 == 0 ? -1.8f : 1.8f,0,i < 2 ? 1.8f : -1.8f);
            }
            while (waypoint < path.Length-1 && Vector3.Distance(p,path[waypoint]) < 3.8f) waypoint++;
        }

        private bool SealPod()
        {
            SpawnYaw = 90;
            if (!level.Seal(RescueMission.Dad, RescueMission.KidPod)) return false;
            shots.Seal();
            return true;
        }

        private void FixedUpdate()
        {
            if (!ready || spawning || run.Paused || paused || failure != null || run.Finished) return;
            Vector3 p = pilot.transform.position;
            var hit = run.Flood.Step(Point(physicsPrevious), Point(p), Time.fixedDeltaTime, run.Paused);
            physicsPrevious = p;
            pilot.CurrentDrift = World(run.Flood.Drift);
            if (hit == EscapeHit.Fan && !run.AtEntrance && Mission.Passage.Checkpoint == RescueCheckpoint.Regrouped)
            {
                StoryPlayer.Active?.Stats.Retry();
                Vector3 here = World(run.Flood.RetryFan());
                pilot.CurrentDrift = Vector3.zero;
                spawning = true;
                SpawnYaw = 0;
                for (int i = 0; i < veterans.Length; i++)
                    veterans[i].position = here + new Vector3(i % 2 == 0 ? -1.6f : 1.6f,0,i < 2 ? -2 : -4);
                pilot.RequestSpawn(here, FlightBuild.Kid);
                waypoint = System.Array.FindIndex(path, point => point.z > here.z && Mathf.Abs(point.x-here.x) < 1f);
                if (waypoint < 0) waypoint = 0;
                return;
            }
            if (hit != EscapeHit.None || (Mission.Step == OpeningStep.Arrival && p.y < -27.5f))
                Retry();
        }

        private void LateUpdate()
        {
            shots.Frozen = menu || paused;
            shots.Briefing = ready && run.Dialogue.Current is OpeningLine line &&
                line.Trigger == Briefing && line.Speaker == "actor.general_fliesenhover";
            // Only his own first line. The next one cuts to the chase view at staging.
            shots.Waking = ready && Mission.Passage.Checkpoint == RescueCheckpoint.Rescued &&
                run.Dialogue.Current is OpeningLine woken && woken.Trigger == Extract && woken.Speaker == RescueMission.Kid;
            bool stop = shots.Ending || failure != null || paused || menu || (ready && beat.Playing) || (ready && run.Dialogue.HazardsPaused && !spawning);
            if (stop && !suspended) { oldScale = menu ? 1 : Time.timeScale; suspended = true; }
            if (stop) Time.timeScale = 0;
            else if (suspended) { Time.timeScale = oldScale; suspended = false; }
            if (ready) { ShowHazards(); ShowJobs(); }
        }

        private void OnDisable()
        {
            if (suspended) Time.timeScale = oldScale;
            suspended = false;
        }

        private void OnDestroy()
        {
            foreach (var item in new[] { coils, pipe, floodDoor, braceDoor, evac[0], evac[1] })
                if (item) Destroy(item);
            if (gate != null) Destroy(gate);
            if (signal != null) Destroy(signal);
            if (guard != null) Destroy(guard);
            if (portGate != null) Destroy(portGate);
            if (ringGate != null) Destroy(ringGate);
            if (water != null) foreach (var pane in water) if (pane != null) Destroy(pane.gameObject);
            if (pilot != null) pilot.PoseReset -= Placed;
            if (level != null) level.Applied -= Stage;
        }

        private static GameObject Block(string label, Vector3 at, Vector3 size, Color color, bool solid = false)
        {
            var obj = FlightPrimitive.Make(PrimitiveType.Cube, color);
            obj.name = label;
            obj.transform.SetPositionAndRotation(at, Quaternion.identity);
            obj.transform.localScale = size;
            obj.GetComponent<Collider>().enabled = solid;
            if (solid) obj.layer = 6;
            return obj;
        }

        private GameObject coils, pipe, floodDoor, braceDoor;
        private Targetable pipeTarget;
        private readonly GameObject[] evac = new GameObject[2];
        // Pod order is Conquer, Tiny, Jackpot, Scout.
        private readonly Vector3[] posts = {
            new Vector3(40,-108,-48), new Vector3(22,-108,-48.5f),
            new Vector3(9,-111,-49), new Vector3(29,-108,-48)
        };

        private GameObject MovingPart(string id)
        {
            Transform part = damaged.Find("Veteran_serum_lab/room.shiter.serum_lab/" + id);
            part.SetParent(null,true);
            return part.gameObject;
        }

        private void MakeJobs()
        {
            coils = Block("Jackpot relay", Vector3.zero, Vector3.one * .7f, Color.yellow);
            floodDoor = MovingPart("move.jackpot");
            pipe = MovingPart("move.tiny");
            pipe.transform.position = new Vector3(25,-108,-45);
            floodDoor.transform.position = new Vector3(17,-108,-46);
            // Keep the strike point outside the world collider for the line-of-sight check.
            var spot = Block("Strike here", new Vector3(23.7f,-108,-46),Vector3.one*.55f,Color.yellow);
            spot.transform.SetParent(pipe.transform,true);
            pipeTarget = spot.AddComponent<Targetable>();
            for (int i=0; i<evac.Length; i++)
                evac[i] = Block("Trapped fly",new Vector3(36+2*i,-108,-48),Vector3.one*.65f,Color.white);
            pipeTarget.Hit += _ =>
            {
                if (!BlockInput) run.Exit.StrikePipe(pipeTarget.LastWeight == StrikeWeight.Heavy);
            };
            braceDoor = MovingPart("move.conquer");
            foreach (var obj in new[] { coils, floodDoor, pipe, braceDoor }) obj.SetActive(false);
        }

        private void ShowJobs()
        {
            var jobs = run.Exit;
            bool active = Mission.Passage.HandedOff && !run.Finished;
            int n = jobs.Count;
            coils.SetActive(active && n == 0);
            floodDoor.SetActive(active && n == 0);
            pipe.SetActive(active);
            pipeTarget.gameObject.SetActive(active && n == 1);
            for (int i=0; i<evac.Length; i++)
            {
                evac[i].SetActive(active && (n == 2 || n == 3));
                if (n != 3) continue;
                var queue = new Vector3(39-i*2,-109,-43);
                evac[i].transform.position = Vector3.Lerp(queue,queue+Vector3.right*(4+i*2),
                    Mathf.Clamp01((float)(jobs.Held/VeteranExit.Hold)*1.25f-.2f*i));
            }
            pipe.transform.position = new Vector3(25,n >= 2 ? -112 : -108,-45);
            braceDoor.SetActive(active && n < 4);
            braceDoor.transform.position = new Vector3(41,n == 3 && jobs.Held > 0 ? -103 : -108,-45);
            if (!active) return;
            if (n == 0)
            {
                coils.transform.position = World(VeteranExit.Switches[jobs.Switch]);
                coils.transform.localScale = Vector3.one * (jobs.SafeNow ? .7f : 1.3f);
            }
            for (int i = 0; i < veterans.Length; i++)
                if (!jobs.Joined(i)) veterans[i].position = posts[i];
        }

        private Collider[] squadBlocks;
        private bool VeteranPath(string actor, V from, V to)
        {
            if (Mission.Passage.DoorOpen && !run.Flood.AllowsVeteran(from, to)) return false;
            Vector3 start = World(from), delta = World(to - from);
            var ray = new Ray(start, delta);
            foreach (var block in squadBlocks)
            {
                if (!block.enabled || !block.gameObject.activeInHierarchy) continue;
                var box = block.bounds;
                box.Expand(2 * (.5f + FlightCapsule.Skin));
                // Allow a root caught in the margin by a moving door to back out.
                if (box.Contains(start))
                {
                    if (Vector3.Dot(start - box.center, delta) < 0) return false;
                }
                else if (box.IntersectRay(ray, out float at) && at <= delta.magnitude) return false;
            }
            return true;
        }

        private void MakeHazards()
        {
            gate = Block("Scanner", Mark("scan").position + Vector3.left * 2.6f,
                new Vector3(.2f,8,8), Color.yellow, true);
            ringGate = Block("Wait for all five",new Vector3(46,-108,-44),new Vector3(.2f,8,8),Color.yellow,true);
            portGate = Block("Clear the dry entrance",new Vector3(-103,-14,0),new Vector3(.2f,6,6),Color.yellow,true);
            portGate.SetActive(false);
            var fan = survey.fan;
            Vector3 lo = World(fan.min), hi = World(fan.max);
            Vector3 hub = (hi+lo)*.5f;
            guard = Block("Fan blade",hub,new Vector3(.66f,7.8f,.35f),Color.red);
            var cross = Block("Fan blade",hub,new Vector3(7.8f,.66f,.35f),Color.red);
            cross.transform.SetParent(guard.transform,true);
            signal = Block("Fan signal",hub + new Vector3(0,3.42f,-.9f),new Vector3(2,.58f,.35f),Color.red);
            beacon = signal.AddComponent<Light>();
            beacon.range = 7;
            beacon.intensity = 35;
            water = new Transform[survey.basins.Length];
            for (int i = 0; i < water.Length; i++)
            {
                var basin = survey.basins[i];
                lo = World(basin.low);
                hi = World(basin.high);
                water[i] = Block("Blue water " + i,(hi+lo)*.5f,
                    new Vector3(hi.x-lo.x,.08f,hi.z-lo.z),new Color(.02f,.36f,1)).transform;
            }
        }

        private void ShowHazards()
        {
            portGate.SetActive(run.NeedsAmbush);
            ringGate.SetActive(Mission.Passage.Checkpoint == RescueCheckpoint.Released);
            bool safe = run.Flood.FanClear;
            signal.SetActive(Mission.Passage.DoorOpen);
            guard.SetActive(Mission.Passage.DoorOpen && !safe);
            guard.transform.rotation = Quaternion.Euler(0,0,(float)run.Flood.Phase*260f);
            var color = safe ? Color.green : Color.red;
            if (beacon.color != color)
            {
                beacon.color = color;
                var tint = new MaterialPropertyBlock();
                tint.SetColor("_BaseColor",color);
                tint.SetColor("_Color",color);
                signal.GetComponent<Renderer>().SetPropertyBlock(tint);
            }
            for (int i = 0; i < water.Length; i++)
            {
                var basin = survey.basins[i];
                float y = Mathf.Min(basin.high[1],run.Flood.Level);
                var p = water[i].position;
                water[i].gameObject.SetActive(Mission.Passage.Water != FloodStage.Dry && y >= basin.low[1]);
                water[i].position = new Vector3(p.x,y,p.z);
            }
        }

        private string Objective()
        {
            if (shots.Sealing) return "Pod 05 closing     Backspace   Skip";
            if (Mission.Passage.DoorOpen && !run.Finished &&
                Vector3.Distance(pilot.transform.position,guard.transform.position) < 19)
                return run.Flood.FanClear ? "GO   Cross the fan now" : "STOP   Wait for green";
            if (beat.Playing) return "Breach above the lab!     Backspace   Skip";
            if (run.Finished) return chase != null ? chase.Objective : "All five made it back to the diamond.";
            if (run.NeedsAmbush) return fight.Remaining == 0 ? "Cross the fan. Turn south below the grate to reach the dry entrance." :
                $"Clear the fruit flies with the squad. Right click to call a target.   {fight.Remaining} left";
            if (Mission.Passage.HandedOff && run.Exit.Count < 4)
                return run.Exit.Count switch
                {
                    0 => $"Jackpot   Coil {run.Exit.Switch+1}/3   " + (run.Exit.SafeNow ? "OFF   E at the relay" : "LIVE   Wait"),
                    1 => Vector3.Distance(pilot.transform.position,pipeTarget.transform.position) > 2 ?
                        "Lt. Tiny   Fly right up to the yellow mark on the pipe." :
                        "Lt. Tiny   Face the pipe. Hold left click until charged, then release.",
                    2 => Mission.Passage.Across ? "E   Open the vent for the Scout and evacuees" : "Help the Scout. Slip through the crack.",
                    _ => $"Conquer   DRAFT | I’ve got it!    Hold E beside him   {run.Exit.Held/VeteranExit.Hold:P0}"
                };
            return Mission.Objective switch
            {
                Arrival => "Lead your son through the plank, over the bench and down the seat to the amber bars.",
                Scan => "E   Scan both flies at the gate",
                Briefing => "Land on the command deck. E   Talk to General Fliesenhover",
                Training => drillWon ? "Return to the centre of the drill" :
                    !noticed ? "Fly into the training ring" : $"Bandito drill   Wave {fight.Wave}   {fight.Remaining} left",
                Ceremony => "Report to the serum lab. Assemble in front of pod 05.",
                Seal => escort.AtMark ? "E   Get your son into pod 05!" : "Wait for your son beside pod 05.",
                Extract => "E   Signal the Scout to open the sealed pod",
                Release => Mission.Passage.Across ? "E   Activate the far switch" : "Slip through the narrow crack in the door.",
                Reunion => "Regroup with all four veterans at the lift.",
                _ => "Fly east through the dry port, rise through the seat and leave through the plank gap."
            };
        }

        private GUIStyle style;
        private void Panel(Rect rect, string text)
        {
            GUI.color = new Color(.025f,.06f,.09f,.91f);
            GUI.DrawTexture(rect,Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(rect.x+10,rect.y+5,rect.width-20,rect.height-10),text,style);
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            style ??= new GUIStyle(GUI.skin.label) { wordWrap = true, alignment = TextAnchor.MiddleLeft };
            style.normal.textColor = Color.white;
            style.fontSize = Mathf.Clamp(Screen.height / 45,14,28);
            Matrix4x4 old = GUI.matrix;
            Color color = GUI.color;
            GUI.matrix = Matrix4x4.identity;
            try
            {
                float width = Mathf.Min(Screen.width-32,950);
                if (failure != null)
                {
                    Panel(new Rect(16,16,width,170), "Save unavailable   " + failure +
                        (ready ? "\nR   Try saving again     N   Archive old files and save current progress" :
                            "\nN   Archive damaged files and start a new game"));
                    return;
                }
                if (!ready) return;
                if (menu)
                {
                    var p = run.Progress;
                    Panel(new Rect(Screen.width*.53f,Screen.height*.12f,Screen.width*.44f,Screen.height*.45f),
                        $"Training points   {p.Points}\nPress a number to spend one point\n\n" +
                        $"1    Stealth        {p.Rank(Talent.Stealth)} / 2\n2    Strength     {p.Rank(Talent.Strength)} / 2\n" +
                        $"3    Toughness   {p.Rank(Talent.Toughness)} / 2\n\nM    Resume");
                    return;
                }
                if (shots.Ending) { shots.DrawEnding(); return; }
                shots.DrawGlass();
                string who = Mission.Pilot == RescueMission.Dad ? "DAD" : "KID";
                string hint = paused ? "Click to resume" : "M   Skills     R   Retry";
                Panel(new Rect(16,16,width,style.fontSize*5), $"{who}     {hint}\n{Objective()}");
                if (Mission.Step == OpeningStep.Sealed && !shots.Sealing)
                {
                    GUI.color = new Color(.02f,.32f,.8f,.4f);
                    GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);
                    GUI.color = Color.white;
                }
                var line = run.Dialogue.Current;
                if (line.HasValue)
                {
                    string speaker = line.Value.Speaker.Replace("actor.","").Replace("veteran_04","Scout").Replace('_',' ');
                    Panel(new Rect(16,Screen.height-style.fontSize*6-16,width,style.fontSize*6),
                        $"{speaker.ToUpperInvariant()}     Enter   Next     Backspace   Skip\n{line.Value.Text}");
                }
                if (shots.Sealing || shots.Briefing || shots.Waking || Mission.Pilot == null || Camera.main == null) return;
                if (run.Finished ? chase == null || chase.Complete : path == null) return;
                Vector3 aim = run.Finished ? chase.Target : path[waypoint];
                if (Mission.Passage.HandedOff)
                {
                    if (run.Exit.Count == 0) aim = coils.transform.position;
                    if (run.Exit.Count == 1) aim = pilot.transform.position.x < -7 ? new Vector3(-7,-108,-45) : World(VeteranExit.Strike);
                    if (run.Exit.Count == 3) aim = World(VeteranExit.Brace);
                }
                Vector3 local = Camera.main.transform.InverseTransformPoint(aim);
                var point = Camera.main.WorldToScreenPoint(aim);
                float x = point.z <= 0 ? (local.x < 0 ? 0 : Screen.width) : point.x;
                float y = point.z <= 0 ? Screen.height*.5f : Screen.height-point.y;
                string arrow = point.z <= 0 ? "Turn " : "+ ";
                Panel(new Rect(Mathf.Clamp(x-58,8,Screen.width-124),Mathf.Clamp(y-20,40+style.fontSize*5,
                    Screen.height-64),116,style.fontSize*2+8),arrow+Vector3.Distance(aim,pilot.transform.position).ToString("0.0"));
            }
            finally { GUI.matrix = old; GUI.color = color; }
        }
    }
}
