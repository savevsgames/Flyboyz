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
        private GameObject moth;
        private PracticeEnemy enemy;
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
            if (StoryPlayer.Active != null)
            {
                if (!TryGetComponent(out gear)) gear = gameObject.AddComponent<PilotWeaponry>();
                gear.Bind(StoryPlayer.Active.Ledger, StoryPlayer.Active.Save);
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
            if (Step == AtticStep.Rest && mother.gameObject.activeSelf)
            {
                mother.position = Vector3.MoveTowards(mother.position, exit.position, 12 * Time.deltaTime);
                if (mother.position == exit.position) mother.gameObject.SetActive(false);
            }
            if (Step == AtticStep.Warning && before != Step)
            {
                mother.gameObject.SetActive(false);
                moth = MothEncounter.CreateVisual(gameObject.scene, 1, entry.position, entry.rotation);
                moth.transform.Find("Wings").localScale = new Vector3(.43f,.19f,1);
            }
            if (before == AtticStep.Warning && Step == AtticStep.Rest)
            {
                Cleanup();
                pilot.RequestSpawn(bed.position);
            }
            if (Step == AtticStep.Warning || (Step == AtticStep.Duel && before == AtticStep.Warning))
            {
                Vector3 attack = bed.position + bed.forward * 2.3f;
                moth.transform.position = Vector3.Lerp(entry.position, attack, mission.Dive);
                moth.transform.LookAt(bed.position);
                if (Step == AtticStep.Duel) Fight();
            }
            if (Step == AtticStep.Duel && gear != null) gear.Read(gameplay);
            if (Step == AtticStep.Complete) StoryPlayer.Active?.Finish(StoryChapter.Attic);
            return Step != AtticStep.Duel;
        }

        private void Fight()
        {
            group = new EnemyGroup<PracticeEnemy>(Point(room.min), Point(room.max), MothEclipse.RetreatSeconds);
            defense.EnterGroup(group, room);
            defense.BindHealth(StoryPlayer.Active?.Ledger, () => pilot.RequestSpawn(bed.position));
            enemy = moth.AddComponent<PracticeEnemy>();
            enemy.Configure(pilot, moth.transform.position);
            group.Join(enemy);
            enemy.Hit += Hurt;
        }

        private void Hurt(StrikeKind kind, Vector3 direction) => group.Hurt(enemy, pilot.EnemyTime);

        private void LateUpdate()
        {
            if (visual && Step == AtticStep.Rest)
                visual.rotation = bed.rotation * Quaternion.Euler(0,0,80);
            if (Step != AtticStep.Duel || !enemy || !enemy.IsKnockedOut || enemy.IsThrown) return;
            mission.AssassinDown();
            GetComponent<TargetLock>().Clear();
            Cleanup();
        }

        private void Cleanup()
        {
            if (enemy) enemy.Hit -= Hurt;
            if (group != null && defense) defense.ExitGroup(group);
            group = null;
            enemy = null;
            if (moth) { moth.SetActive(false); Destroy(moth); }
            moth = null;
        }

        private void OnGUI()
        {
            var line = mission.Dialogue.Current;
            if (line.HasValue)
            {
                string who = line.Value.Speaker == AtticMission.Mom ? "MOM" : "KID";
                var style = new GUIStyle(GUI.skin.box) { wordWrap = true, fontSize = 18 };
                GUI.Box(new Rect(20, Screen.height - 124, Screen.width - 40, 104),
                    $"{who}     Enter   Next     Backspace   Skip\n{line.Value.Text}", style);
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
                GUI.Box(new Rect(16,16,300,35), Step == AtticStep.Duel ? "Defeat the Moth Assassin" : "Return to the safehouse");
        }
    }
}
