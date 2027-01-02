using System;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text.Json;
using Flyboyz.Core;
using static Flyboyz.Core.SquadFormation;

int checks = 0;
void Check(bool pass, string message)
{
    if (!pass) throw new Exception(message);
    checks++;
}

using var names = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Names.json")));
var roster = names.RootElement.GetProperty("actor").EnumerateArray().Select(x => x.GetString())
    .Where(s => s.StartsWith("actor.veteran_", StringComparison.Ordinal)).OrderBy(s => s).ToArray();
Check(roster.SequenceEqual(Enumerable.Range(0, Count).Select(Actor)), "registered squad");
Check(Actor(3) == Scout && HasStealth(Scout) && !HasStealth(Actor(0)), "Scout");
Check(Pronouns(Scout) == "she/her", "Scout pronouns");
var squad = new SquadFormation();
bool Open(string actor, Vector3 a, Vector3 b) => true;
const float dt = .02f;
foreach (var heading in new[] { Vector3.UnitZ, Vector3.UnitX, -Vector3.UnitX, -Vector3.UnitZ, Vector3.UnitY })
{
    squad.Reset();
    var roots = new Vector3[Count];
    var leader = Vector3.Zero;
    for (int i = 0; i < Count; i++) roots[i] = Slot(i, leader, heading, false);
    for (int tick = 0; tick < 150; tick++)
    {
        leader += heading * (10 * dt);
        for (int i = 0; i < Count; i++)
        {
            var goal = Slot(i, leader, heading, false);
            roots[i] = squad.Step(i, roots[i], goal, false, dt, Open).Position;
            Check(Vector3.Distance(roots[i], goal) <= Arrival, "cruise formation");
        }
    }
    Check(!squad.Regrouped(roots, leader, heading), "follow is not regroup");
    for (int tick = 0; tick < 25; tick++)
    for (int i = 0; i < Count; i++)
    {
        var step = squad.Step(i, roots[i], Slot(i, leader, heading, true), true, dt, Open);
        Check(Vector3.Distance(roots[i], step.Position) <= .441f, "bounded regroup");
        roots[i] = step.Position;
    }
    Check(squad.Regrouped(roots, leader, heading), "all veterans in place");
    roots[3] = roots[1];
    Check(!squad.Regrouped(roots, leader, heading), "one missing");
}

// The obstruction represents a post already expanded by the actor envelope.
foreach (var axis in new[] { Vector3.UnitZ, Vector3.UnitY, -Vector3.UnitX })
{
    squad.Reset();
    var current = Vector3.Zero;
    var goal = axis * 6;
    bool Clear(string actor, Vector3 a, Vector3 b)
    {
        if (actor != Scout) throw new Exception("wrong actor");
        Vector3 v = b - a;
        float u = Math.Clamp(Vector3.Dot(axis * 3 - a, v) / Math.Max(1e-8f, v.LengthSquared()), 0f, 1f);
        return Vector3.Distance(a + u * v, axis * 3) > .8f;
    }
    bool waited = false, detour = false;
    for (int tick = 0; tick < 130; tick++)
    {
        var step = squad.Step(3, current, goal, true, dt, Clear);
        Check(Clear(Scout, current, step.Position), "no wall crossing");
        Check(Vector3.Distance(current, step.Position) <= .441f, "no snapping");
        waited |= step.Motion == SquadMotion.Blocked;
        detour |= step.Motion == SquadMotion.Detouring;
        current = step.Position;
    }
    Check(waited && detour && Vector3.Distance(current, goal) <= Arrival, "recover around post");
}

squad.Reset();
var pos = Vector3.Zero;
var far = Vector3.UnitZ * 5;
bool Gate(string actor, Vector3 a, Vector3 b) => b.Z < 2;
for (int i = 0; i < 150; i++)
{
    pos = squad.Step(0, pos, far, false, dt, Gate).Position;
    Check(pos.Z < 2, "closed bulkhead");
}
for (int i = 0; i < 30; i++) pos = squad.Step(0, pos, far, false, dt, Open).Position;
Check(Vector3.Distance(pos, far) <= Arrival, "after release");
squad.Reset();
SquadStep jam = default;
for (int i = 0; i < 27; i++) jam = squad.Step(2, Vector3.Zero, far, false, dt, Open);
Check(jam.Motion == SquadMotion.Detouring, "actual feedback overrides proposed step");
squad.Reset();
Check(squad.Step(2, Vector3.Zero, far, false, dt, Open).Motion == SquadMotion.Following, "retry clears detour");
foreach (float speed in new[] { .25f, 1.056f, 20f, 24f, 26f, 40f, 52f })
foreach (bool regroup in new[] { false, true })
{
    squad.Reset();
    var root = Vector3.Zero;
    squad.Step(0, root, root, regroup, dt, Open);
    for (int tick = 1; tick <= 500; tick++)
    {
        var goal = Vector3.UnitZ * (tick * dt * speed);
        var next = squad.Step(0, root, goal, regroup, dt, Open);
        Check(next.Position.Z > root.Z && next.Position.Z <= root.Z + (speed <= 26 ? .601f : 1.201f), "smooth bounded follow");
        Check(Vector3.Distance(next.Position, goal) <= (speed < 2 ? .0001f : 6f), "bounded slot lag");
        root = next.Position;
    }
    for (int tick = 0; tick < 30; tick++)
        root = squad.Step(0, root, Vector3.UnitZ * (500 * dt * speed), regroup, dt, Open).Position;
    Check(Math.Abs(root.Z - 500 * dt * speed) <= Arrival, "settle after boost");
}
Console.WriteLine($"{checks} squad checks passed");
