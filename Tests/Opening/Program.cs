using System;
using System.IO;
using System.Text.Json;
using Flyboyz.Core;
using static Flyboyz.Core.OpeningMission;

static void Check(bool ok)
{
    if (!ok) throw new Exception("Opening assertion failed");
}
TriggerChecks.Run(args.Length == 0 ? null : args[0]);
var names = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Names.json"))).RootElement;
DialogueChecks.Run(names);
var m = new OpeningMission();
foreach (string id in new[] { Arrival, Scan, Briefing, Training, Ceremony, Seal, Extract, Release })
{
    Check(names.GetProperty("event").ToString().Contains(id));
    m = new OpeningMission(m.Save);
    m.Retry();
    Check(m.Objective == id);
    Check(m.Pilot == (id == Extract ? null : id == Release ? RescueMission.Kid : RescueMission.Dad));
    Check(!m.Complete(id, "actor.general_fliesenhover") && !m.Complete(Reunion, m.Pilot));
    if (m.WaitMark != null) Check(names.GetProperty("anchor").ToString().Contains(m.WaitMark));
    if (id == Seal || id == Extract) Check(!m.Complete(id, m.Pilot, "anchor.shiter.pod_01"));
    if (id == Release)
    {
        Check(m.Passage.Cross(m.Pilot, true));
        m.Retry();
        Check(!m.Complete(id, m.Pilot) && m.Passage.Cross(m.Pilot, true));
    }
    Check(m.Complete(id, m.Pilot, RescueMission.KidPod));
    Check(!m.Complete(id, m.Pilot, RescueMission.KidPod));
}
Check(m.Objective == Reunion && !m.Complete(Reunion, m.Pilot));
foreach (var actor in new[] { m.Pilot, "actor.veteran_01", "actor.veteran_02", "actor.veteran_03", "actor.veteran_04" })
    Check(m.Passage.SetPresent(actor, true));
Check(new OpeningMission(m.Save).Objective == null);
try { _ = new OpeningMission(new OpeningSnapshot(OpeningStep.Arrival, RescueCheckpoint.Protected, false, false)); }
catch (ArgumentException) { Console.WriteLine("Opening flow and retries passed"); return; }
throw new Exception("Accepted invalid save");
