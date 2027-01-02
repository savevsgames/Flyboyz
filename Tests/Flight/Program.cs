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
        Check(FlightTuning.Precise.Cruise == 20 && FlightTuning.Precise.Boost == 40, "Precise speeds");
        Check(FlightTuning.Swift.Cruise == 24 && FlightTuning.Swift.Boost == 52, "Swift speeds");
        foreach (var build in new[] { FlightBuild.Kid, FlightBuild.Adult })
        {
            var body = new FlightCapsule(build);
            bool adult = build == FlightBuild.Adult;
            float half = body.Height * .5f + FlightCapsule.Skin;
            float radius = body.Radius + FlightCapsule.Skin;
            Check(Math.Abs(body.CenterY - half + (adult ? .762f : .504f)) < .0001f, "sole plane");
            Check(Math.Abs(body.CenterY + half - (adult ? .878f : .676f)) < .0001f, "helmet plane");
            Check(Math.Abs(radius - (adult ? .54f : .39f)) < .0001f, "inflated radius");
            Check(body.Height > 2 * body.Radius && body.CenterY + half < 2, "4 unit tube");
        }
        var veteran = new FlightCapsule(FlightBuild.Adult, .65f);
        Check(Math.Abs(veteran.CenterY - .17f) < .0001f, "independent adult sole");
        Reject(() => new FlightCapsule(FlightBuild.Adult, float.NaN));
        CheckStamina();
        var clock = new FlyTime();
        int changes = 0;
        clock.Changed += _ => changes++;
        clock.Set(2, true, false, true);
        Check(!clock.Active, "needs a lock");
        clock.Set(3, true, true, true);
        Check(clock.EnemyTime(4) == 3.25 && clock.PlayerDeadline(4, 3.3125) == 4.25, "enemy clock and real guard");
        var energy = new FlightStamina();
        for (int i = 0; i < 200; i++) energy.Step(false, BoostTuning.Default, Dt, true);
        Check(energy.Value == 0 && !energy.Available && !energy.IsBoosting, "four second budget");
        clock.Set(7, true, true, energy.Available);
        clock.Set(8, true, true, true);
        Check(!clock.Active && changes == 2 && clock.EnemyTime(8) == 5, "release after exhaustion");
        clock.Set(9, false, true, true);
        clock.Set(10, true, true, true);
        Check(clock.Active && changes == 3, "focus rearmed");
        CheckSwiftCorner();
        CheckWallSweep();
        foreach (var t in new[] { FlightTuning.Precise, FlightTuning.Swift })
        {
            var motor = new FlightGround();
            motor.Reset(3);
            var v = Vector3.Zero;
            for (int i = 0; i < 5; i++) v = motor.Step(v, Forward, false, false, t, Dt).Velocity;
            Near(v, Forward * t.Cruise, "five ticks to cruise");
            for (int i = 0; i < 5; i++) v = motor.Step(v, -Forward, false, false, t, Dt).Velocity;
            Near(v, -Forward * t.Cruise, "five tick reverse");
            for (int i = 0; i < 4; i++) v = motor.Step(v, Vector3.UnitX, false, false, t, Dt).Velocity;
            Near(v, Vector3.UnitX * t.Cruise, "four tick turn");
            var tap = Run(t, 1, Forward, false);
            Check((tap.position + Run(t, 5, default, false, tap.velocity).position).Length() < .11f, "tap precision");
        }
        Reject(() => new FlightTuning(20, 40, 200, 320, 0));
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
            CheckGround(tuning);
            CheckSupport(tuning);
            CheckBores(tuning);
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
            Check(stop.position.Z <= (tuning.Boost == 40 ? 2.5001f : 6.5001f), "original braking envelope");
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

    static void CheckSwiftCorner()
    {
        // SlideRetryStopsAtRealCorner, analytic planes at x=6 and z=40.
        var motor = new FlightGround();
        var wish = new Vector3(.26f, 0, .966f);
        var p = Vector3.Zero;
        var v = Vector3.Zero;
        for (int tick = 0; tick < 140; ++tick)
        {
            var step = motor.Step(v, tick < 130 ? wish : -Forward, tick < 130, false, FlightTuning.Swift, Dt);
            var d = step.Displacement;
            Vector3 first = default, second = default;
            for (int pass = 0; pass < 2 && d.Length() > .00001f; ++pass)
            {
                float Hit(float room, float travel) => travel > 0 ?
                    (room - .39f + FlightMotor.WallInset) * d.Length() / travel : float.PositiveInfinity;
                float x = Hit(6 - p.X, d.X), z = Hit(40 - p.Z, d.Z);
                float nearest = Math.Min(x, z);
                if (nearest > d.Length() * 3 + .02f) break;
                var normal = x < z ? -Vector3.UnitX : -Forward;
                var clipped = FlightMotor.ClipWall(d, normal, nearest);
                if (Vector3.DistanceSquared(d, clipped) < 1e-12f) break;
                if (pass == 0) first = normal;
                else second = normal;
                d = clipped;
            }
            var previous = p;
            p += d;
            v = first == default ? step.Velocity : FlightMotor.AfterContact(step, p - previous, Dt, first, second);
            if (tick == 129)
            {
                Check(p.X >= 5.5f && p.X <= 5.615f && p.Z >= 39.5f && p.Z <= 39.615f, "Swift reached corner");
                Check(v.Length() < .1f, $"Swift corner creep: {v.Length()}");
            }
        }
        Check(p.Z < 39, "release from Swift corner");
        // The tick began moving into both walls, but ended pulling left.
        var turn = FlightMotor.Step(new Vector3(6, 0, 6), -Vector3.UnitX, true, FlightTuning.Swift, Dt);
        Check(turn.Displacement.X > 0 && turn.Velocity.X < 0, "reversal fixture");
        Near(FlightMotor.AfterContact(turn, default, Dt, -Forward, -Vector3.UnitX),
            Vector3.UnitX * turn.Velocity.X, "preserve corner reversal");
        foreach (float vertical in new[] { -1f, 1f })
        {
            var climb = FlightMotor.Step(default, new Vector3(.3f, vertical, .7f), true, FlightTuning.Swift, Dt);
            var up = Vector3.UnitY * climb.Displacement.Y;
            Near(FlightMotor.AfterContact(climb, up, Dt, -Forward, -Vector3.UnitX),
                Vector3.UnitY * climb.Velocity.Y, "corner vertical travel");
        }
    }

    static void CheckWallSweep()
    {
        foreach (var tune in new[] { FlightTuning.Precise, FlightTuning.Swift, new FlightTuning(80, 80, 800, 800, 800) })
        foreach (bool boost in new[] { false, true })
        foreach (int angle in new[] { 5, 10, 12, 15, 18, 20, 25, 30, 35, 40, 42, 45, 75, 90 })
        foreach (int pitch in new[] { 0, 10, -10, 20, -20 })
        {
            float a = angle * MathF.PI / 180, p = pitch * MathF.PI / 180;
            var tangent = new Vector3(0, MathF.Sin(p), MathF.Cos(p));
            var wish = Vector3.UnitX * MathF.Sin(a) + tangent * MathF.Cos(a);
            float expected = (boost ? tune.Boost : tune.Cruise) * MathF.Cos(a);
            // Keep the run-up identical across speed trials.
            Vector3 velocity = default, position = boost ? -Vector3.UnitX * (7 * MathF.Sin(a)) : default;
            float min = float.MaxValue, drift = 0;
            int contacts = 0;
            for (int tick = 0; tick < 390; ++tick)
            {
                var step = FlightMotor.Step(velocity, wish, boost, tune, Dt);
                var d = step.Displacement;
                float hit = (6 - .39f + FlightMotor.WallInset - position.X) * d.Length() / d.X;
                var actual = hit <= d.Length() * 3 + .02f ? FlightMotor.ClipWall(d, -Vector3.UnitX, hit) : d;
                velocity = actual == d ? step.Velocity : FlightMotor.AfterContact(step, actual, Dt);
                position += actual;
                if (position.X > 5.55f && ++contacts > 1)
                    min = Math.Min(min, Vector3.Dot(actual, tangent) / Dt);
                drift = Math.Max(drift, Math.Abs(position.Y * tangent.Z - position.Z * tangent.Y));
            }
            Check(contacts > 20 && position.X <= 5.611f, "thin wall");
            Check(min > expected * .95f - .01f, $"slide {angle} pitch {pitch} got {min} expected {expected}");
            Check(drift < .01f, "tangent drift");
        }
        var move = new Vector3(.1f, .2f, .3f);
        Near(FlightMotor.ClipWall(Forward, -Forward, 0), Forward, "ignore synthetic overlap normal");
        var slide = FlightMotor.ClipWall(move, -Vector3.UnitX, .001f);
        Near(FlightMotor.ClipWall(slide, -Vector3.UnitZ, .001f), Vector3.UnitY * .2f, "corner");
        Near(FlightMotor.ClipWall(move, Vector3.UnitX, .001f), move, "release");
        Near(FlightMotor.ClipWall(move, -Vector3.UnitY, .001f), move, "ceiling unchanged");
        Near(FlightMotor.ClipWall(move, -Vector3.Normalize(Vector3.One), .001f), move, "bore unchanged");
    }

    static void CheckStamina()
    {
        var meter = new FlightStamina();
        var tune = BoostTuning.Default;
        Reject(() => meter.Step(true, default, Dt));
        Reject(() => meter.Step(true, tune, float.NaN));
        foreach (int hz in new[] { 30, 50, 60, 144 })
        {
            float dt = 1f / hz;
            meter.Reset();
            for (int i = 0; i < hz * 6 - 1; ++i) meter.Step(true, tune, dt);
            Check(meter.IsBoosting && meter.Value > 0, "last boost tick");
            meter.Step(true, tune, dt);
            Check(!meter.Available && !meter.IsBoosting && meter.Value == 0, "empty");
            meter.Step(true, tune, .75f);
            Check(meter.Value == 0 && !meter.Available, "refill delay");
            meter.Step(true, tune, .74f);
            Check(!meter.Available, "held lockout");
            meter.Step(true, tune, .01f);
            Check(meter.Available && !meter.IsBoosting, "restart threshold");
            meter.Step(true, tune, dt);
            Check(meter.IsBoosting, "held resumes");
            meter.Step(false, tune, 3.75f);
            Check(!meter.IsBoosting && meter.Value == 1, "full refill");
            meter.Step(true, tune, 6);
            meter.Reset();
            Check(meter.Available && !meter.IsBoosting && meter.Value == 1, "respawn");
        }
    }

    static void CheckSupport(FlightTuning tuning)
    {
        var ground = new FlightGround();
        var walk = new FlightTuning(FlightGround.WalkSpeed, FlightGround.WalkSpeed,
            tuning.Acceleration, tuning.Brake);
        var step = FlightMotor.Step(Forward * walk.Cruise, Forward, false, walk, Dt);
        Near(FlightGround.WalkVelocity(step, Vector3.Zero), Vector3.Zero, "blocked walk");
        Near(FlightGround.WalkVelocity(step, step.Displacement * .5f), step.Velocity * .5f, "partial stride");
        foreach (float skin in new[] { .04f, .06f })
        foreach (int angle in new[] { 0, 5, 10, 20, 30, -30 })
        {
            const float radius = .35f, height = FlightGround.CapsuleHeight;
            float normalY = MathF.Cos(angle * MathF.PI / 180);
            float center = FlightGround.CenterY(height, skin);
            // Resting height from the distance between the lower sphere centre and plane.
            float rest = (radius + skin) / normalY + height / 2 - radius - center;
            float gap = FlightGround.Clearance(rest - FlightGround.Sole, normalY, radius, skin);
            ground.Reset(FlightGround.Range);
            ground.Observe(gap, default, false);
            Check(ground.IsGrounded && gap < .00001f, "land at skin contact");
            if (angle == 0) Check(Math.Abs(rest - .504f) < .00001f, "boot alignment");
            // A 0.3 mm shortfall used to erase all forward momentum.
            var actual = step.Displacement - Forward * .0003f;
            actual.Y = actual.Z * MathF.Tan(angle * MathF.PI / 180);
            Near(FlightGround.WalkVelocity(step, actual), step.Velocity, "slope contact");
        }
    }

    // Analytic clearance checks. The Unity suite separately exercises triangle seams and camera.
    static void CheckBores(FlightTuning tuning)
    {
        const float skin = .04f, radius = .35f + skin, half = FlightGround.CapsuleHeight * .5f;
        float center = FlightGround.CenterY(2 * half, skin);
        float top = center + half + skin;
        Check(top > .658f && Math.Abs(half + skin - center - .504f) < .00001f, "helmet and soles");
        foreach (bool boost in new[] { false, true })
        {
            Vector3 v = default, p = default;
            for (int tick = 0; tick < 110; tick++)
            {
                var step = FlightMotor.Step(v, Vector3.UnitY, boost, tuning, Dt);
                float y = Math.Min(10 - top, p.Y + step.Displacement.Y);
                v = FlightMotor.AfterContact(step, Vector3.UnitY * (y - p.Y), Dt);
                p.Y = y;
            }
            Check(Math.Abs(p.Y + top - 10) < .00001f && Math.Abs(v.Y) < .01f, "ceiling stop");
            Check(FlightMotor.Step(v, -Vector3.UnitY, boost, tuning, Dt).Displacement.Y < -.005f, "release");
            foreach (bool round in new[] { false, true })
            foreach (bool scrape in new[] { false, true })
            {
                p = v = default;
                var wish = scrape ? Vector3.Normalize(new Vector3(.25f, .15f, 1)) : Forward;
                float expected = (boost ? tuning.Boost : tuning.Cruise) * wish.Z;
                bool cruising = false;
                float slowest = float.MaxValue;
                for (int tick = 0; tick < 400 && p.Z < 52; tick++)
                {
                    var step = FlightMotor.Step(v, wish, boost, tuning, Dt);
                    var next = p + step.Displacement;
                    // Project both ends of the capsule axis into the bore's free cross-section.
                    foreach (int sign in new[] { 1, -1 })
                    {
                        float offset = center + sign * (half - .35f);
                        var point = new Vector2(next.X, next.Y + offset);
                        var edge = new Vector2(2 - radius);
                        var inside = round ? point / Math.Max(1, point.Length() / edge.X)
                                           : Vector2.Clamp(point, -edge, edge);
                        next.X = inside.X;
                        next.Y = inside.Y - offset;
                    }
                    v = FlightMotor.AfterContact(step, next - p, Dt);
                    float speed = (next.Z - p.Z) / Dt;
                    cruising |= speed >= .98f * expected;
                    if (cruising) slowest = Math.Min(slowest, speed);
                    p = next;
                }
                Check(cruising && slowest > .95f * expected && p.Z >= 52, "4-unit bore");
            }
        }
    }

    static void CheckGround(FlightTuning tuning)
    {
        var ground = new FlightGround();
        Vector3 v = default;
        float gap = 0;
        // A flat, solid floor. The PlayMode suite exercises the actual Unity probe.
        void Tick(Vector3 input, bool boost = false, bool glide = false)
        {
            ground.Observe(gap, v, glide);
            var step = ground.Step(v, input, boost, glide, tuning, Dt);
            v = step.Velocity;
            // Match FlightController on a flat floor. A supported walk consumes the residual sole gap.
            gap += ground.IsGrounded && !boost && input.Y <= 0 ? -ground.SupportGap : step.Displacement.Y;
            if (gap < 0) { gap = 0; v.Y = 0; }
            ground.Observe(gap, v, glide);
        }

        ground.Reset(0);
        Check(ground.IsGrounded && !ground.IsLowHover, "floor spawn");
        ground.Observe(.06f, default, false);
        Check(ground.IsGrounded, "retains support over small gap");
        ground.Observe(.09f, default, false);
        Check(!ground.IsGrounded && ground.IsLowHover, "leave floor");
        ground.Observe(.06f, default, false);
        Check(!ground.IsGrounded, "hysteresis");
        ground.Observe(.01f, -Vector3.UnitY * 4, false);
        Check(!ground.IsGrounded, "rapid descent");
        ground.Observe(.01f, -Vector3.UnitY, false);
        Check(ground.IsGrounded, "gentle descent");

        for (int i = 0; i < 20; i++) Tick(Forward);
        Near(v, Forward * 1.056f, "walk");
        for (int i = 0; i < 20; i++) Tick(Forward * .5f);
        Near(v, Forward * .528f, "partial walk");
        for (int i = 0; i < 20; i++) Tick(Forward);
        var climb = Vector3.Normalize(Forward + Vector3.UnitY);
        Tick(climb);
        Check(!ground.IsGrounded && gap > 0 && v.Z > 1.056f, "instant walking lift");
        for (int i = 1; i < 13; i++) Tick(climb);
        Check(Math.Abs(v.Z - 1.728f) < .0001f, "running transition");
        Tick(climb);
        Check(v.Z > 1.728f, "accelerate to flight");
        for (int i = 0; i < 60; i++) Tick(-Vector3.UnitY);
        Check(ground.IsGrounded && gap < .001f, "return to floor");

        Tick(default, true);
        Check(!ground.IsGrounded && gap > 0, "boost from rest");
        for (int i = 0; i < 40; i++) Tick(default);
        Check(gap >= FlightGround.HoverHeight && gap < .5f && ground.IsLowHover, "tap to low hover");
        float held = gap;
        for (int i = 0; i < 10; i++) Tick(default);
        Check(gap == held, "hover holds altitude");
        for (int i = 0; i < 40; i++) Tick(Forward, glide: true);
        Check(ground.IsLowHover && !ground.IsGrounded && gap == 0, "combat glide");
        Near(v, Forward * 1.728f, "glide speed");
        for (int i = 0; i < 15; i++) Tick(Forward);
        Near(v, Forward * 1.056f, "walking after touchdown");
        Check(ground.IsGrounded, "walking restored");
        Tick(Forward, true);
        Check(!ground.IsGrounded && v.Z > 1.728f && gap > 0, "boost skips run-up");
        ground.CancelLift();
        ground.Observe(.15f, default, false);
        var blocked = ground.Step(default, default, false, false, tuning, Dt);
        Near(blocked.Velocity, default, "no residual auto-lift under a ceiling");
        ground.Reset(9);
        Check(!ground.IsGrounded && !ground.IsLowHover && ground.SupportGap == 3, "air respawn");
        gap = 0;
        v = Forward * tuning.Cruise;
        for (int i = 0; i < 30; i++) Tick(Forward);
        Check(!ground.IsGrounded && v.Z == tuning.Cruise, "fast skim");
        ground.Reset(0);
        ground.Observe(FlightGround.Range, default, false);
        Check(!ground.IsGrounded && !ground.IsLowHover, "ledge");
        gap = 4;
        v = default;
        for (int i = 0; i < 100 && !ground.IsGrounded; i++) Tick(-Vector3.UnitY);
        Check(ground.IsGrounded && gap <= FlightGround.Enter, "descent from cruise");
        Tick(Vector3.UnitY);
        for (int i = 0; i < 30; i++) Tick(default);
        Check(ground.IsLowHover && gap >= FlightGround.HoverHeight, "climb tap");
        Tick(-Vector3.UnitY);
        Check(v.Y < 0, "manual descent wins");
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
