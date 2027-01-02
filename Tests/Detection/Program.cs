using System;
using System.Numerics;
using Flyboyz.Core;

static void Check(bool valid, string label)
{
    if (!valid) throw new Exception(label);
}

var ledger = new CampaignProgress();
DetectionCue Sense(float z, float speed = 0, bool cover = false) =>
    EnemyAwareness.Sense(Vector3.UnitZ * z, Vector3.UnitZ, speed, cover, ledger.DetectionScale);
Check(Sense(14) == DetectionCue.Sight && Sense(14.1f) == DetectionCue.None, "visual range");
Check(Sense(-3) == DetectionCue.None && Sense(3, 0, true) == DetectionCue.None, "silent flank and cover");
Check(Sense(-6, 1) == DetectionCue.None && Sense(-6, 20) == DetectionCue.Sound, "flight noise");
Check(Sense(-7, 40, true) == DetectionCue.None && Sense(-6, 40, true) == DetectionCue.Sound, "muffled boost");
Check(Sense(-19, 80) == DetectionCue.None, "hearing cap");
Check(EnemyAwareness.Sense(Vector3.UnitY * 8, Vector3.UnitZ, 0, false, 1) == DetectionCue.None, "overhead");
Check(ledger.Advance(5, RescueCheckpoint.Rescued) && ledger.Spend(Talent.Stealth), "first rank");
Check(Sense(13) == DetectionCue.None && Sense(-17, 40) == DetectionCue.None, "first rank ranges");
Check(Sense(12) == DetectionCue.Sight && Sense(-15, 40) == DetectionCue.Sound, "still in range");
Check(ledger.Spend(Talent.Stealth) && Sense(12) == DetectionCue.None &&
      Sense(-15, 40) == DetectionCue.None, "second rank ranges");

var watcher = new EnemyAwareness();
var flank = new EnemyAwareness();
var attack = new AttackWindow();
watcher.Step(Sense(4), 4);
Check(watcher.Cue == DetectionCue.Sight && !watcher.Alert, "hitch skipped warning");
watcher.Step(Sense(4), .5);
watcher.Step(DetectionCue.None, 0);
Check(!watcher.Alert && watcher.WarningFraction > .6f, "pause erased warning");
Check(attack.Step(0, watcher.Alert, GuardState.None, false) == AttackOutcome.None, "premature attack");
watcher.Step(Sense(4, 40, true), .4);
Check(watcher.Alert && !flank.Alert && watcher.Cue == DetectionCue.Sound, "shared detection");
Check(attack.Step(1, watcher.Alert, GuardState.None, false) == AttackOutcome.Warning, "skipped combat warning");
watcher.Step(Sense(4, 0, true), .1);
Check(!watcher.Alert && watcher.WarningFraction == 0, "cover did not break pursuit");
Check(attack.Step(1.8, watcher.Alert, GuardState.None, false) == AttackOutcome.Interrupted, "hit behind cover");
flank.Struck();
flank.Step(DetectionCue.None, .02);
Check(!flank.Alert && flank.Cue == DetectionCue.Impact, "ambush skipped warning");
flank.Step(DetectionCue.None, .9);
Check(flank.Alert, "ambush ignored");
flank.Reset();
flank.Step(DetectionCue.None, .02);
Check(!flank.Alert && flank.Cue == DetectionCue.None, "retry retained noise");
Console.WriteLine("Observer range, cover, noise, stealth, warnings, escape and retry passed.");

// Atlas #131, exposed positions relative to each watch point.
foreach (var (offset, forward) in new[]
{
    (new Vector3(26,-1,-12), new Vector3(18,-1,0)),
    (new Vector3(-22,-5,-1), new Vector3(-51,-8,0)),
    (new Vector3(25,8,-30), new Vector3(0,-4,-42))
})
{
    Check(EnemyAwareness.Sense(offset, forward, 0, false, 1, EnemyAwareness.LookoutSight)
        == DetectionCue.Sight, "lookout misses exposed route");
    Check(EnemyAwareness.Sense(offset, forward, 40, true, 1, EnemyAwareness.LookoutSight)
        == DetectionCue.None, "lookout senses through distant cover");
}
