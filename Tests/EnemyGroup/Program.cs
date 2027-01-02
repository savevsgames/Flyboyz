using System;
using System.Linq;
using System.Numerics;
using Flyboyz.Core;

int checks = 0;
void Check(bool ok, string reason)
{
    if (!ok) throw new Exception(reason);
    checks++;
}

foreach (int[] invalid in new[] { Array.Empty<int>(), new[] { 2, 0 }, new[] { -3 } })
{
    try { new EnemyWaves(invalid); throw new Exception("invalid wave"); }
    catch (ArgumentException) { checks++; }
}

int[] sizes = { 1, 4, 2, 20 };
var fight = new EnemyWaves(sizes);
sizes[0] = 77;
for (int run = 0; run < 2; run++)
{
    fight.Reset();
    Check(fight.Remaining == 1 && fight.Capacity == 20, "copy and reset");
    do
    {
        int wave = fight.Index;
        Check(!fight.Advance() && !fight.KnockOut(wave - 1, 0), "premature advance or stale event");
        for (int i = fight.Remaining - 1; i >= 0; --i)
            Check(fight.KnockOut(wave, i) && !fight.KnockOut(wave, i) && fight.Remaining == i, "KO once");
    } while (fight.Advance());
    Check(fight.Cleared && fight.Index == 3 && !fight.Advance(), "final clear");
}

Vector3 player = new Vector3(26, -10, 74), forward = Vector3.UnitZ;
var group = new EnemyGroup<int>(player - Vector3.One * 10, player + Vector3.One * 10, 1.5);
var roster = new[] { 10, 20, 30 };
foreach (int actor in roster) group.Join(actor);
group.Hurt(10, 4);
group.Step(roster, 5);
Check(group.Lead == 1, "pass injured lead");
Vector3 Goal(int slot, Vector3 at) => group.Goal(roster, slot, 5, player, forward, at, 1.8f, 7);
Check(Goal(0, player + forward * 2).Z > player.Z + 6, "retire");
Check(Goal(1, player + forward * 5).Z < player.Z + 2, "approach");
Vector3 start = player + forward * 5;
for (int tick = 0; tick < 240; ++tick)
{
    Vector3 next = group.Ring.Next(start, Goal(2, start), .2f);
    Check(SparringRing.Clear(start, next, player, 1.18f), "flank avoids pilot");
    start = next;
}
Check(Vector3.Distance(start, player - forward * 7) < .01f, "flank arrives behind");
group.Hurt(30, 4);
group.Step(new[] { 30, 10 }, 5);
Check(group.Lead == -1, "injured survivors after roster compaction");
group.Step(new[] { 30, 10 }, 5.5);
Check(group.Lead >= 0, "rejoin after deadline");

foreach (int count in new[] { 1, 2, 3, 17 })
{
    group.Reset();
    int[] actors = Enumerable.Range(0, count).ToArray();
    foreach (int actor in actors) group.Join(actor);
    var window = new AttackWindow();
    for (int turn = 0; turn < count * 2; ++turn)
    {
        double time = turn * 3;
        group.Ring.Step(.02f, count, false, true, 5);
        group.Step(actors, time);
        Check(group.Lead == turn % count, "rotate");
        Check(window.Step(time, true, GuardState.None, false) == AttackOutcome.Warning, "warn");
        foreach (int i in actors)
        {
            Check(window.Step(time + .2, true, GuardState.None, false) == AttackOutcome.None, "one warning");
            var goal = group.Goal(actors, i, time, player + Vector3.One * 9, forward, player, 2, 7);
            Check(goal == group.Ring.Clamp(goal), "translated room bounds");
        }
        Check(window.Step(time + .8, true, GuardState.None, false) == AttackOutcome.Hit, "resolve");
        group.Ring.Pass(count);
    }
}
Console.WriteLine($"{checks} enemy group checks passed");
