using Flyboyz.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using V = System.Numerics.Vector3;

namespace Flyboyz.Runtime
{
    [DisallowMultipleComponent, RequireComponent(typeof(SparringDefense))]
    public sealed class AtticDirector : MonoBehaviour
    {
        [SerializeField] private Transform bed, mother, exit, entry;
        [SerializeField] private Bounds room;
        private readonly AtticMission mission = new AtticMission();
        private FlightController pilot;
        private SparringDefense defense;
        private PilotWeaponry gear;
        private Transform visual;
        private readonly GameObject[] bodies = new GameObject[AtticMission.Count];
        private readonly PracticeEnemy[] foes = new PracticeEnemy[AtticMission.Count];
        private Light lamp;
        private float brightness;
        private EnemyGroup<PracticeEnemy> group;
        public AtticStep Step => mission.Step;
        private static V Point(Vector3 p) => new V(p.x,p.y,p.z);

        public void Configure(Transform pillow, Transform mom, Transform doorway, Transform beam, Bounds arena)
        {
            bed = pillow;
            mother = mom;
            exit = doorway;
            entry = beam;
            room = arena;
        }

        private void OnEnable()
        {
            pilot = GetComponent<FlightController>();
            defense = GetComponent<SparringDefense>();
            visual = transform.Find("PresentationRoot/Visual");
            pilot.PoseReset += Restore;
            var fixture = bed.parent ? bed.parent.Find("Lamp") : null;
            lamp = fixture ? fixture.GetComponent<Light>() : null;
            if (lamp) brightness = lamp.intensity;
            if (StoryPlayer.Active != null)
            {
                if (!TryGetComponent(out gear)) gear = gameObject.AddComponent<PilotWeaponry>();
                gear.Bind(StoryPlayer.Active.Ledger, StoryPlayer.Active.Save);
                if (StoryPlayer.Active.Ledger.HasSeen(AtticMission.Home))
                {
                    mission.Dialogue.Skip();
                    mission.Tick(0, false, false);
                    mother.gameObject.SetActive(false);
                    pilot.RequestSpawn(bed.position);
                }
            }
        }

        private void OnDisable()
        {
            if (pilot != null) pilot.PoseReset -= Restore;
            mission.Retry();
            Cleanup();
        }

        private void Restore()
        {
            if (Step != AtticStep.Duel) return;
            mission.Retry();
            Cleanup();
        }

        // Called before ordinary input. On the decisive frame pass Evade through to
        // SparringDefense, so success really moves the kid in the requested direction.
        public bool Controls(bool paused, bool evadePressed, InputActionMap gameplay = null)
        {
            if (paused) return Step != AtticStep.Duel;
            var keys = Keyboard.current;
            if (mission.Dialogue.Current.HasValue && keys != null)
            {
                if (keys.enterKey.wasPressedThisFrame) mission.Dialogue.Advance();
                else if (keys.backspaceKey.wasPressedThisFrame) mission.Dialogue.Skip();
            }
            var before = Step;
            mission.Tick(Time.deltaTime, false, evadePressed);
            if (before == AtticStep.Home && Step == AtticStep.Rest &&
                StoryPlayer.Active?.Ledger.MarkOnce(AtticMission.Home) == true) StoryPlayer.Active.Save();
            if (Step == AtticStep.Rest && mother.gameObject.activeSelf)
            {
                mother.position = Vector3.MoveTowards(mother.position, exit.position, 12 * Time.deltaTime);
                if (mother.position == exit.position) mother.gameObject.SetActive(false);
            }
            if (Step == AtticStep.Warning && before != Step)
            {
                mother.gameObject.SetActive(false);
                Eclipse();
            }
            if (before == AtticStep.Warning && Step == AtticStep.Rest)
            {
                StoryPlayer.Active?.Stats.Retry();
                Cleanup();
                pilot.RequestSpawn(bed.position);
            }
            if (Step == AtticStep.Warning || (Step == AtticStep.Duel && before == AtticStep.Warning))
            {
                Vector3 attack = bed.position + bed.forward * 2.3f;
                var spider = bodies[AtticMission.Spider].transform;
                spider.position = Vector3.Lerp(entry.position, attack, mission.Dive);
                spider.LookAt(bed.position);
                if (Step == AtticStep.Duel) Fight();
            }
            if (Step == AtticStep.Duel && gear != null) gear.Read(gameplay);
            if (Step == AtticStep.Complete) StoryPlayer.Active?.Finish(StoryChapter.Attic);
            return Step != AtticStep.Duel;
        }

        private void Eclipse()
        {
            // The same wing span and overlapping column spacing as the practice eclipse.
            for (int i=0; i<AtticMission.Moths; i++)
            {
                var mark = entry.position + bed.right * ((i-.5f)*MothEclipse.Spacing) + Vector3.up*1.6f;
                bodies[i] = MothEncounter.CreateVisual(gameObject.scene, i+1, mark,
                    Quaternion.LookRotation(bed.position-mark));
            }
            if (lamp) lamp.intensity = brightness * .12f;
            var spider = new GameObject("Attic spider");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(spider, gameObject.scene);
            bodies[AtticMission.Spider] = spider;
            void Part(string name, PrimitiveType mesh, Color color, Vector3 offset, Vector3 scale, float angle = 0)
            {
                var piece = FlightPrimitive.Make(mesh, color);
                piece.name = name;
                piece.GetComponent<Collider>().enabled = false;
                piece.transform.SetParent(spider.transform,false);
                piece.transform.localPosition = offset;
                piece.transform.localScale = scale;
                piece.transform.localRotation = Quaternion.Euler(0,angle,0);
            }
            var shell = new Color(.29f,.13f,.38f);
            Part("Abdomen",PrimitiveType.Sphere,shell,Vector3.back*.22f,new Vector3(.75f,.65f,.88f));
            Part("Head",PrimitiveType.Sphere,shell,Vector3.forward*.27f,Vector3.one*.53f);
            for (int side=-1;side<=1;side+=2)
            {
                Part("Eye",PrimitiveType.Sphere,Color.red,new Vector3(.12f*side,.07f,.48f),Vector3.one*.14f);
                for (int i=0;i<4;i++)
                    Part("Leg",PrimitiveType.Cube,shell,new Vector3(.5f*side,-.09f,(i-1.5f)*.24f),
                        new Vector3(.83f,.09f,.09f),side*(1.5f-i)*18);
            }
        }

        private void Fight()
        {
            group = new EnemyGroup<PracticeEnemy>(Point(room.min), Point(room.max), MothEclipse.RetreatSeconds);
            defense.EnterGroup(group, room);
            defense.BindHealth(StoryPlayer.Active?.Ledger, () => { StoryPlayer.Active?.Stats.Retry(); pilot.RequestSpawn(bed.position); });
            for (int i=0; i<bodies.Length; i++)
            {
                var body = bodies[i];
                if (i != AtticMission.Spider)
                    body.transform.Find("Wings").localScale = new Vector3(.43f,.19f,1);
                var enemy = body.AddComponent<PracticeEnemy>();
                foes[i] = enemy;
                enemy.Configure(pilot, body.transform.position);
                group.Join(enemy);
                enemy.Hit += (_, __) => group?.Hurt(enemy, pilot.EnemyTime);
            }
        }

        private void LateUpdate()
        {
            if (visual && Step == AtticStep.Rest)
                visual.rotation = bed.rotation * Quaternion.Euler(0,0,80);
            if (Step != AtticStep.Duel) return;
            for (int i=0; i<foes.Length; i++)
            {
                if (foes[i] && (!foes[i].IsKnockedOut || foes[i].IsThrown)) continue;
                if (bodies[i]) bodies[i].SetActive(false);
                mission.AssassinDown(i);
            }
            if (lamp && (!bodies[0] || !bodies[0].activeSelf) && (!bodies[1] || !bodies[1].activeSelf)) lamp.intensity = brightness;
            if (Step != AtticStep.Departure) return;
            GetComponent<TargetLock>().Clear();
            Cleanup();
        }

        private void Cleanup()
        {
            if (lamp) lamp.intensity = brightness;
            if (group != null && defense) defense.ExitGroup(group);
            group = null;
            for (int i=0; i<bodies.Length; i++)
            {
                if (bodies[i]) { bodies[i].SetActive(false); Destroy(bodies[i]); }
                bodies[i] = null;
                foes[i] = null;
            }
        }

        private void OnGUI()
        {
            if (Step == AtticStep.Warning || (Step == AtticStep.Duel &&
                ((bodies[0] && bodies[0].activeSelf) || (bodies[1] && bodies[1].activeSelf))))
            {
                Color prior = GUI.color;
                GUI.color = new Color(.02f,.01f,.08f,Step == AtticStep.Warning ? .53f : .24f);
                GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);
                GUI.color = prior;
            }
            var line = mission.Dialogue.Current;
            if (line.HasValue)
            {
                string who = line.Value.Speaker == AtticMission.Mom ? "MOM" : "KID";
                HudPanel.Dialogue(
                    $"{who}     Enter   Next     Backspace   Skip\n{line.Value.Text}");
            }
            else if (Step == AtticStep.Warning)
            {
                var style = new GUIStyle(GUI.skin.box) { fontSize = 26, fontStyle = FontStyle.Bold };
                GUI.Box(new Rect(0, Screen.height * .2f, Screen.width, 54), "SPACE    DODGE!", style);
                Color previous = GUI.color;
                GUI.color = Color.yellow;
                GUI.DrawTexture(new Rect(0, Screen.height * .2f + 54, Screen.width * (1 - mission.Dive), 7),
                    Texture2D.whiteTexture);
                GUI.color = previous;
            }
            else if (Step == AtticStep.Duel || Step == AtticStep.Complete)
                GUI.Box(new Rect(16,16,300,35), Step == AtticStep.Duel ? $"Moths and spider   {mission.Remaining} left" : "Return to the safehouse");
        }
    }
}
