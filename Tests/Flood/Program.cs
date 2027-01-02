using System;
using System.IO;
using System.Numerics;
using System.Text.Json;
using Flyboyz.Core;

void Check(bool ok) { if (!ok) throw new Exception("Flood assertion failed"); }
var data = JsonSerializer.Deserialize<FloodSurvey>(File.ReadAllText(args.Length > 0 ? args[0] : Path.Combine(AppContext.BaseDirectory, "FloodSurvey.json")),
    new JsonSerializerOptions { IncludeFields = true });
var m = new RescueMission();
var flood = new FloodEscape(m, data);
var water = new Vector3(0,-124,0);
Check(flood.Step(water,water,2,false) == EscapeHit.None && flood.Drift == default);
Check(m.Seal(RescueMission.Dad, RescueMission.KidPod));
flood.Step(flood.Pocket, flood.Pocket, 1,false);
Check(flood.Level < -112);
Check(flood.Step(flood.Pocket, flood.Pocket, 10,false) == EscapeHit.None && flood.Level == -112);
Check(m.Rescue(RescueMission.KidPod));
Check(flood.Step(water,water,.2,false) == EscapeHit.None && flood.Drift.Z == -.2f && flood.Level == -123);
double before = flood.Phase;
flood.Step(water,water,10,true);
Check(flood.Phase == before && flood.Drift == default);
Check(flood.Step(water,water,.2,false) == EscapeHit.Water);
Check(flood.Retry() == new Vector3(25,-108,-46) && flood.Hit == EscapeHit.None);
Check(flood.Step(new Vector3(-40,-124,0), new Vector3(40,-124,0),1,false) == EscapeHit.Water);
flood.Retry();
Check(m.Cross(RescueMission.Kid,true) && m.UseFarFork(RescueMission.Kid));
flood.Step(flood.Pocket,flood.Pocket,1,false);
Check(flood.Level == -122.5f);
flood.Step(flood.Pocket,flood.Pocket,10,false);
Check(flood.Level == -121);
Vector3 a = new Vector3(-65,-62,29), b = new Vector3(-65,-62,33);
flood.Retry();
Check(!flood.AllowsVeteran(a,b) && !flood.AllowsVeteran(b,a));
Check(flood.AllowsVeteran(a,a - Vector3.UnitZ));
flood.Step(a,a,1,false);
Check(flood.AllowsVeteran(a,b));
EscapeHit Fan(double wait, double duration)
{
    flood.Retry();
    flood.Step(a,a,wait,false);
    return flood.Step(a,b,duration,false);
}
Check(Fan(0,.02) == EscapeHit.Fan && Fan(1,.1) == EscapeHit.None);
Check(Fan(2.9,.2) == EscapeHit.Fan && Fan(5,.2) == EscapeHit.None);
Check(Fan(1,8) == EscapeHit.Fan);
// Holding W after a hit must get him through, at cruise and at boost.
foreach (float speed in new[] { 20f, 40f })
{
    var run = new FloodEscape(new RescueMission(RescueCheckpoint.Regrouped), data);
    Check(run.Step(a,b,.02,false) == EscapeHit.Fan);
    Vector3 at = run.RetryFan();
    Check(run.FanClear);
    while (at.Z < 33)
    {
        Vector3 next = at + Vector3.UnitZ * speed * .02f;
        Check(run.Step(at,next,.02,false) == EscapeHit.None);
        at = next;
    }
}
foreach (RescueCheckpoint cp in Enum.GetValues<RescueCheckpoint>())
{
    var sim = new FloodEscape(new RescueMission(cp),data);
    var p = sim.Retry();
    Check(sim.Step(p,p,30,false) == EscapeHit.None);
}
data.fan.safeEnd = 5;
try { _ = new FloodEscape(m,data); }
catch (ArgumentException) { Console.WriteLine("Flood survey, retry, current, sweep and fan checks passed"); return; }
throw new Exception("Invalid fan timing accepted");
