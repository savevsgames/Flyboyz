using System;
using System.Numerics;
using Flyboyz.Core;

static void Require(bool ok, string reason)
{
    if (!ok) throw new Exception(reason);
}

const float dt = .02f;
var route = new KidEscort();
bool open = true;
int checks = 0;
bool Clear(string actor, Vector3 from, Vector3 to)
{
    checks++;
    Require(actor == RescueMission.Kid, "Wrong mission permissions");
    return open || to.Z < 3;
}

var dad = Vector3.Zero;
var kid = -Vector3.UnitZ * KidEscort.Spacing;
SquadMotion Tick()
{
    var step = route.Step(kid, dad, dt, Clear);
    Require(Vector3.Distance(kid, step.Position) <= 60 * dt + .001f, "Teleport");
    kid = step.Position;
    return step.Motion;
}

foreach (float speed in new[] { 1.056f, 20, 40, 52 })
{
    dad = Vector3.Zero;
    kid = -Vector3.UnitZ * KidEscort.Spacing;
    route.Follow(dad, Vector3.UnitZ);
    for (int i = 0; i < 200; i++)
    {
        dad.Z += dt * speed;
        Tick();
        Require(dad.Z - kid.Z < 8 && dad.Z - kid.Z >= 2.49f, "Lost Dad");
    }
    for (int i = 0; i < 50; i++) Tick();
    Require(Math.Abs(dad.Z - kid.Z - KidEscort.Spacing) <= .151f, "Stop spacing");
}

dad = Vector3.Zero;
kid = Vector3.UnitY * KidEscort.Spacing;
route.Follow(dad, -Vector3.UnitY);
for (int i = 0; i < 50; i++)
{
    dad.Y -= .2f;
    Tick();
}
for (int i = 0; i < 12; i++)
{
    dad.X += .2f;
    Tick();
    Require(kid.X == 0, "Cut the pipe corner");
}
for (int i = 0; i < 50; i++)
{
    dad.X += .2f;
    Tick();
}
Require(Math.Abs(kid.Y - dad.Y) < .01f && kid.X > 9, "Failed elbow");

var mark = kid + 8 * Vector3.UnitZ;
route.WaitAt(mark);
open = false;
for (int i = 0; i < 100; i++) Tick();
Require(kid.Z < 3 && !route.AtMark && Tick() == SquadMotion.Blocked, "Closed door");
open = true;
for (int i = 0; i < 50; i++) Tick();
Require(route.AtMark && Vector3.Distance(kid, mark) <= SquadFormation.Arrival, "Missed mark");
var held = kid;
dad = Vector3.Zero;
Require(Tick() == SquadMotion.Holding && kid == held, "Left mark");

// The story waits for him here. An obstacle that never opens may delay him, not stop him.
kid = Vector3.Zero;
open = false;
route.WaitAt(mark);
int late = 0;
while (!route.AtMark && late < 500) { Tick(); late++; }
open = true;
Require(route.AtMark && late * dt > KidEscort.StuckSeconds && late * dt < 4, "Stranded at a mark");
route.Follow(dad, Vector3.UnitZ);
Tick();
Require(!route.AtMark && kid != held, "Failed resume");
var mission = new RescueMission();
Require(mission.Seal(RescueMission.Dad, RescueMission.KidPod), "Seal");
route.Release();
Require(mission.Rescue(RescueMission.KidPod), "Rescue");
int before = checks;
kid = Vector3.One;
Tick();
Require(kid == Vector3.One && checks == before && !route.Active, "Fought player");
route.Follow(dad, Vector3.UnitZ);
Tick();
Require(kid != Vector3.One, "Retry");
Console.WriteLine("PASS Kid escort, dive, turn, gate, wait, resume, Rescue and retry.");
