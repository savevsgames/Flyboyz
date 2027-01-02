using System;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text.Json;
using Flyboyz.Core;
using Flyboyz.Runtime;
using UnityEngine.InputSystem;
using static Flyboyz.Core.OpeningMission;

static T Read<T>(string file) => JsonSerializer.Deserialize<T>(
    File.ReadAllText(Path.Combine(AppContext.BaseDirectory, file + ".json")),
    new JsonSerializerOptions { IncludeFields = true });
static Vector3 Point(float[] v) => new Vector3(v[0], v[1], v[2]);

var survey = Read<FloodSurvey>("FloodSurvey");
foreach (string layout in new[] { "JoinedOpeningRooms", "OpeningRooms" })
{
    string slot = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
    try { Run(Read<OpeningRooms>(layout), slot); }
    finally { File.Delete(slot); File.Delete(slot + ".bak"); }
    Console.WriteLine($"{layout}: diamond to park, checkpoint retries and save/load passed");
}

void Run(OpeningRooms rooms, string slot)
{
    int writes = 0;
    MissionSession Open(CampaignProgress ledger)
    {
        var session = new MissionSession(ledger, rooms, survey);
        session.Changed += () => { ProgressFile.Save(slot, ledger); writes++; };
        return session;
    }
    var s = Open(new CampaignProgress());
    void Check(bool ok, string reason)
    {
        if (!ok) throw new Exception($"{s.Mission.Objective} / {s.Progress.Checkpoint}: {reason}");
    }
    Vector3 Center(string id)
    {
        var box = rooms.triggers.Single(t => t.key == id);
        return (Point(box.low) + Point(box.high)) / 2;
    }
    // Only Changed writes the slot. A missing save must fail on reload.
    void Restore(string completed, string objective, Vector3 expected)
    {
        var m = s.Mission;
        int count = writes;
        Check(s.Retry() == expected && !s.Paused, "live retry");
        s = Open(ProgressFile.Load(slot));
        s.Applied(s.Progress.Checkpoint, true);
        Check(s.Mission.Objective == objective && s.Mission.Pilot == m.Pilot &&
              s.Mission.WaitMark == m.WaitMark && s.Mission.Passage.Checkpoint == m.Passage.Checkpoint,
              "restored wrong stage");
        Check(s.Progress.HasSeen(completed) && s.Retry() == expected && writes == count, "ledger or retry drift");
        Check(s.Dialogue.Current == null && !s.Paused, "replayed dialogue");
    }

    Check(s.Retry() == new System.Numerics.Vector3(-410,17,-126) && s.Mission.Pilot == RescueMission.Dad, "diamond start");
    s.ReachSurface(MissionSession.Outside);
    Check(!s.Finished && writes == 0, "premature ending");
    var arrival = Center(Arrival);
    Check(s.Triggers.Sample(RescueMission.Dad, arrival + 4 * Vector3.UnitX, arrival - 4 * Vector3.UnitX,
        false, false, false, false), "arrival sweep");
    Restore(Arrival, Scan, arrival);

    var buttons = new InputActionMap();
    var input = new OpeningInput(buttons, s.Triggers);
    bool ReadAt(string id) => input.Read(RescueMission.Dad, Center(id), Center(id), true, false, false);
    buttons.Interact.Edge = true;
    Check(ReadAt(Scan) && s.Triggers.GateOpen, "scan");
    Check(!ReadAt(Briefing), "same press consumed twice");
    UnityEngine.Time.frameCount++;
    buttons.Interact.Edge = false;
    Check(!ReadAt(Briefing), "held interact");
    Restore(Scan, Briefing, Center(Scan));

    bool Trigger(string id, bool press = false, bool standing = false, bool drill = false, bool ready = false) =>
        s.Triggers.Sample(s.Mission.Pilot, Center(id), Center(id), press, standing, drill, ready);
    Check(!Trigger(Briefing, true) && Trigger(Briefing, true, true) && s.Paused, "briefing");
    Restore(Briefing, Training, new Vector3(20, -76, 43));
    Check(!Trigger(Training) && Trigger(Training, drill: true), "drill");
    Restore(Training, Ceremony, Center(Ceremony));
    Check(Trigger(Ceremony), "assembly");
    Restore(Ceremony, Seal, Center(Seal));
    Check(!Trigger(Seal, true) && Trigger(Seal, true, ready: true), "pod readiness");
    Check(s.Paused && s.Mission.Pilot == null, "sealed control");
    var wet = new Vector3(0, -124, 0);
    void Frozen()
    {
        float level = s.Flood.Level;
        Check(s.Paused && s.Flood.Step(wet, wet, 3, s.Paused) == EscapeHit.None &&
              s.Flood.Phase == 0 && s.Flood.Level == level && s.Flood.Drift == default, "hazard advanced");
    }
    Frozen();
    Restore(Seal, Extract, s.Flood.Pocket);
    Check(s.Mission.Complete(Extract, null, RescueMission.KidPod), "extraction");
    s.Applied(RescueCheckpoint.Rescued, false);
    Frozen();
    Restore(Extract, Release, VeteranExit.Wake);
    Check(s.Mission.Pilot == RescueMission.Kid && !s.Spend(Talent.Strength), "menu closed");
    s.MenuOpen = true;
    Frozen();
    Check(s.Spend(Talent.Strength) && s.Progress.Points == 1, "purchase");
    s.MenuOpen = false;
    Restore(Extract, Release, VeteranExit.Wake);

    s.Exit.StrikePipe(true);
    s.Exit.Step(VeteranExit.Switches[1], .1, true, false);
    Check(s.Exit.Count == 0 && s.Exit.Switch == 0, "job skipped");
    s.Exit.Step(VeteranExit.Switches[0], .1, true, false);
    s.Exit.Step(VeteranExit.Switches[1], .1, true, false);
    Check(s.Exit.Switch == 1, "live coil");
    Check(s.Retry() == VeteranExit.Wake && s.Exit.Switch == 1, "retry lost a coil");
    Restore(VeteranExit.First, Release, VeteranExit.Wake);
    Check(s.Exit.Switch == 1, "reload lost first relay");
    s.Exit.Step(VeteranExit.Switches[1], .1, true, false);
    Restore(VeteranExit.Second, Release, VeteranExit.Wake);
    Check(s.Exit.Switch == 2, "reload lost second relay");
    s.Exit.Step(VeteranExit.Switches[2], .1, true, false);
    Restore("event.rescue.coils", Release, new Vector3(14,-108,-46));
    s.Exit.StrikePipe(false);
    Check(s.Exit.Count == 1 && s.Exit.Joined(2) && !s.Exit.Joined(1), "light moved pipe");
    s.Exit.StrikePipe(true);
    Restore("event.rescue.pipe", Release, VeteranExit.Strike);
    Check(s.Exit.Count == 2 && s.Exit.Joined(1) && !s.Exit.Joined(3), "Tiny missing");
    var crossing = new RescuePassage();
    bool Cross()
    {
        crossing.Reset(-Vector3.UnitX);
        return crossing.Sample(s.Mission.Passage, Vector3.UnitX);
    }
    bool Fork(bool press) => s.Triggers.Sample(RescueMission.Kid, default, default, press, false, false, false,
        () => s.Mission.Passage.UseFarFork(RescueMission.Kid));
    Check(!Fork(true) && Cross() && !Fork(false), "fork without crossing or fresh press");
    Check(s.Flood.Step(wet, wet, .5, s.Paused) == EscapeHit.Water, "water failure");
    Check(s.Retry() == VeteranExit.Strike && s.Flood.Hit == EscapeHit.None &&
          !s.Mission.Passage.Across && !Fork(true), "crossing leaked through retry");
    Check(Cross() && Fork(true), "fork");
    Restore(Release, Reunion, s.Flood.Pocket);

    Check(s.Exit.Count == 3 && s.Exit.Joined(3) && !s.Exit.Joined(0), "Scout missing");
    Check(!s.Exit.Step(VeteranExit.Brace,1,false,true) && !s.Exit.Step(default,1,false,true) &&
        !s.Exit.Step(VeteranExit.Brace,1,false,true) && s.Exit.Step(VeteranExit.Brace,.5,false,true)
        && s.Mission.Passage.FinishBrace(), "continuous brace");
    s.Applied(RescueCheckpoint.Regrouped, false);
    s.ReachSurface(MissionSession.Outside);
    Check(s.Paused && !s.Finished, "surface during dialogue");
    Restore(Reunion, null, s.Flood.Pocket);
    Check(s.Progress.HasSeen("event.rescue.door") && s.Exit.Joined(0), "missing brace save");
    s.ReachSurface(MissionSession.Outside);
    Check(!s.Finished && s.NeedsAmbush, "skipped engineering ambush");
    var fan = (Point(survey.fan.min) + Point(survey.fan.max)) / 2 + 2.5f * Vector3.UnitX;
    var approach = fan - 2 * Vector3.UnitZ;
    var exit = fan + 2 * Vector3.UnitZ;
    Check(s.Flood.Step(approach, exit, .2, s.Paused) == EscapeHit.Fan, "closed fan");
    Check(Vector3.Distance(s.Flood.RetryFan(), fan - 2.5f * Vector3.UnitX - 12 * Vector3.UnitZ) < .01f &&
          s.Flood.Hit == EscapeHit.None && s.Flood.FanClear, "fan retry must rearm nearby");
    Check(s.Retry() == s.Flood.Pocket && s.Mission.Passage.Checkpoint == RescueCheckpoint.Regrouped,
          "lost squad on fan retry");
    Check(s.Flood.Step(approach, approach, survey.fan.safeStart, s.Paused) == EscapeHit.None &&
          s.Flood.FanClear && s.Flood.Step(approach, exit, .2, s.Paused) == EscapeHit.None, "fan safe window");
    Check(!s.Enter(default) && s.Enter(new Vector3(-137,-14,14)) &&
        !s.Enter(new Vector3(-137,-14,14)) && s.Retry() == MissionSession.Formation, "entrance retry");
    Restore(MissionSession.Entrance, null, MissionSession.Formation);
    Check(s.AtEntrance && s.NeedsAmbush, "reload skipped the fight");
    s.ClearAmbush();
    s.ClearAmbush();
    Restore(MissionSession.Ambush, null, MissionSession.Port);
    Check(!s.NeedsAmbush, "ambush replayed after clear");
    s.ReachSurface(MissionSession.Outside + 5 * Vector3.UnitX);
    Check(!s.Finished, "surface out of range");
    s.ReachSurface(MissionSession.Outside);
    s.ReachSurface(MissionSession.Outside);
    Restore(MissionSession.Surface, null, MissionSession.Return);
    Check(s.Finished && writes == 17 && s.Progress.Points == 2 &&
          s.Progress.Rank(Talent.Strength) == 1, "duplicate award, save or lost purchase");
}

var beat = new BreachBeat(1.6f);
if (beat.Step(false,false,false,4) || !beat.Step(true,false,false,.4f) || !beat.Playing ||
    beat.Step(true,true,true,1) || beat.Fraction != .25f || !beat.Step(true,false,true,0) ||
    !beat.Ready || beat.Step(true,false,false,1)) throw new Exception("Attack timing or skip");
beat.Restore(false);
beat.Step(true,false,false,2);
if (!beat.Ready) throw new Exception("Natural completion");
beat.Restore(true);
if (beat.Playing || !beat.Ready) throw new Exception("No alarm replay on retry");
Console.WriteLine("Pre-seal attack, pause, skip and restore passed");
