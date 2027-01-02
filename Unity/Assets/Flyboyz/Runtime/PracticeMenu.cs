using Flyboyz.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Flyboyz.Runtime
{
    // Training only. No save path, preferences or story objects.
    [DisallowMultipleComponent]
    public sealed class PracticeMenu : MonoBehaviour
    {
        private FlightController pilot;
        private TargetLock targeting;
        private SparringDefense defense;
        private PilotWeaponry gear;
        private BanditoEncounter combat;
        private MothEncounter moths;
        private SquadSupport support;
        private SquadFollow follow;
        private PracticeEnemy[] partners;
        private Transform centre;
        private readonly Transform[] team = new Transform[4];
        private Vector3 start;
        private Bounds room;
        private bool shown = true, visible, won;
        private int mode;
        public bool CurtainRound => mode == 2;
        public Vector3 CurtainStart => start + Vector3.forward * 16;
        private PracticeWalker walker;
        private static readonly string[] Names = { "Partners", "Fruit flies", "Moth Assassins", "Squad vs Banditos", "Stiltz" };

        public void Bind(Bounds bounds, Vector3 entry, PracticeEnemy[] originals)
        {
            pilot = GetComponent<FlightController>();
            targeting = GetComponent<TargetLock>();
            defense = GetComponent<SparringDefense>();
            defense.PracticeHealth(PilotPreferences.HealthOr(defense.HealthEnabled), () => StartRound(mode));
            room = bounds;
            start = entry;
            partners = originals;
            var sandbox = new CampaignProgress();
            gear = gameObject.AddComponent<PilotWeaponry>();
            gear.Bind(sandbox, null);
            gear.Teach(Weapon.Staff);
            gear.Teach(Weapon.Pebble);
            gear.Teach(Weapon.Reel);
            gear.Teach(Weapon.Needle);
            gear.Teach(Weapon.Nunchucks);
            combat = gameObject.AddComponent<BanditoEncounter>();
            moths = gameObject.AddComponent<MothEncounter>();
            support = gameObject.AddComponent<SquadSupport>();
            support.enabled = false;
            follow = GetComponent<SquadFollow>();
            follow.enabled = false;
            centre = new GameObject("Practice curtain").transform;
            centre.position = room.center;
            centre.rotation = Quaternion.Euler(0, 180, 0);
            for (int i = 0; i < partners.Length; i++)
                partners[i].ReelWeight = (ReelWeight)(i % 3);
            for (int i = 0; i < team.Length; i++)
            {
                var ally = GameObject.CreatePrimitive(PrimitiveType.Cube);
                ally.name = ((Veteran)i).ToString();
                ally.GetComponent<Collider>().enabled = false;
                ally.transform.localScale = new Vector3(.65f, .8f, .6f);
                ally.transform.SetParent(centre, true);
                ally.SetActive(false);
                team[i] = ally.transform;
            }
            combat.FightCleared += Win;
            moths.FightCleared += Win;
            pilot.PoseReset += ResetTeam;
        }

        private void Win() => won = true;
        private void OnDestroy()
        {
            if (pilot != null) pilot.PoseReset -= ResetTeam;
            if (centre != null) Destroy(centre.gameObject);
        }

        private void ResetTeam()
        {
            if (mode != 3) return;
            for (int i = 0; i < team.Length; ++i)
                team[i].position = room.center + new Vector3(i * 2 - 3, 0, -9);
        }

        public void StartRound(int choice)
        {
            if ((uint)choice >= Names.Length) throw new System.ArgumentOutOfRangeException(nameof(choice));
            targeting.Clear();
            defense.Suspend();
            combat.StopFight();
            moths.StopFight();
            support.enabled = follow.enabled = false;
            mode = choice;
            centre.position = CurtainRound ? start + Vector3.forward * 12 : room.center;
            if (walker) { walker.gameObject.SetActive(false); Destroy(walker.gameObject); }
            if (mode == 4)
            {
                gear.Select(Weapon.Reel);
                var root = new GameObject("Stiltz practice");
                root.transform.SetParent(centre,true);
                walker = root.AddComponent<PracticeWalker>();
                walker.Begin(pilot,room);
                walker.Cleared += Win;
            }
            won = false;
            foreach (var ally in team) ally.gameObject.SetActive(mode == 3);
            foreach (var partner in partners) partner.gameObject.SetActive(mode == 0);
            pilot.RequestSpawn(CurtainRound ? CurtainStart : start);
            if (mode == 1) combat.BeginSwarm(room);
            if (mode == 2) moths.Begin(room, centre);
            if (mode == 3)
            {
                ResetTeam();
                follow.enabled = support.enabled = true;
                support.Begin(team);
                var p = room.center;
                combat.Begin(room, new[] { p + Vector3.left * 4, p, p + Vector3.right * 4,
                    p + Vector3.forward * 4 }, 3);
            }
        }

        public void Read(InputActionMap gameplay)
        {
            if (!visible && !room.Contains(transform.position)) return;
            visible = true;
            if (mode == 0 && partners.Length > 0)
            {
                won = true;
                foreach (var partner in partners)
                    if (!partner.IsKnockedOut) { won = false; break; }
            }
            gear.Read(gameplay);
            var k = Keyboard.current;
            if (k == null) return;
            if (k.f1Key.wasPressedThisFrame) shown = !shown;
            if (k.f2Key.wasPressedThisFrame) StartRound(0);
            else if (k.f3Key.wasPressedThisFrame) StartRound(1);
            else if (k.f4Key.wasPressedThisFrame) StartRound(2);
            else if (k.f5Key.wasPressedThisFrame) StartRound(3);
            else if (k.f8Key.wasPressedThisFrame) StartRound(4);
            else if (k.rKey.wasPressedThisFrame && won) StartRound(mode);
            if (k.f6Key.wasPressedThisFrame) defense.PracticeHealth(!defense.HealthEnabled, () => StartRound(mode));
            if (k.f7Key.wasPressedThisFrame) defense.DetectionEnabled = !defense.DetectionEnabled;
            if (mode == 3 && targeting.Current && support.State(Veteran.Second) == Duty.Following)
                support.Fight(Veteran.Second, targeting.Current);
        }

        private void OnGUI()
        {
            if (!visible) return;
            var box = new Rect(14, Screen.height - (shown ? 238 : 46), 365, shown ? 224 : 32);
            GUI.Box(box, "");
            string title = $"F1   PRACTICE    /    {Names[mode]}    /    {(won ? "Clear!" : gear.Selected.ToString())}";
            string text = shown ? title + "\nF2   Partners            F3   Fruit flies\nF4   Moth Assassins    F5   Fight with squad" +
                $"\nF6   Health {(defense.HealthEnabled ? "on" : "off")}           F7   Detection {(defense.DetectionEnabled ? "on" : "off")}" +
                "\n1   Fists     2   Staff     3   Pebble     4   Fly paper\n5   Needle    6   Nunchucks\nReel   Click enemy, then wall or other foe\nPartners   Light / equal / heavy\nLeft click   Strike / hold for heavy    Space   Dodge" +
                "\nRight click   Lock / call squad     R   Retry\nLock + left Ctrl   Break moths    F8   Stiltz" : title;
            GUI.Label(new Rect(box.x + 10, box.y + 5, box.width - 12, box.height - 5), text);
        }
    }
}
