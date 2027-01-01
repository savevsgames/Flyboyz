using System;
using System.Numerics;
using Flyboyz.Core;

internal static class Program
{
    const float Dt = 0.02f;
    static int checks;
    static readonly Vector3 Forward = Vector3.UnitZ;

    static void Check(bool satisfied, string label)
    {
        if (!satisfied) throw new Exception(label);
        checks++;
    }

    static void Near(Vector3 actual, Vector3 expected, string label) =>
        Check(Vector3.Distance(actual, expected) < 0.0001f, $"{label}: {actual} != {expected}");

    static void Reject(Action attempt)
    {
        try { attempt(); }
        catch (ArgumentException) { checks++; return; }
        throw new Exception("Invalid parameters accepted");
    }

    static void Main()
    {
        Near(FlightMotor.Heading(Vector3.UnitY, Vector3.UnitX), Vector3.UnitX, "vertical view");
        Near(FlightMotor.Heading(-Vector3.UnitY, default), Forward, "initial fallback");
        Near(FlightMotor.Wish(Vector3.UnitX, Vector3.UnitX), -Forward, "turned right");
        Near(FlightMotor.Wish(Forward * .3f, new Vector3(0, 4, 2)), Forward * .3f, "analog");
        Near(FlightMotor.Wish(Vector3.One, Forward), Vector3.Normalize(Vector3.One), "diagonal");
        Near(FlightMotor.Wish(-Vector3.UnitY, -Forward), -Vector3.UnitY, "descend");
        Reject(() => FlightMotor.Step(default, default, false, default, Dt));
        Reject(() => FlightMotor.Step(default, default, false, FlightTuning.Precise, 0));
        Reject(() => FlightMotor.Step(default, new Vector3(float.NaN), false, FlightTuning.Precise, Dt));
        Reject(() => new FlightTuning(10, 5, 1, 1));
        Reject(() => new FlightTuning(1, 5, 1, float.PositiveInfinity));
        foreach (var tuning in new[] { FlightTuning.Precise, FlightTuning.Swift })
        {
            foreach (bool boost in new[] { false, true })
            foreach (int degrees in new[] { 15, 45, 75, 90 })
            {
                float angle = degrees * MathF.PI / 180;
                var input = new Vector3(MathF.Sin(angle), 0, MathF.Cos(angle));
                float speed = boost ? tuning.Boost : tuning.Cruise;
                var step = FlightMotor.Step(input * speed, input, boost, tuning, Dt);
                var slide = new Vector3(0, 0, step.Displacement.Z);
                Near(FlightMotor.AfterContact(step, slide + Vector3.UnitY * .003f, Dt),
                    Forward * (input.Z * speed), "wall seam");
            }
            var up = FlightMotor.Step(default, Vector3.UnitY, false, tuning, Dt);
            Near(FlightMotor.AfterContact(up, default, Dt), default, "ceiling");
            Near(FlightMotor.AfterContact(up, up.Displacement, Dt), up.Velocity, "unblocked climb");
            var diagonal = FlightMotor.Step(Forward * tuning.Cruise, Forward, false, tuning, Dt);
            var tangent = (Forward + Vector3.UnitX) * .5f;
            Near(FlightMotor.AfterContact(diagonal, tangent * diagonal.Displacement.Z, Dt),
                tangent * tuning.Cruise, "angled wall");

            var first = FlightMotor.Step(default, Forward, false, tuning, Dt);
            Near(first.Velocity, Forward * tuning.Acceleration * Dt, "acceleration");
            Near(first.Displacement, first.Velocity * (Dt / 2), "ramp");
            var cruise = Run(tuning, 50, Forward, false);
            Near(cruise.velocity, Forward * tuning.Cruise, "cruise");
            Near(cruise.position, Forward * (tuning.Cruise - tuning.Cruise * tuning.Cruise /
                (2 * tuning.Acceleration)), "distance at 1s");
            var full = Run(tuning, 50, Forward, true);
            Near(full.velocity, Forward * tuning.Boost, "boost");
            Near(Run(tuning, 50, Vector3.One, true).velocity,
                Vector3.Normalize(Vector3.One) * tuning.Boost, "boost clamp");
            Near(Run(tuning, 50, Forward, false, full.velocity).velocity, cruise.velocity, "boost release");
            Near(Run(tuning, 50, -Forward, true, full.velocity).velocity, -full.velocity, "reverse");
            var stop = Run(tuning, 100, default, false, full.velocity);
            Near(stop.velocity, default, "hover");
            Near(stop.position, Forward * tuning.Boost * tuning.Boost / (2 * tuning.Brake), "stop distance");
            Near(FlightMotor.Step(stop.velocity, default, true, tuning, Dt).Displacement, default, "no drift");
            var reference = Replay(tuning, 50);
            foreach (int fps in new[] { 30, 60, 144 })
                Near(Replay(tuning, fps), reference, "fixed tick replay at " + fps);
            Console.WriteLine($"Boost {tuning.Boost}, braking distance {stop.position.Z:F2} body lengths");
        }
        Console.WriteLine($"{checks} checks passed");
    }

    static (Vector3 position, Vector3 velocity) Run(FlightTuning t, int ticks, Vector3 input,
        bool boost, Vector3 velocity = default)
    {
        Vector3 position = default;
        for (int i = 0; i < ticks; i++)
        {
            var step = FlightMotor.Step(velocity, input, boost, t, Dt);
            velocity = step.Velocity;
            position += step.Displacement;
        }
        return (position, velocity);
    }

    // Same tick-indexed input with different numbers of simulation ticks per render frame.
    static Vector3 Replay(FlightTuning t, int fps)
    {
        int tick = 0;
        Vector3 velocity = default, position = default;
        for (int frame = 1; frame <= fps * 3; frame++)
            while (tick < frame * 50 / fps)
            {
                Vector3 input = tick < 35 ? Forward : tick < 65 ? Vector3.UnitY :
                    tick < 110 ? -Vector3.UnitX : default;
                var step = FlightMotor.Step(velocity, input, tick < 25, t, Dt);
                velocity = step.Velocity;
                position += step.Displacement;
                tick++;
            }
        return position;
    }
}
