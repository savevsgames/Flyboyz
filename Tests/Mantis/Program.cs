using System;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text.Json;
using Flyboyz.Core;

static void Check(bool ok, string message)
{
    if (!ok) throw new Exception(message);
}
using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "JanuarySites.json")));
var duel = json.RootElement.GetProperty("rooms").EnumerateArray().Single(r =>
    r.GetProperty("key").GetString() == "room.shiter.study_duel");
static Vector3 V(JsonElement p) => new Vector3(p[0].GetSingle(),p[1].GetSingle(),p[2].GetSingle());
var marks = duel.GetProperty("markers").EnumerateArray().ToDictionary(
    m => m.GetProperty("key").GetString(), m => V(m.GetProperty("centre")));
var fight = new MantisDuel(id => marks[id]);
Check(fight.Entry == marks["club.view"] && fight.Position == marks["flight.3"], "outside the burning club");
Check(Vector3.Distance(fight.Position, fight.Entry) > TargetSelection.Acquire, "fly closer before lock");
var path = new[] {fight.Entry, fight.Position, marks["flight.4"], marks["retreat"], marks["flight.5"]};
for (int i=1; i<path.Length; i++)
foreach (var box in duel.GetProperty("parts").EnumerateArray().Where(p => p.GetProperty("solid").GetBoolean()))
{
    var center = V(box.GetProperty("centre"));
    var bound = V(box.GetProperty("size"))/2 + Vector3.One;
    for (int k=0; k<=400; ++k)
    {
        var d = Vector3.Abs(Vector3.Lerp(path[i-1],path[i],k/400f) - center);
        Check(d.X > bound.X || d.Y > bound.Y || d.Z > bound.Z, "clear route through split rocks");
    }
}
void Step(double dt, float range = 1.5f, GuardState guard = GuardState.None) =>
    fight.Tick(dt,range,true,guard,false);
void Light() => fight.Strike(StrikeWeight.Light, StrikeZone.None, 1.5f);
void ThroughFirst()
{
    fight.Reset();
    Step(.01, 6);
    Step(MantisDuel.Swing, 6);
    Light();
    Step(3);
    Check(fight.Phase == MantisPhase.Reach && fight.Position == marks["flight.4"], "reach phase");
}
void ThroughSecond()
{
    ThroughFirst();
    Step(.01, 11);
    Step(MantisDuel.Swing, 11);
    Light();
    Step(2);
    Check(fight.Phase == MantisPhase.Redirect && fight.Position == marks["retreat"], "last stand");
}
fight.Tick(1, 1, false, GuardState.None, false);
Check(fight.Beat == MantisBeat.Waiting, "no warnings through cover");
for (int i=0; i<MantisDuel.Chances; ++i)
{
    Step(.01);
    Light();
    Light();
    Check(fight.Lives == MantisDuel.Chances-i-1, "counter once per punish");
    Step(1);
}
Check(fight.Phase == MantisPhase.Lost, "spam loses");
ThroughFirst();
Step(.01);
Step(MantisDuel.Swing, 1, GuardState.Block);
Check(fight.Beat == MantisBeat.Counter, "cannot camp inside first sweep");
ThroughFirst();
Step(.01, 9);
Step(MantisDuel.Swing, 8, GuardState.Block);
Check(fight.Beat == MantisBeat.Opening, "block outside elbow");
Step(MantisDuel.Gap, 2);
Check(fight.Beat == MantisBeat.Counter, "second sweep connects");
ThroughSecond();
Step(.01);
Step(MantisDuel.Swing, 2, GuardState.Block);
Check(fight.Beat == MantisBeat.Rest, "held block cannot redirect");
foreach (var weight in new[] {StrikeWeight.Light, StrikeWeight.Heavy})
{
    ThroughSecond();
    Step(.01);
    Step(MantisDuel.Swing, 1.5f, GuardState.Parry);
    fight.Strike(weight, weight == StrikeWeight.Light ? StrikeZone.High : StrikeZone.Middle, 1.5f);
    Check(!fight.EyeDark && fight.Beat == MantisBeat.Counter, "both strength and aim needed");
}
foreach (int hz in new[] {30,60,144})
{
    double dt = 1d/hz;
    fight.Reset();
    void Until(MantisBeat beat, float gap)
    {
        for (int frame=0; frame<4*hz && fight.Beat!=beat; ++frame) Step(dt,gap);
        Check(fight.Beat == beat, "missed " + beat);
    }
    foreach (float from in new[] {6f, 11f})
    {
        Until(MantisBeat.Opening, from);
        double time = (from-1.5f)/FlightTuning.Precise.Cruise + .2;
        for (int i=0; i<time*hz; ++i) Step(dt, Math.Max(1.5f, from-i*FlightTuning.Precise.Cruise/hz));
        Light();
        Until(MantisBeat.Waiting, 10);
    }
    var guard = new GuardWindow();
    Until(MantisBeat.Windup,1.5f);
    bool pressed = false;
    for (int i=0; i<2*hz && fight.Beat == MantisBeat.Windup; ++i)
    {
        bool parry = !pressed && fight.Left <= .18;
        pressed |= parry;
        Step(dt,1.5f,guard.Step(i*dt,true,parry,parry));
    }
    Check(fight.Beat == MantisBeat.Opening, "timed redirect");
    var button = new StrikeButton();
    var strikes = new StrikeSequence<object>();
    var stamina = new FlightStamina();
    var tuning = BoostTuning.Default;
    button.Sample(0,true,true);
    strikes.Queue(new object(),button.Generation,StrikeZone.High);
    strikes.Start(strikes.TakeReady(0), StrikeKind.Punch,true,0);
    for (int i=1; i<2*hz && !fight.EyeDark; ++i)
    {
        double now = i*dt;
        stamina.Step(false,tuning,(float)dt,true);
        button.Sample(now,false,now < 1.05);
        strikes.Advance(now,button,() => stamina.TrySpend(HeavyStrike.Cost,tuning));
        Step(dt*FlyTime.FocusRate);
        if (strikes.TakeContact(now)!=null) fight.Strike(strikes.Weight,strikes.Zone,1.5f);
    }
    Check(fight.EyeDark && fight.Phase == MantisPhase.Retreat, "high heavy after redirect");
    Step(.2);
    Check(fight.Position == marks["retreat"], "hold eye reveal");
    Step(2);
    Check(fight.Phase == MantisPhase.Won && fight.Position == marks["flight.5"] &&
        fight.Lives == MantisDuel.Chances, "clean win after retreat");
    fight.Reset();
    Check(!fight.EyeDark && fight.Position == marks["flight.3"], "restart restores both eyes");
}
Console.WriteLine("Mantis passed route clearance, counters, both sweeps, guard timing, charged eye hit, retreat and reset at 30/60/144 Hz.");
