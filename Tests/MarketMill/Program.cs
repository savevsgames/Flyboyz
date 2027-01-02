using System;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text.Json;
using Flyboyz.Core;

static void Check(bool value, string reason)
{
    if (!value) throw new Exception(reason);
}
static Vector3 Vec(JsonElement p) => new Vector3(p[0].GetSingle(),p[1].GetSingle(),p[2].GetSingle());

using var survey = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "MillStudy.json")));
var room = survey.RootElement.GetProperty("rooms")[0];
var marks = room.GetProperty("markers").EnumerateArray().ToDictionary(m => m.GetProperty("key").GetString());
var parts = room.GetProperty("parts").EnumerateArray().ToDictionary(m => m.GetProperty("key").GetString());
Vector3 Mark(string id) => Vec(marks[id].GetProperty("centre"));
var flow = parts["bypass.flow"];
var lip = Vec(flow.GetProperty("centre")) + Vec(flow.GetProperty("size")) * new Vector3(-.5f,4f/9f,0);
var mission = new MillMission(Mark, lip);
mission.Reset(true);
Check(mission.Step == MillStep.Climb && mission.Diverted == 1, "resume at switch");
mission.Reset();
Check(mission.Line.Contains("Fruit flies") && mission.Line.Contains("ants") && mission.Line.Contains("Cut the feed. Starve the army."), "DRAFT mill briefing");

bool Clear(Vector3 a, Vector3 b, float radius = 0)
{
    foreach (var box in parts.Values)
    {
        if (!box.GetProperty("solid").GetBoolean()) continue;
        Vector3 c = Vec(box.GetProperty("centre")), half = Vec(box.GetProperty("size")) / 2 + Vector3.One * radius;
        int count = Math.Max(1, (int)Math.Ceiling(Vector3.Distance(a,b) * 25));
        for (int i = 0; i <= count; ++i)
        {
            var d = Vector3.Abs(Vector3.Lerp(a,b,i / (float)count) - c);
            if (d.X <= half.X && d.Y <= half.Y && d.Z <= half.Z) return false;
        }
    }
    return true;
}

var kit = new WeaponKit(new CampaignProgress());
Check(kit.Teach(Weapon.Staff) && kit.Teach(Weapon.Pebble) && kit.Teach(Weapon.Reel), "Jackpot loadout");
foreach (int guard in new[] { 0, 1 })
{
    string key = "watch." + guard;
    Vector3 eye = Mark(key), forward = Vec(marks[key].GetProperty("forward"));
    Vector3 rush = Mark("open." + guard);
    Vector3 low = guard == 0 ? (Mark("low.2") + Mark("low.3")) * .5f : mission.Cover;
    var watch = new EnemyAwareness();
    DetectionCue Sense(Vector3 at) => EnemyAwareness.Sense(at-eye,forward,20,!Clear(eye,at),1);
    Check(Sense(low) == DetectionCue.None && !Clear(eye,low), "concealed lane " + key);
    Check(Sense(rush) == DetectionCue.Sight, "exposed lane " + key);
    watch.Step(Sense(rush), .1);
    Check(!watch.Alert, "warning before engagement");
    watch.Step(Sense(rush), EnemyAwareness.WarningSeconds);
    Check(watch.Alert, "guard engages");
    watch.Step(Sense(low), .1);
    Check(!watch.Alert, "screen breaks engagement");
    Check(kit.Select(Weapon.Pebble) && Vector3.Distance(eye,rush) <= WeaponRow.For(kit.Current).Reach,
        "pebble within range");
    Check(kit.Select(Weapon.Reel) && Vector3.Distance(eye,rush) <= WeaponRow.For(kit.Current).Reach,
        "reel within range");
    var reel = new FlyPaperReel();
    Check(reel.Snare(MillMission.GuardWeight(guard)), "snare the guard");
    reel.Step(rush-eye, .5f, out var drift, out var tow);
    Check(guard == 0 ? drift.Y < 0 && tow == Vector3.Zero : tow.X > 0 && drift.Z != 0,
        "light guard drops and heavy guard pulls");
    Check(reel.Hook() && reel.Loaded, "hook releases pilot and reloads");
    reel.Step(rush-eye, .1f, out _, out tow);
    Check(tow == Vector3.Zero, "hooking stops tow");

}

foreach (int hz in new[] { 30, 60, 144 })
foreach (bool exposed in new[] { false, true })
{
    mission.Reset();
    Vector3 at = mission.Start;
    void Step(Vector3 p, bool interact = false, bool clear = true, Vector3? face = null)
    {
        mission.Tick(p, 1d/hz, interact, clear, p, face ?? Vector3.UnitZ);
        Check(mission.Line.StartsWith("DRAFT"), "unmarked story line");
        at = p;
    }
    void Travel(Vector3 end)
    {
        Vector3 start = at;
        Check(Clear(start, end, .54f), $"clear planned line {start} to {end}");
        int ticks = (int)Math.Ceiling(Vector3.Distance(start,end) / 40 * hz);
        for (int n = 1; n <= ticks; ++n) Step(Vector3.Lerp(start,end,n/(float)ticks));
    }

    Step(mission.Gate,true);
    Step(mission.Start);
    foreach (int i in Enumerable.Range(1, exposed ? 2 : 5)) Travel(Mark((exposed ? "rush." : "low.") + i));
    Step(mission.Switch,true,false);
    Step(mission.Switch);
    Check(mission.Step == MillStep.Divert, "no early exit, no remote or occluded switch");
    Step(mission.Switch,true);
    var alarm = new EnemyAwareness();
    for (int n = 0; n < hz * 2; ++n)
    {
        alarm.Struck();
        alarm.Step(DetectionCue.None, 1d/hz);
        Step(mission.Switch);
    }
    Check(alarm.Alert, "alarm brings a hidden guard");
    var window = new AttackWindow();
    Check(window.Step(0, alarm.Alert, GuardState.None, false) == AttackOutcome.Warning, "alarm warning");
    if (window.Step(1, alarm.Alert, GuardState.None, false) == AttackOutcome.Hit) mission.Hit();
    float paused = mission.Diverted;
    Step(mission.Start);
    Step(mission.Switch,false,false);
    Check(mission.Diverted == paused && Math.Abs(paused - .2f) < .001, "damage and leaving delay the switch");
    for (int n = 0; n < hz * 5; ++n) Step(mission.Switch);
    Check(mission.Stopped && !mission.SawBypass, "carts stopped");
    Vector3 climb = mission.Goal;
    Travel(climb);
    Travel(mission.Handle);
    Check(mission.Step == MillStep.Reveal, "first fitting");
    Travel(Mark("low.8"));
    Step(mission.Reveal + Vector3.Normalize(at - mission.Reveal)*4.3f,false,false);
    Check(mission.Step == MillStep.Reveal && mission.Goal == mission.Reveal,"hidden behind funnel");
    Travel(mission.Reveal);
    Check(mission.Step == MillStep.Aim, "reveal mark");
    Vector3 look = Vector3.Normalize(lip - at);
    Step(at,false,true,-look);
    Step(at,false,false,look);
    Check(!mission.SawBypass && Clear(at,lip), "reveal requires clear view and correct heading");
    Check(mission.Step == MillStep.Reveal, "lost camera sightline");
    Step(at,false,true,look);
    Check(mission.Step == MillStep.Aim, "visible again");
    Step(at,false,true,look);
    Check(mission.SawBypass && mission.Stopped, "second chute exposed");
    Travel(mission.Cross);
    Check(mission.Step == MillStep.Yard, "overhead ring");
    Travel(Mark("low.10"));
    Travel(Mark(exposed ? "rush.8" : "low.11"));
    Travel(exposed ? mission.Rush : mission.Cover);
    if (!exposed)
    {
        Check(mission.Step == MillStep.ClearScreen, "cover follows the striped side");
        Travel(Mark("low.12"));
        Travel(Mark("low.13"));
    }
    Check(mission.Step == MillStep.Rejoin, "yard route");
    Travel(Mark("rush.10"));
    Check(mission.Step == MillStep.Leave, "reach the gate from below");
    Step(mission.Gate + Vector3.UnitX * 20);
    Check(!mission.Complete, "bypassing gate cannot finish");
    Step(Mark("flight.6"));
    Step(mission.Gate + Vector3.UnitZ * 4);
    Check(mission.Complete, "swept forward exit");
    mission.Reset();
    Check(mission.Step == MillStep.Divert && !mission.Stopped && !mission.SawBypass && mission.Diverted == 0, "clean retry");
}
Console.WriteLine("R1 guard detection and reel weights, diversion, impact penalty, viewing, two routes, gate and retry passed at 30/60/144 Hz.");
