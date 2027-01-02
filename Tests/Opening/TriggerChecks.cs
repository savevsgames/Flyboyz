using System;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text.Json;
using Flyboyz.Core;
using static Flyboyz.Core.OpeningMission;

static class TriggerChecks
{
    public static void Run(string path)
    {
        var ids = new[] { Arrival, Scan, Briefing, Training, Ceremony, Seal };
        var rooms = path == null ? new OpeningRooms { triggers = ids.Select((key, i) =>
            new OpeningRooms.Volume { key = key, low = new float[] { i*3,0,0 },
                high = new float[] { i*3+1,1,1 } }).ToArray() } :
            JsonSerializer.Deserialize<OpeningRooms>(File.ReadAllText(path), new JsonSerializerOptions { IncludeFields = true });
        var m = new OpeningMission();
        var t = new OpeningTriggers(m, rooms);
        int count = 0;
        t.Fired += id => count++;
        void Check(bool ok) { if (!ok) throw new Exception("Trigger " + m.Objective); }
        foreach (string id in ids)
        {
            var b = rooms.triggers.Single(x => x.key == id);
            var p = new Vector3(b.low[0], b.low[1], b.low[2]);
            var away = p - Vector3.UnitX * 50;
            bool Try(bool press = true, bool standing = true, bool drill = true, bool ready = true) =>
                t.Sample(m.Pilot, p, p, press, standing, drill, ready);
            Check(!t.Sample(m.Pilot, away, away, true, true, true, true));
            if (id == Briefing) Check(!Try(standing:false));
            if (id == Training) Check(!Try(drill:false));
            if (id == Seal) Check(!Try(ready:false));
            if (id == Briefing || id == Scan || id == Seal) Check(!Try(false));
            Check(id == Arrival ? t.Sample(m.Pilot, away, p + Vector3.UnitX * 50, false,false,false,false) : Try());
            Check(!Try());
            Check(t.GateOpen == (id != Arrival));
        }
        Check(m.Complete(Extract, null, RescueMission.KidPod));
        bool Fork() => t.Sample(m.Pilot, default, default, true,false,false,false, () => m.Passage.UseFarFork(m.Pilot));
        Check(!Fork() && m.Passage.Cross(m.Pilot,true) && Fork() && !Fork() && count == 7);
        Console.WriteLine("Trigger checks passed " + (path ?? "fixture"));
    }
}
