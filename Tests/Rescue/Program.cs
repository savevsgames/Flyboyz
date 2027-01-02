using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using Flyboyz.Core;
using static Flyboyz.Core.RescueMission;
using static Flyboyz.Core.RescueCheckpoint;

int checks = 0;
void Check(bool ok, string label)
{
    if (!ok) throw new Exception(label);
    checks++;
}

using var names = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Names.json")));
string[] Ids(string key) => names.RootElement.GetProperty(key).EnumerateArray().Select(x => x.GetString()).ToArray();
var actors = Ids("actor");
var team = actors.Where(a => a.StartsWith("actor.veteran_") || a == Kid).ToArray();
Check(actors.Contains(Dad) && team.Length == 5 && Ids("anchor").Contains(KidPod), "registry");
var mission = new RescueMission();
Check(mission.ControlledActor == Dad && mission.Water == FloodStage.Dry, "dad starts");
Check(!mission.Rescue(KidPod) && !mission.Seal(Kid, KidPod) && !mission.Seal(Dad, "anchor.shiter.pod_04"), "order");
Check(mission.Seal(Dad, KidPod) && mission.ControlledActor == null && mission.Water == FloodStage.Surge, "sealed");
mission.Retry();
Check(!mission.Seal(Dad, KidPod) && !mission.Rescue("anchor.shiter.pod_01"), "no replay");
Check(mission.Rescue(KidPod) && mission.ControlledActor == Kid && !mission.Rescue(KidPod), "one transfer");
Check(!mission.UseFarFork(Kid) && !mission.Cross(Kid, false), "no shortcut");
Check(mission.Cross(Kid, true) && !mission.Cross(Kid, true) && mission.Cross(Kid, false), "reverse");
Check(!mission.UseFarFork(Kid) && mission.Cross(Kid, true), "re-enter");
mission.Retry();
Check(!mission.Across && mission.SafePocket == RescuePocket.NearFork && mission.Water == FloodStage.Rescue, "dry retry");
Check(mission.Cross(Kid, true) && !mission.UseFarFork(Dad) && mission.UseFarFork(Kid), "open");
mission.Retry();
Check(mission.DoorOpen && !mission.UseFarFork(Kid) && mission.Water == FloodStage.DoorOpen, "latched");
foreach (var actor in actors.Append(null).Append("actor.unknown"))
foreach (var stage in Enum.GetValues<RescueCheckpoint>())
{
    var copy = new RescueMission(stage);
    Check(copy.DoorOpen == (stage >= Released) && copy.HandedOff == (stage >= Rescued), "restored flags");
    Check(copy.Cross(actor, true) == (stage == Rescued && actor == Kid), "only controlled kid crosses");
    Check(copy.UseFarFork(actor) == (stage == Rescued && actor == Kid), "fork permission");
    Check(!copy.UseFarFork(actor), "no double release");
    if (stage >= Protected) Check(!copy.Seal(Dad, KidPod), "no repeat sacrifice");
}
foreach (var last in team)
{
    var copy = new RescueMission(Released);
    Check(!copy.SetPresent(Dad, true), "no substitution");
    Check(copy.SetPresent(last, true) && copy.SetPresent(last, false), "leave");
    foreach (var actor in team.Where(x => x != last))
        Check(copy.SetPresent(actor, true) && !copy.SetPresent(actor, true), "unique presence");
    Check(copy.Checkpoint == Released, "all five needed");
    copy.Retry();
    Check(copy.SetPresent(last, true) && copy.Checkpoint == Released, "partial reunion cleared");
    foreach (var actor in team.Where(x => x != last)) copy.SetPresent(actor, true);
    Check(copy.Checkpoint == Regrouped && !copy.SetPresent(last, false), "regroup once");
    copy = new RescueMission(copy.Checkpoint);
    Check(copy.DoorOpen && copy.ControlledActor == Kid && copy.SafePocket == RescuePocket.BeyondDoor, "restore");
}
try { _ = new RescueMission((RescueCheckpoint)99); throw new Exception("invalid save"); }
catch (ArgumentOutOfRangeException) { checks++; }
Console.WriteLine($"{checks} rescue checks passed");
