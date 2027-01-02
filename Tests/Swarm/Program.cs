using System;
using System.Numerics;
using Flyboyz.Core;

void Check(bool ok) { if (!ok) throw new Exception("Swarm regression"); }
for (int n = 1; n <= 32; n++)
{
    var points = FruitSwarm.Anchors(Vector3.One, n);
    Check(points.Length == n + 1);
    for (int i = 0; i < points.Length; i++)
        for (int j = 0; j < i; j++) Check(Vector3.Distance(points[i], points[j]) >= 2.5f);
}
var waves = new EnemyWaves(FruitSwarm.DefaultCount);
var hp = new PracticeHealth();
int blows = 0;
for (int i = 0; i < waves.Capacity; i++)
{
    hp.Reset(FruitSwarm.Health(i));
    hp.Apply(StrikeKind.Punch, 0);
    blows++;
    if (!hp.KnockedOut) { hp.Apply(StrikeKind.Punch, .3); blows++; }
    Check(hp.KnockedOut && waves.KnockOut(0, i));
}
Check(waves.Cleared && blows == 16);
hp.Reset();
Check(hp.Remaining == 4);
int Hits(double recovery)
{
    var window = new AttackWindow();
    int queued = 0, hits = 0;
    for (int frame = 0; frame < 600; frame++)
    {
        var outcome = window.Step(frame / 60d, true, GuardState.None, false, recovery);
        if (outcome == AttackOutcome.Warning) Check(++queued == 1);
        if (outcome == AttackOutcome.Hit) { Check(--queued == 0); hits++; }
    }
    return hits;
}
Check(Hits(FruitSwarm.Handoff) >= 2 * Hits(AttackWindow.Recovery));
var parry = new AttackWindow();
parry.Step(0, true, GuardState.None, false);
Check(parry.Step(.7, true, GuardState.Parry, false, FruitSwarm.Handoff) == AttackOutcome.Countered);
Check(parry.Step(2, true, GuardState.None, false, FruitSwarm.Handoff) == AttackOutcome.None);
Console.WriteLine("Swarm spacing, health, rotation and parry passed");
var staff = WeaponRow.For(Weapon.Staff);
int caught = 0;
var ring = new SparringRing(new Vector3(-20), new Vector3(20));
for (int slot = 0; slot < 12; ++slot)
{
    var p = ring.Goal(slot, 12, Vector3.Zero, Vector3.UnitZ, 1.55f, FruitSwarm.Orbit(12));
    if (staff.Sweeps(Vector3.Zero, Vector3.UnitZ, p, .45f)) caught++;
}
Check(caught >= 8);
Console.WriteLine($"Staff reaches {caught}/12 in an unobstructed settled orbit");
