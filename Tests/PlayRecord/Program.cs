using System;
using System.Globalization;
using System.IO;
using Flyboyz.Core;

static void Check(bool ok, string message)
{
    if (!ok) throw new Exception(message);
}

CultureInfo.CurrentCulture = new CultureInfo("fr-CA");
var dir = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));
try
{
    string path = Path.Combine(dir.FullName, "story-v1.stats");
    var ledger = new CampaignProgress();
    const string a = "chapter.opening", b = "chapter.attic";
    var record = PlayRecordFile.Load(path);
    record.Active(4, false);
    record.Begin(a, false, ledger);
    record.Active(120.5, true);
    record.Flew(90.25);
    record.Hit(Weapon.Staff);
    record.Hit(Weapon.Pebble);
    record.Defended(AttackOutcome.Warning);
    record.Defended(AttackOutcome.Blocked);
    record.Defended(AttackOutcome.Countered);
    record.Defended(AttackOutcome.Evaded);
    record.Dodged();
    record.BeatEnemy();
    Check(!record.Checkpoint() && record.Total.ActiveSeconds == 0, "premature commit");
    ledger.MarkOnce("event.opening.scan");
    ledger.MarkOnce("event.opening.training");
    Check(record.Checkpoint() && !record.Checkpoint(), "one commit per batch");
    record.Active(6, false);
    record.Flew(400);
    record.Hit(Weapon.Pebble);
    record.BeatEnemy();
    record.Defended(AttackOutcome.Hit);
    record.Dodged();
    Check(record.Retry(), "retry");
    var t = record.For(a);
    Check(t.ActiveSeconds == 120.5 && t.RetrySeconds == 6 && t.Retries == 1 &&
        t.FlyLengths == 90.25 && t.HitsLanded == 2 && t.HitsWith(Weapon.Pebble) == 1 &&
        !t.HealthOff && t.LongestChain == 2 && t.Beaten == 1 && t.Blocks == 1 &&
        t.Parries == 1 && t.Dodges == 1 && t.HitsTaken == 0, "failed attempt leaked");
    record.Active(100, true);
    record.Quit();
    Check(record.Total.ActiveSeconds == 120.5 && record.Total.Retries == 1, "quitting");
    record.Begin(b, false, ledger);
    record.Active(9, false);
    record.Hit(Weapon.Needle);
    ledger.MarkOnce("event.attic.home");
    record.Checkpoint();
    record.Hit(Weapon.Unarmed);
    record.Hit(Weapon.Nunchucks);
    record.Defended(AttackOutcome.Hit);
    record.Hit(Weapon.Staff);
    ledger.MarkOnce("event.attic.leave");
    Check(record.Finish() && !record.Finish(), "finish once");
    t = record.Total;
    Check(t.HealthOff && t.HitsLanded == 6 && t.HitsTaken == 1 && t.LongestChain == 3 &&
        t.ActiveSeconds == 129.5 && t.HitsWith(Weapon.Staff) == 2, "aggregate and chain");
    Check(PlayRecordFile.TrySave(path,record), "first write");
    foreach (double seconds in new[]{ 29, 32, 17, 20 })
    {
        record.Begin(a, true, new CampaignProgress());
        record.Active(3, false);
        Check(!record.Retry(), "replay polluted retry count");
        record.Hit(Weapon.Reel);
        record.Active(seconds, true);
        record.Finish();
        Check(PlayRecordFile.TrySave(path,record), "replacement");
        record = PlayRecordFile.Load(path);
    }
    t = record.Total;
    Check(record.For(a).BestReplaySeconds == 20 && !record.For(a).HealthOff &&
        t.HitsLanded == 6 && t.Retries == 1 && t.ActiveSeconds == 129.5 &&
        t.FlyLengths == 90.25 && t.LongestChain == 3, "replay or file drift");
    Check(record.ToText().Contains("Active 2.16 min") && record.ToText().Contains("Staff 2"), "text copy");
    string report = Path.Combine(dir.FullName,"test.txt");
    Check(PlayRecordFile.TryExport(report,record) && File.ReadAllText(report) == record.ToText() &&
        !PlayRecordFile.TryExport(report,record), "export without overwriting");
    File.AppendAllText(path, "broken");
    Check(PlayRecordFile.Load(path).Total.ActiveSeconds == 129.5, "backup recovery");
    Check(PlayRecordFile.TrySave(path,record), "save over bad primary");
    File.WriteAllText(path, "bad");
    Check(PlayRecordFile.Load(path).Total.ActiveSeconds == 129.5, "preserve healthy backup");
    File.WriteAllText(path+".bak","bad");
    Check(PlayRecordFile.Load(path).Total.ActiveSeconds == 0, "discard corrupt stats");
    Check(!PlayRecordFile.TrySave(Path.Combine(dir.FullName,"absent","record"),record), "I/O isolation");
    Check(Directory.GetFiles(dir.FullName,"*.tmp").Length == 0, "temp cleanup");
    Console.WriteLine("Play record passed. Attempts, checkpoint batches, retries, chains, weapons, bests, totals, text and recovery.");
}
finally { dir.Delete(true); }
