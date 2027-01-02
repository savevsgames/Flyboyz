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
for (int i = 0; i < Count; i++)
{
    var tucked = Slot(i, default, Vector3.UnitZ, false, true);
    Check(Math.Abs(tucked.X) + .54f < 4 && tucked.Length() > 1.9f, "tucked corridor clearance");
    for (int j = 0; j < i; j++)
        Check(Vector3.Distance(tucked, Slot(j, default, Vector3.UnitZ, false, true)) > 1.9f, "tucked peers");
}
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

// One-body throat at x=38, after 03 and 04 reached the two old rear goals.
{
    var leader = new Vector3(42.6f,-108,-44);
    var roots = new[] { new Vector3(38,-108,-44), new Vector3(35,-108,-44),
        new Vector3(40.8f,-108,-42.2f), new Vector3(40.8f,-108,-45.8f) };
    squad.Reset();
    squad.AssignRegroup(roots, Vector3.UnitX);
    bool Clear(string actor, Vector3 from, Vector3 to)
    {
        if (from.X <= 38 && to.X > 38 && Math.Abs(Vector3.Lerp(from,to,(38-from.X)/(to.X-from.X)).Z+44) > .65f)
            return false;
        for (int i=0;i<=Count;i++)
        {
            if (i<Count && Actor(i)==actor) continue;
            var offset = (i==Count ? leader : roots[i]) - from;
            var delta = to-from;
            float dot = Vector3.Dot(offset,delta);
            if (dot>0 && (offset-delta*Math.Min(1,dot/delta.LengthSquared())).Length() < (i==Count ? 1.65f : 1.9f))
                return false;
        }
        return true;
    }
    for (int tick=0;tick<150;tick++)
    {
        squad.AssignRegroup(roots, -Vector3.UnitX);
        for (int i=0;i<Count;i++)
        {
            var goal = squad.Goal(i,leader,Vector3.UnitX,true);
            Check((goal.X > leader.X) == (i>=2),"first pair must keep front places");
            roots[i] = squad.Step(i,roots[i],goal,true,dt,Clear).Position;
        }
    }
    Check(squad.Regrouped(roots,leader,Vector3.UnitX),"jammed at lift");
    squad.Reset();
    squad.AssignRegroup(roots,-Vector3.UnitX);
    Check(squad.Goal(0,leader,-Vector3.UnitX,true).X < leader.X,"new Follow must reassign");
}

// Full approach from the four authored holds, with the pilot moving from fork to lift.
{
    squad.Reset();
    var roots = new[] { new Vector3(27,-108,-48), new Vector3(29,-108,-48),
        new Vector3(27,-108,-46), new Vector3(29,-108,-46) };
    var leader = new Vector3(37,-108,-44);
    bool Clear(string actor, Vector3 from, Vector3 to)
    {
        for (int i=0;i<=Count;i++)
        {
            if (i<Count && Actor(i)==actor) continue;
            var offset = (i==Count ? leader : roots[i]) - from;
            var delta = to-from;
            float dot = Vector3.Dot(offset,delta);
            if (dot>0 && (offset-delta*Math.Min(1,dot/delta.LengthSquared())).Length() < (i==Count ? 1.65f : 1.9f))
                return false;
        }
        return true;
    }
    squad.AssignRegroup(roots,Vector3.UnitX);
    for(int n=0;n<200;n++)
    {
        leader.X = Math.Min(42.6f,leader.X+.4f);
        for (int i=0;i<Count;i++)
            roots[i]=squad.Step(i,roots[i],squad.Goal(i,leader,Vector3.UnitX,true),true,dt,Clear).Position;
    }
    Check(squad.Regrouped(roots,leader,Vector3.UnitX),"jammed from fork");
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
