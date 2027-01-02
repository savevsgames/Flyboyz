using System;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text.Json;
using Flyboyz.Core;

static void Check(bool ok, string why)
{
    if (!ok) throw new Exception(why);
}
using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "MittStudy.json")));
var room = doc.RootElement.GetProperty("rooms")[0];
var parts = room.GetProperty("parts").EnumerateArray().ToDictionary(p => p.GetProperty("key").GetString());
var marks = room.GetProperty("markers").EnumerateArray().ToDictionary(p => p.GetProperty("key").GetString());
static Vector3 Point(JsonElement e, string key = "centre")
{
    var p = e.GetProperty(key);
    return new Vector3(p[0].GetSingle(), p[1].GetSingle(), p[2].GetSingle());
}

var slot = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
try
{
    var ledger = new CampaignProgress();
    Check(ledger.Advance(5, RescueCheckpoint.Regrouped) && ledger.MarkOnce(MissionSession.Surface) &&
        ledger.Spend(Talent.Strength), "existing opening progress");
    var kit = new WeaponKit(ledger);
    var lesson = new StaffLesson(ledger);
    void Reload()
    {
        ProgressFile.Save(slot, ledger);
        ledger = ProgressFile.Load(slot);
        kit = new WeaponKit(ledger);
        lesson = new StaffLesson(ledger);
    }
    var coach = Point(marks["coach"]);
    var stance = Point(marks["staff"]);
    Check(!lesson.CanLearn(false, 0) && !lesson.CanLearn(true, Vector3.Distance(Point(marks["plan.2"]), coach)),
        "held interact or distant coach");
    Check(!lesson.Strike(1, Weapon.Staff) && !lesson.ClearSwarm(), "skipped coach");
    Check(lesson.CanLearn(true, 2) && kit.Teach(Weapon.Staff), "meet Jackpot");
    Reload();
    Check(lesson.Learned && !lesson.CanLearn(true, 2) && !kit.Teach(Weapon.Staff) &&
        !kit.Learned(Weapon.Pebble) && kit.Select(Weapon.Staff), "wrong gear on replay");
    Check(!lesson.Strike(0, Weapon.Unarmed) && !lesson.Strike(2, Weapon.Pebble), "non-staff hit");
    var row = WeaponRow.For(kit.Current);
    var faces = Enumerable.Range(0, 3).Select(i =>
    {
        var stud = parts["staff.hit." + i];
        return Point(stud) - Point(marks["staff"], "forward") * (Point(stud, "size").Z * .5f + StaffLesson.FaceGap);
    }).ToArray();
    Check(Vector3.Distance(stance, faces[1]) <= row.Reach, "primary out of range");
    Check(lesson.Strike(1, row.Id) && !lesson.Strike(1, row.Id), "duplicate contact");
    Reload();
    Check(lesson.Lit(1) && lesson.Count == 1 && !lesson.ClearSwarm(), "lost partial progress");
    foreach (int flank in new[] { 0, 2 })
        Check(row.Sweeps(stance, faces[1], faces[flank], .75f) && lesson.Strike(flank, row.Id),
            "staff sweep missed a stud");
    Reload();
    Check(lesson.Ready && !lesson.Done, "missing swarm checkpoint");

    var centre = coach + Point(marks["coach"], "forward") * StaffLesson.ArenaOffset;
    var ring = new SparringRing(centre - StaffLesson.HalfSize, centre + StaffLesson.HalfSize);
    Check(ring.Clamp(stance) == stance, "stance outside swarm arena");
    var anchors = FruitSwarm.Anchors(centre, StaffLesson.SwarmSize);
    foreach (var at in anchors)
    {
        Check(ring.Clamp(at) == at && anchors.All(b => b == at || Vector3.Distance(at, b) >= 2.5f),
            "invalid spawn");
        foreach (var part in parts.Values.Where(p => p.GetProperty("solid").GetBoolean()))
        {
            var d = Vector3.Abs(at - Point(part)) - Point(part, "size") / 2;
            Check(d.X > .54f || d.Y > .93f || d.Z > .54f, "blocked spawn");
        }
    }
    var wave = new EnemyWaves(StaffLesson.SwarmSize);
    for (int i = 0; i < StaffLesson.SwarmSize; i++)
        Check(!wave.Cleared && wave.KnockOut(0, i), "premature wave completion");
    Check(wave.Cleared && lesson.ClearSwarm(), "missing clear");
    Reload();
    Check(lesson.Done && !lesson.Ready && !lesson.ClearSwarm() && kit.Learned(Weapon.Staff) &&
        !kit.Learned(Weapon.Pebble) && ledger.HasSeen(MissionSession.Surface) &&
        ledger.Rank(Talent.Strength) == 1 && ledger.Points == 2, "ledger regression");
    Console.WriteLine("PASS MittStudy coach, staff unlock, three distinct contacts, swarm anchors, completion and reload.");
}
finally
{
    File.Delete(slot);
    File.Delete(slot + ".bak");
}
