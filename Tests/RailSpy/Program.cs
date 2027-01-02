using System;
using System.Numerics;
using Flyboyz.Core;

static void Check(bool ok, string message)
{
    if (!ok) throw new Exception(message);
}

// Intersect the ray with each fold's middle plane, independent of Unity physics.
static bool Cover(int human, Vector3 at)
{
    Vector3 eye = RailSpy.Eyes(human);
    for (int i = 0; i < 3; i++)
    {
        Vector3 center = RailSpy.Fold(i);
        Vector3 hit = Vector3.Lerp(at, eye, (center.Z - at.Z) / (eye.Z - at.Z));
        Vector3 d = Vector3.Abs(hit - center);
        if (d.X <= RailSpy.FoldSize.X / 2 && d.Y <= RailSpy.FoldSize.Y / 2) return true;
    }
    return false;
}

var memory = new RailSpy();
bool Tick(Vector3 at, float speed, double dt) => memory.Tick(at, speed, Cover(0, at), Cover(1, at), dt);
var exposed = new Vector3(-5, 0, 0);
for (int i = 0; i < 3; i++)
    Check(Cover(0, RailSpy.Perch(i)) && Cover(1, RailSpy.Perch(i)), "fold misses an eye");
Check(!Cover(0, exposed) && !Cover(1, exposed), "gap blocked");
Tick(exposed, 0, .02);
Check(!Tick(exposed, 0, .5) && memory.Warning > 0, "warning missing");
Tick(RailSpy.Start, 0, .02);
Check(memory.Warning == 0, "hid but warning persisted");
Tick(exposed, 0, .02);
Check(Tick(exposed, 0, .81) && memory.Retries == 1 && memory.Heard == 0, "spotted retry");
Tick(RailSpy.Start, 0, 2.1);
Check(!memory.Looking, "no quiet window");
Tick(exposed, 0, .1);
Check(!Tick(exposed, 0, .81) && memory.Warning == 0, "seen while looking away");
Tick(exposed, 40, .02);
Check(Tick(exposed, 40, .81), "boost not heard");
for (int i = 0; i < 60; i++) Tick(RailSpy.Perch(1), 5, .1);
Check(!memory.Listening && memory.Heard == 0, "fast crossing earned a line");
Tick(RailSpy.Perch(1), 0, 1);
var progress = memory.Progress;
Tick(exposed, 40, 0);
Check(memory.Progress == progress, "pause advanced dialogue");
Check(Tick(new Vector3(22, 0, 0), 0, .1) && memory.Progress == 0, "lost pilot");

foreach (var tuning in new[] { FlightTuning.Precise, FlightTuning.Swift })
{
    memory.Reset();
    var at = RailSpy.Start;
    var velocity = Vector3.Zero;
    int heard = 0;
    for (int goal = 1; goal <= 2; goal++)
    {
        // Strafe along the rod with the real motor, then let braking finish the crossing.
        for (int i = 0; i < 400 && memory.Heard < goal * 2; i++)
        {
            var wish = at.X < RailSpy.Perch(goal).X - 1 ? Vector3.UnitX : Vector3.Zero;
            var flight = FlightMotor.Step(velocity, wish, false, tuning, .02f);
            velocity = flight.Velocity;
            at += flight.Displacement;
            Check(!Tick(at, velocity.Length(), .02), "regular strafe failed");
            if (memory.Heard != heard)
            {
                heard = memory.Heard;
                Check(memory.Line.StartsWith("DRAFT |"), "unmarked draft");
                if (heard == 3) Check(memory.Line.Contains("Chemicals leaked at the lab"), "missing clue");
            }
        }
        Check(memory.Heard == goal * 2, "missed a listening spot");
    }
    Check(memory.Done && !Tick(exposed, 40, 4) && memory.Done, "lost completion");
}
Console.WriteLine("PASS RailSpy folds, sight and sound, retry, pause, draft clue and two flight profiles.");
