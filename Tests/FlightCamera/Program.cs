using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text.Json;
using Flyboyz.Presentation.FlightCamera;
using Flyboyz.Presentation.FlightCamera.Preview;
using Flyboyz.Presentation.Targeting;

// Checks the camera logic without Unity. Exit code is the number of failed checks.
// "--trace <file>" also writes the stations at 60 frames per second for replay.
internal static class Program
{
    private const float Radius = 0.25f;
    private static int failures;

    private static int Main(string[] args)
    {
        foreach (float rate in new[] { 30f, 60f, 144f })
        {
            Console.WriteLine($"Course at {rate} fps");
            foreach (CourseStation station in FlightCameraCourse.Stations)
            {
                CheckStation(station, Run(station, rate));
            }
        }

        CheckVerticalFlight();
        CheckReversals();
        CheckNarrowPassage();
        CheckObstruction();
        CheckPeek();
        CheckZoom();
        CheckHover();
        CheckHighSpeed();
        CheckTracking();
        CheckLockAndSwitch();
        CheckLockedSteering();
        CheckLockedInRooms();
        CheckMarker();
        CheckHorizon();
        CheckGround();
        CheckCeiling();
        CheckFrameRates();
        CheckRobustness();
        ReportFixedStep();

        int trace = Array.IndexOf(args, "--trace");
        if (trace >= 0)
        {
            WriteTrace(args[trace + 1]);
        }

        Console.WriteLine(failures == 0 ? "All checks passed" : $"{failures} checks failed");
        return failures;
    }

    // Every station: stay out of walls, keep a line to the character, keep it on screen.
    private static void CheckStation(CourseStation station, List<Frame> frames)
    {
        var world = new BoxWorld(station.Boxes);
        float wall = frames.Min(f => world.Distance(f.Pose.Position));
        bool sight = frames.All(f => world.LineClear(f.Input.Pivot, f.Pose.Position));
        float edge = frames.Max(f => Edge(f.Pose, f.Input.Pivot));
        float near = frames.Min(f => f.Pose.Distance);
        Check($"{station.Name}: wall gap {wall:0.00}, screen edge {edge:0.00}, closest {near:0.00}",
            wall >= Radius - 0.005f && sight && edge < 0.75f);
    }

    private static void CheckVerticalFlight()
    {
        List<Frame> frames = Run(Station("Vertical flight"), 60f);
        float climb = frames.Where(f => f.Time < 3.5f).Max(f => f.Pose.Pitch);
        float dive = frames.Where(f => f.Time > 4.5f).Min(f => f.Pose.Pitch);
        float near = frames.Min(f => f.Pose.Distance);
        Check($"Climb tips view up to {climb:0} and dive down to {dive:0}", climb > 35f && dive < -25f);
        Check($"Bore leaves the character readable at {near:0.00} units", near > 1.5f);
        Check("Climb never turns the heading", frames.All(f => MathF.Abs(f.Pose.Yaw) < 0.01f));
    }

    private static void CheckReversals()
    {
        List<Frame> frames = Run(Station("Rapid reversals"), 60f);
        float turn = frames.Max(f => MathF.Abs(f.Pose.Yaw));
        float tilt = frames.Max(f => MathF.Abs(f.Pose.Pitch));
        // The pivot reverses by 28 units per second in one frame. The camera should take less than half of that.
        float jolt = MaxVelocityChange(frames);
        Check($"Reversals: yaw {turn:0.0}, pitch {tilt:0.0}, largest jolt {jolt:0.0} of 28", turn < 0.01f && tilt < 15f && jolt < 14f);
    }

    private static void CheckNarrowPassage()
    {
        List<Frame> frames = Run(Station("Narrow passage"), 60f);
        float straight = frames.Where(f => f.Time > 1f && f.Time < 1.8f).Min(f => f.Pose.Distance);
        float end = frames[frames.Count - 1].Pose.Distance;
        Check($"Duct: full boom on the straight {straight:0.0}, after the corner {end:0.0}", straight > 5f && end > 4.9f);
        Check($"Duct: closest {frames.Min(f => f.Pose.Distance):0.00} at the corner", frames.Min(f => f.Pose.Distance) > 1.2f);
    }

    private static void CheckObstruction()
    {
        var wall = new BoxWorld(new[] { new CourseBox(new Vector3(0f, 0f, -3f), new Vector3(20f, 20f, 0.5f)) });
        var solver = new FlightCameraSolver(new FlightCameraTuning());
        float open = solver.Snap(Vector3.Zero, 0f, 0f, null).Distance;
        float blocked = Hold(solver, Vector3.Zero, wall, 1).Distance;
        Check($"Wall pulls in within one frame, {open:0.0} to {blocked:0.0}", blocked < 3f);

        float last = blocked;
        float fastest = 0f;
        bool overshoot = false;
        int frames = 0;
        while (last < open - 0.1f && frames < 300)
        {
            float next = Hold(solver, Vector3.Zero, null, 1).Distance;
            fastest = MathF.Max(fastest, (next - last) * 60f);
            overshoot |= next < last - 1e-4f || next > open + 1e-3f;
            last = next;
            frames++;
        }

        Check($"Open space returns smoothly in {frames / 60f:0.0} s, peak {fastest:0.0} units/s",
            !overshoot && frames > 15 && frames < 120 && fastest < 10f);

        // Backed against a wall with a ceiling on his head the camera ends up inside the body, so the body must report hidden.
        var close = new BoxWorld(new[]
        {
            new CourseBox(new Vector3(0f, 0f, -1f), new Vector3(20f, 20f, 1f)),
            new CourseBox(new Vector3(0f, 1.1f, 0f), new Vector3(20f, 1f, 20f))
        });
        FlightCameraPose tight = new FlightCameraSolver(new FlightCameraTuning()).Snap(Vector3.Zero, 0f, 0f, close);
        Check($"Backed against a wall at {tight.Distance:0.00} hides the body", tight.SubjectVisibility == 0f && open > 5f);

        // Proves the station checks can fail.
        CourseStation pillars = Station("Camera obstruction");
        var level = new BoxWorld(pillars.Boxes);
        Check("Control: without probing, the camera does enter walls",
            Run(pillars, 60f, probe: false).Any(f => level.Distance(f.Pose.Position) < 0f));
    }

    /// <summary>A wall behind him must not leave his helmet and wings over the middle of the view.</summary>
    private static void CheckPeek()
    {
        foreach (float room in new[] { 0.5f, 0.8f, 1.2f, 1.6f, 2f, 2.5f, 3.2f })
        {
            foreach (float pitch in new[] { -30f, -10f, 0f, 20f })
            {
                var world = new BoxWorld(new[] { new CourseBox(new Vector3(0f, 0f, -room - 5f), new Vector3(40f, 40f, 10f)) });
                var solver = new FlightCameraSolver(new FlightCameraTuning());
                solver.Snap(Vector3.Zero, 0f, pitch, world);
                FlightCameraPose at = Hold(solver, Vector3.Zero, world, 120);
                float top = Above(at, new Vector3(0f, 0.65f, 0f));
                Check($"Wall {room:0.0} behind, pitch {pitch:0}: {at.Distance:0.00} away, helmet at {top:0.00}, wall gap {world.Distance(at.Position):0.00}",
                    world.Distance(at.Position) >= Radius - 0.01f && (top < 0.15f || at.SubjectVisibility < 0.2f));
            }
        }
    }

    /// <summary>Height on screen in half screen heights. Zero is the middle.</summary>
    private static float Above(FlightCameraPose pose, Vector3 point)
    {
        Vector3 offset = point - pose.Position;
        float yaw = pose.Yaw * MathF.PI / 180f, pitch = pose.Pitch * MathF.PI / 180f;
        var flat = new Vector3(MathF.Sin(yaw), 0f, MathF.Cos(yaw));
        Vector3 ahead = flat * MathF.Cos(pitch) + Vector3.UnitY * MathF.Sin(pitch);
        Vector3 up = Vector3.UnitY * MathF.Cos(pitch) - flat * MathF.Sin(pitch);
        float depth = Vector3.Dot(offset, ahead);
        return depth < 0.05f ? float.NegativeInfinity : Vector3.Dot(offset, up) / (depth * MathF.Tan(pose.FieldOfView * MathF.PI / 360f));
    }

    private static void CheckZoom()
    {
        var solver = new FlightCameraSolver(new FlightCameraTuning());
        float normal = solver.Snap(Vector3.Zero, 0f, 0f, null).Distance;
        solver.AddZoom(-20f);
        float last = normal;
        float step = 0f;
        for (int i = 0; i < 60; i++)
        {
            float next = Hold(solver, Vector3.Zero, null, 1).Distance;
            step = MathF.Max(step, MathF.Abs(next - last));
            last = next;
        }

        Check($"Zoom out from {normal:0.0} to {last:0.0}, largest step {step:0.00}", MathF.Abs(last - 2f * normal) < 0.05f && step < 1f);
        int notches = 0;
        while (solver.Zoom > 0f && notches < 50)
        {
            solver.AddZoom(1f);
            notches++;
            float zoom = solver.Zoom;
            FlightCameraPose at = Hold(solver, Vector3.Zero, null, 120);
            if (zoom > 0f)
            {
                Check($"Notch {notches}: {at.Distance:0.00} back, body {at.SubjectVisibility:0.0}, edge {Edge(at, Vector3.Zero):0.00}",
                    at.SubjectVisibility > 0.6f && Edge(at, Vector3.Zero) < 0.75f);
            }
        }

        FlightCameraPose first = Hold(solver, Vector3.Zero, null, 120);
        Check($"First person after {notches} notches, {first.Distance:0.00} from him", first.Distance < 0.1f && first.SubjectVisibility == 0f);
        first = solver.Snap(new Vector3(50f, 0f, 0f), 0f, 0f, null);
        Check("A respawn keeps first person", first.Distance < 0.1f);
        solver.AddZoom(-1f);
        Check("One notch out shows him again", Hold(solver, new Vector3(50f, 0f, 0f), null, 120).SubjectVisibility > 0.6f);

        // Every station at the two ends: never in a wall, never a bad number.
        foreach (float wheel in new[] { -20f, 9f, 50f })
        {
            foreach (CourseStation station in FlightCameraCourse.Stations)
            {
                List<Frame> frames = Run(station, 60f, notches: wheel);
                var world = new BoxWorld(station.Boxes);
                float wall = frames.Min(f => world.Distance(f.Pose.Position));
                bool sight = frames.All(f => world.LineClear(f.Input.Pivot, f.Pose.Position));
                bool sane = frames.All(f => float.IsFinite(f.Pose.Position.Length() + f.Pose.Pitch + f.Pose.Yaw + f.Pose.FieldOfView));
                float pivotGap = frames.Min(f => world.Distance(f.Input.Pivot));
                Check($"Zoom {wheel:0} {station.Name}: wall gap {wall:0.00}, his own {pivotGap:0.00}",
                    wall >= MathF.Min(Radius, pivotGap) - 0.01f && sight && sane);
            }
        }
    }

    private static void CheckHover()
    {
        List<Frame> frames = Run(Station("Hovering"), 60f);
        List<Frame> still = frames.Where(f => f.Time > 2f && f.Time < 2.9f).ToList();
        float drift = still.Max(f => MathF.Abs(f.Pose.Pitch - still[0].Pose.Pitch) + MathF.Abs(f.Pose.Yaw - still[0].Pose.Yaw));
        float sway = still.Max(f => f.Pose.Position.Y) - still.Min(f => f.Pose.Position.Y);
        float look = frames[frames.Count - 1].Pose.Pitch;
        Check($"Hover: view drift {drift:0.00}, camera bob {sway:0.00} of 0.10, look up held at {look:0}",
            drift < 0.05f && sway < 0.11f && look > 45f);
    }

    private static void CheckHighSpeed()
    {
        List<Frame> frames = Run(Station("High speed"), 60f);
        float widest = frames.Max(f => f.Pose.FieldOfView);
        float longest = frames.Max(f => f.Pose.Distance);
        FlightCameraPose end = frames[frames.Count - 1].Pose;
        Check($"Speed: view {widest:0}, boom {longest:0.0}, back to {end.FieldOfView:0} and {end.Distance:0.0} after stopping",
            widest > 70f && longest < 9f && end.FieldOfView < 61f && end.Distance < 5.3f);

        // Boost in every direction, not only forward.
        float edge = 0f;
        foreach (Vector3 direction in Sphere())
        {
            var solver = new FlightCameraSolver(new FlightCameraTuning());
            solver.Snap(Vector3.Zero, 0f, 0f, null);
            for (int i = 1; i <= 90; i++)
            {
                Vector3 pivot = direction * (52f * i / 60f);
                edge = MathF.Max(edge, Edge(solver.Step(new FlightCameraInput { Pivot = pivot }, null, 1f / 60f), pivot));
            }
        }

        Check($"Speed: 52 units/s, the fastest flight profile, in any direction keeps the whole body in frame, pivot at {edge:0.00}", edge < 0.85f);
    }

    private static void CheckTracking()
    {
        float edge = 0f;
        float apart = 180f;
        string worst = "";
        foreach (Vector3 direction in Sphere())
        {
            foreach (float range in new[] { 3f, 6f, 12f, 25f })
            {
                Vector3 target = direction * range;
                var solver = new FlightCameraSolver(new FlightCameraTuning());
                solver.Snap(Vector3.Zero, 20f, 0f, null);
                FlightCameraPose pose = default;
                for (int i = 0; i < 180; i++)
                {
                    pose = solver.Step(new FlightCameraInput { TrackTarget = target }, null, 1f / 60f);
                }

                float e = MathF.Max(Edge(pose, target), Edge(pose, Vector3.Zero));
                if (e > edge)
                {
                    edge = e;
                    worst = $"{target.X:0},{target.Y:0},{target.Z:0}";
                }

                Vector3 a = Vector3.Normalize(-pose.Position);
                Vector3 b = Vector3.Normalize(target - pose.Position);
                apart = MathF.Min(apart, MathF.Acos(Math.Clamp(Vector3.Dot(a, b), -1f, 1f)) * 180f / MathF.PI);
            }
        }

        Check($"Tracking: character and target both within {edge:0.00} of the frame, worst at {worst}", edge < 0.9f);
        Check($"Tracking: at least {apart:0.0} degrees apart, more than half a body length at the boom distance", apart > 5.7f);

        List<Frame> frames = Run(Station("Target tracking"), 60f);
        float rate = 0f;
        for (int i = 1; i < frames.Count; i++)
        {
            rate = MathF.Max(rate, MathF.Abs(MathF.IEEERemainder(frames[i].Pose.Yaw - frames[i - 1].Pose.Yaw, 360f)) * 60f);
        }

        float flip = frames.Where(f => f.Time > 2.5f && f.Time < 3.9f).Max(f => MathF.Abs(f.Pose.Yaw));
        Check($"Tracking: target overhead turns the heading {flip:0.0}, fastest turn {rate:0}/s", flip < 5f && rate <= 275f);

        frames = frames.Where(f => f.Time > 7.25f).ToList();
        float release = MathF.Abs(frames[frames.Count - 1].Pose.Pitch - frames[0].Pose.Pitch)
            + MathF.Abs(frames[frames.Count - 1].Pose.Yaw - frames[0].Pose.Yaw);
        Check($"Tracking: releasing the target moves the view {release:0.0}", release < 0.1f);
    }

    private static void CheckLockAndSwitch()
    {
        List<Frame> frames = Run(Station("Lock and switch"), 60f);
        IEnumerable<Frame> Between(float from, float to) => frames.Where(f => f.Time > from && f.Time < to);
        static float Off(Frame f)
        {
            Vector3 to = f.Input.TrackTarget.Value - f.Input.Pivot;
            return MathF.Abs(MathF.IEEERemainder(MathF.Atan2(to.X, to.Z) * 180f / MathF.PI - f.Pose.Yaw, 360f));
        }

        float circling = Between(2.1f, 3.8f).Max(Off);
        Check($"Lock: circling at 3 units and 10 units/s leaves the view {circling:0.0} degrees behind", circling < 3f);

        float edge = Between(1.6f, 4.2f).Concat(Between(5f, 5.8f)).Concat(Between(6.6f, 8f)).Max(f => Edge(f.Pose, f.Input.TrackTarget.Value));
        Check($"Lock: once the view has arrived the creature stays within {edge:0.00} of the frame", edge < 0.9f);

        float turn = 0f, jerk = 0f, last = 0f;
        for (int i = 1; i < frames.Count; i++)
        {
            float rate = MathF.IEEERemainder(frames[i].Pose.Yaw - frames[i - 1].Pose.Yaw, 360f) * 60f;
            turn = MathF.Max(turn, MathF.Abs(rate));
            if (frames[i].Time > 4.2f) jerk = MathF.Max(jerk, MathF.Abs(rate - last));
            last = rate;
        }

        float arrive = Between(4.2f, 5.8f).First(f => Off(f) < 5f).Time - 4.2f;
        Check($"Switch: reaches the next creature in {arrive:0.00} s, fastest {turn:0}/s, largest change in one frame {jerk:0}/s",
            arrive < 0.9f && turn <= 271f && jerk < 90f);
    }

    // Holds a key as the input driver would and moves along the camera's heading and AimPitch.
    private static void CheckLockedSteering()
    {
        float worst = 0f, viewOnly = 0f, slowest = 0f;
        foreach (Vector3 direction in Sphere())
        {
            foreach (bool aimed in new[] { true, false })
            {
                Vector3 target = direction * 12f, pivot = Vector3.Zero;
                var solver = new FlightCameraSolver(new FlightCameraTuning());
                FlightCameraPose pose = solver.Snap(pivot, 0f, 0f, null);
                float nearest = float.MaxValue, when = 0f;
                for (int i = 0; i < 180; i++)
                {
                    pivot += FlightCameraSolver.Direction(pose.Yaw, aimed ? pose.AimPitch : pose.Pitch) * (12f / 60f);
                    pose = solver.Step(new FlightCameraInput { Pivot = pivot, TrackTarget = target, TrackTargetId = 1 }, null, 1f / 60f);
                    float d = Vector3.Distance(pivot, target);
                    if (d < nearest - 1e-3f) { nearest = d; when = i / 60f; }
                    if (d < 1f) break;
                }

                if (aimed) { worst = MathF.Max(worst, nearest); slowest = MathF.Max(slowest, when); }
                else viewOnly = MathF.Max(viewOnly, nearest);
            }
        }

        Check($"Locked steering: forward passes within {worst:0.0} of a creature anywhere around him in {slowest:0.0} s, {viewOnly:0.0} if it used the view pitch", worst < 1.6f);

        foreach (float fps in new[] { 30f, 60f, 144f })
        {
            Vector3 pivot = Vector3.Zero, target = new Vector3(0f, 0f, 4f);
            var solver = new FlightCameraSolver(new FlightCameraTuning());
            FlightCameraPose pose = solver.Snap(pivot, 0f, 0f, null);
            for (int i = 0; i < fps * 3f; i++)
            {
                pivot += FlightCameraSolver.Direction(pose.Yaw + 90f, 0f) * (10f / fps);
                pose = solver.Step(new FlightCameraInput { Pivot = pivot, TrackTarget = target, TrackTargetId = 1 }, null, 1f / fps);
            }

            Console.WriteLine($"  Note: holding sideways at 10 units/s from 4 units is {Vector3.Distance(pivot, target):0.0} away after 3 s at {fps} fps");
        }

        // The aim must not jump when a lock starts or ends.
        var easing = new FlightCameraSolver(new FlightCameraTuning());
        float aim = easing.Snap(Vector3.Zero, 0f, 0f, null).AimPitch, jump = 0f;
        for (int i = 0; i < 180; i++)
        {
            Vector3? target = i >= 30 && i < 120 ? new Vector3(0f, 8f, 8f) : (Vector3?)null;
            FlightCameraPose pose = easing.Step(new FlightCameraInput { TrackTarget = target, TrackTargetId = 1 }, null, 1f / 60f);
            jump = MathF.Max(jump, MathF.Abs(pose.AimPitch - aim));
            aim = pose.AimPitch;
            if (i == 179) Check($"Locked steering: aim moves at most {jump:0.0} degrees a frame and returns to the view, {pose.AimPitch - pose.Pitch:0.0} apart", jump <= 4.6f && MathF.Abs(pose.AimPitch - pose.Pitch) < 0.1f);
        }
    }

    // Random places for him and a creature in a plain fighting room, settled for 1.5 seconds.
    private static void CheckLockedInRooms()
    {
        foreach (float high in new[] { 8f, 12f })
        {
            BoxWorld room = Room(12f, high);
            var random = new Random(7);
            float R(float a) => ((float)random.NextDouble() * 2f - 1f) * a;
            foreach (bool atWall in new[] { false, true })
            {
                int count = 0, squeezed = 0, hidden = 0, lost = 0;
                float gap = float.MaxValue;
                while (count < 100)
                {
                    var kid = new Vector3(R(5.5f), high * 0.5f + R(high * 0.5f - 0.7f), R(5.5f));
                    var target = new Vector3(R(5.5f), high * 0.5f + R(high * 0.5f - 0.7f), R(5.5f));
                    if (atWall) kid.X = MathF.Sign(kid.X) * 5.5f;
                    Vector3 to = target - kid;
                    if (to.Length() < 1.5f || to.Length() > 10f) continue;
                    count++;
                    var solver = new FlightCameraSolver(new FlightCameraTuning());
                    FlightCameraPose pose = solver.Snap(kid, MathF.Atan2(to.X, to.Z) * 180f / MathF.PI, 0f, room);
                    for (int i = 0; i < 90; i++)
                    {
                        pose = solver.Step(new FlightCameraInput { Pivot = kid, TrackTarget = target, TrackTargetId = 1 }, room, 1f / 60f);
                        gap = MathF.Min(gap, room.Distance(pose.Position));
                    }

                    if (pose.Distance < 2f) squeezed++;
                    if (pose.SubjectVisibility < 0.5f) hidden++;
                    if (Edge(pose, target) > 1f) lost++;
                }

                float Percent(int n) => 100f * n / count;
                Check($"Room 12 across and {high} high, {(atWall ? "against a wall" : "anywhere")}: closer than 2 units {Percent(squeezed):0}%, him hidden {Percent(hidden):0}%, creature off screen {Percent(lost):0}%, wall gap {gap:0.00}",
                    Percent(squeezed) < (atWall ? 25f : 8f) && Percent(hidden) < (atWall ? 18f : 3f) && Percent(lost) < 12f && gap > 0.2f);
            }
        }

        // Backed straight into a wall with the creature in front, the worst case before.
        BoxWorld box = Room(12f, 8f);
        var back = new FlightCameraSolver(new FlightCameraTuning());
        var start = new Vector3(0f, 2f, 0f);
        back.Snap(start, 0f, 0f, box);
        float shown = 0f;
        FlightCameraPose end = default;
        for (int i = 0; i < 180; i++)
        {
            start.Z = MathF.Max(start.Z - 10f / 60f, -5.5f);
            end = back.Step(new FlightCameraInput { Pivot = start, TrackTarget = new Vector3(0f, 2f, 1f), TrackTargetId = 1 }, box, 1f / 60f);
            if (end.SubjectVisibility < 0.5f) shown += 1f / 60f;
        }

        Check($"Knocked into a wall: ends {end.Distance:0.0} units away, hidden for {shown:0.00} s, him at {Edge(end, start):0.00} and the creature at {Edge(end, new Vector3(0f, 2f, 1f)):0.00} of the frame",
            end.Distance > 3f && shown < 0.4f && Edge(end, start) < 0.95f && Edge(end, new Vector3(0f, 2f, 1f)) < 0.95f);
    }

    private static BoxWorld Room(float across, float high)
    {
        float side = across * 0.5f + 0.5f, size = across + 2f;
        return new BoxWorld(new[]
        {
            new CourseBox(new Vector3(0f, -0.5f, 0f), new Vector3(size, 1f, size)),
            new CourseBox(new Vector3(0f, high + 0.5f, 0f), new Vector3(size, 1f, size)),
            new CourseBox(new Vector3(side, high * 0.5f, 0f), new Vector3(1f, high, size)),
            new CourseBox(new Vector3(-side, high * 0.5f, 0f), new Vector3(1f, high, size)),
            new CourseBox(new Vector3(0f, high * 0.5f, side), new Vector3(size, high, 1f)),
            new CourseBox(new Vector3(0f, high * 0.5f, -side), new Vector3(size, high, 1f))
        });
    }

    private static void CheckMarker()
    {
        var pose = new FlightCameraSolver(new FlightCameraTuning()).Snap(Vector3.Zero, 30f, 10f, null);
        Vector3 At(float right, float up, float forward) => pose.Position
            + FlightCameraSolver.Direction(pose.Yaw + 90f, 0f) * right + FlightCameraSolver.Direction(pose.Yaw, pose.Pitch + 90f) * up
            + FlightCameraSolver.Direction(pose.Yaw, pose.Pitch) * forward;
        MarkerPlacement Place(Vector3 point, float radius = 0.5f)
        {
            Vector3 o = point - pose.Position;
            return TargetMarkerLayout.Place(new Vector3(
                Vector3.Dot(o, FlightCameraSolver.Direction(pose.Yaw + 90f, 0f)), Vector3.Dot(o, FlightCameraSolver.Direction(pose.Yaw, pose.Pitch + 90f)),
                Vector3.Dot(o, FlightCameraSolver.Direction(pose.Yaw, pose.Pitch))), radius, pose.FieldOfView, 16f / 9f);
        }

        MarkerPlacement centre = Place(At(0f, 0f, 10f)), far = Place(At(0f, 0f, 60f)), huge = Place(At(0f, 0f, 1f), 3f);
        Check($"Marker: fits the creature at {centre.Size:0.000}, at least {far.Size:0.000} far away, at most {huge.Size:0.00} up close",
            centre.Visible && centre.Position.Length() < 1e-3f && centre.Size > 0.08f && far.Size >= 0.03f && huge.Size < 0.8f);

        bool edges = true;
        foreach (Vector3 direction in Sphere())
        {
            MarkerPlacement m = Place(pose.Position + direction * 15f);
            Vector3 offset = direction * 15f;
            float right = Vector3.Dot(offset, FlightCameraSolver.Direction(pose.Yaw + 90f, 0f));
            edges &= float.IsFinite(m.Position.X) && float.IsFinite(m.Position.Y);
            edges &= MathF.Abs(m.Position.X) < 16f / 9f && MathF.Abs(m.Position.Y) < 1f;
            edges &= m.Visible == (Edge(pose, pose.Position + offset) <= 0.95f);
            if (!m.Visible && MathF.Abs(right) > 1f) edges &= MathF.Sign(m.Position.X) == MathF.Sign(right);
        }

        Check("Marker: a creature off screen or behind gets an arrow on the correct side, always inside the frame", edges);
    }

    private static void CheckHorizon()
    {
        // The pose cannot express roll. What can go wrong is reaching the pole, where heading flips.
        List<Frame> frames = Run(Station("Stable horizon"), 60f);
        float high = frames.Max(f => f.Pose.Pitch);
        float low = frames.Min(f => f.Pose.Pitch);
        Check($"Horizon: pitch held between {low:0} and {high:0} when pushed past both", high <= 80f && low >= -80f && high > 79f && low < -79f);

        var solver = new FlightCameraSolver(new FlightCameraTuning());
        solver.Snap(Vector3.Zero, 37f, 0f, null);
        solver.Step(new FlightCameraInput { LookPitch = 500f }, null, 1f / 60f);
        float heading = Vector3.Dot(solver.PlanarForward, FlightCameraSolver.Direction(37f, 0f));
        Check("Horizon: movement heading survives looking straight up", heading > 0.9999f && solver.PlanarForward.Y == 0f);
    }

    private static void CheckGround()
    {
        List<Frame> frames = Run(Station("Ground and take-off"), 60f);
        FlightCameraPose At(float t) => frames.First(f => f.Time >= t).Pose;
        Check($"Ground: walking sits closer at {At(1.8f).Distance:0.0}, hovering high opens to {At(7.95f).Distance:0.0}",
            At(1.8f).Distance < 4.8f && At(7.95f).Distance > At(1.8f).Distance + 0.4f);

        float up = frames.Where(f => f.Time > 5.5f && f.Time < 6.2f).Min(f => f.Pose.Distance);
        Check($"Ground: take-off never pulls in, closest {up:0.0}", up > 3.9f);
        Check($"Ground: after a dive to land the view levels to {At(9.9f).Pitch:0.0}", MathF.Abs(At(9.9f).Pitch) < 3f);

        // Standing still and looking up, one degree at a time.
        var floor = new BoxWorld(new[] { new CourseBox(new Vector3(0f, -0.5f, 0f), new Vector3(60f, 1f, 60f)) });
        var solver = new FlightCameraSolver(new FlightCameraTuning());
        var pivot = new Vector3(0f, 0.7f, 0f);
        solver.Snap(pivot, 0f, 0f, floor);
        float edge = 0f, jump = 0f, last = solver.Pose.Distance, at25 = 0f, at45 = 0f;
        for (int pitch = 1; pitch <= 80; pitch++)
        {
            FlightCameraPose pose = solver.Step(new FlightCameraInput { Pivot = pivot, LookPitch = 1f }, floor, 1f / 60f);
            edge = MathF.Max(edge, Edge(pose, pivot));
            jump = MathF.Max(jump, MathF.Abs(pose.Distance - last));
            last = pose.Distance;
            if (pitch == 25) at25 = pose.Distance;
            if (pitch == 45) at45 = pose.Distance;
        }

        Check($"Ground: looking up 25 keeps {at25:0.0} back, 45 keeps {at45:0.0}", at25 > 3.5f && at45 > 0.85f);
        Check($"Ground: looking up is smooth, {jump:0.00} per degree, pivot at {edge:0.00} of the frame", jump < 0.6f && edge < 0.72f);

        // Flying off a table edge must not make the camera jump.
        var table = new BoxWorld(new[] { new CourseBox(new Vector3(0f, -0.5f, -10f), new Vector3(20f, 1f, 20f)) });
        solver.Snap(new Vector3(0f, 0.7f, -6f), 0f, 20f, table);
        float worst = 0f;
        Vector3 before = solver.Pose.Position;
        for (int i = 1; i <= 180; i++)
        {
            FlightCameraPose pose = solver.Step(new FlightCameraInput { Pivot = new Vector3(0f, 0.7f, -6f + 5f * i / 60f) }, table, 1f / 60f);
            worst = MathF.Max(worst, Vector3.Distance(pose.Position, before) * 60f);
            before = pose.Position;
        }

        Check($"Ground: crossing a table edge at 5 units/s moves the camera at most {worst:0.0}", worst < 11f);
    }

    // Fly up into a ceiling, stay pressed against it, then drop away, for every view angle.
    private static void CheckCeiling()
    {
        var world = new BoxWorld(new[]
        {
            new CourseBox(new Vector3(0f, 10.5f, 0f), new Vector3(60f, 1f, 60f)),
            new CourseBox(new Vector3(0f, -0.5f, 0f), new Vector3(60f, 1f, 60f))
        });
        foreach (float speed in new[] { 10f, 26f })
        {
            float near = 99f, edge = 0f, gap = 99f, jump = 0f;
            string where = "";
            for (int pitch = -80; pitch <= 40; pitch += 10)
            {
                var solver = new FlightCameraSolver(new FlightCameraTuning());
                var pivot = new Vector3(0f, 5f, 0f);
                Vector3 last = solver.Snap(pivot, 0f, pitch, world).Position;
                for (int i = 0; i < 180; i++)
                {
                    float move = i < 90 ? speed : i < 120 ? 0f : -speed;
                    pivot.Y = Math.Clamp(pivot.Y + move / 60f, 5f, 9.8f);
                    FlightCameraPose pose = solver.Step(new FlightCameraInput { Pivot = pivot }, world, 1f / 60f);
                    if (pose.Distance < near) { near = pose.Distance; where = $"pitch {pitch} frame {i}"; }
                    edge = MathF.Max(edge, Edge(pose, pivot));
                    gap = MathF.Min(gap, world.Distance(pose.Position));
                    jump = MathF.Max(jump, Vector3.Distance(pose.Position, last) * 60f);
                    last = pose.Position;
                }
            }

            Check($"Ceiling at {speed} units/s: closest {near:0.00} at {where}, pivot at {edge:0.00} of the frame, gap {gap:0.00}, fastest {jump:0}",
                near > 2f && edge < 0.9f && gap > 0.2f && jump < speed + 20f);
        }

        var press = new FlightCameraSolver(new FlightCameraTuning());
        press.Snap(new Vector3(0f, 9.8f, 0f), 0f, 0f, world);
        for (int i = 0; i < 30; i++) press.Step(new FlightCameraInput { Pivot = new Vector3(0f, 9.8f, 0f), LookPitch = -5f }, world, 1f / 60f);
        float held = press.Pose.Pitch;
        press.Step(new FlightCameraInput { Pivot = new Vector3(0f, 9.8f, 0f), LookPitch = 5f }, world, 1f / 60f);
        // Flying down along the view, out from under a ceiling, must hold one straight line.
        float bend = 0f;
        foreach (int look in new[] { -40, -70 })
        {
            var leave = new FlightCameraSolver(new FlightCameraTuning { ClimbAssistPitch = 0f });
            var pivot = new Vector3(0f, 9.5f, 0f);
            FlightCameraPose pose = leave.Snap(pivot, 0f, look, world);
            float start = pose.AimPitch;
            for (int i = 0; i < 40; i++)
            {
                pivot += FlightCameraSolver.Direction(0f, pose.AimPitch) * (10f / 60f);
                pose = leave.Step(new FlightCameraInput { Pivot = pivot }, world, 1f / 60f);
                bend = MathF.Max(bend, MathF.Abs(pose.AimPitch - start));
            }
        }

        Check($"Ceiling: flying away along the view bends the path {bend:0.0} degrees", bend < 2f);

        // With climb assist at zero the view only moves with the mouse, also when backing up a slope.
        var fixedView = new FlightCameraSolver(new FlightCameraTuning { ClimbAssistPitch = 0f });
        var back = new Vector3(0f, 2f, 0f);
        fixedView.Snap(back, 0f, -45f, null);
        for (int i = 0; i < 90; i++) fixedView.Step(new FlightCameraInput { Pivot = back -= FlightCameraSolver.Direction(0f, -45f) / 6f }, null, 1f / 60f);
        Check($"Climb assist off: view stays at {fixedView.Pose.Pitch:0.0} while backing up", MathF.Abs(fixedView.Pose.Pitch + 45f) < 0.01f);
        Check($"Ceiling: looking down stops at {held:0} and comes back at once", held < -15f && press.Pose.Pitch > held + 4.9f);
    }

    private static void CheckFrameRates()
    {
        foreach (CourseStation station in FlightCameraCourse.Stations)
        {
            List<Frame> slow = Run(station, 30f);
            List<Frame> fast = Run(station, 120f);
            float end = Vector3.Distance(slow[slow.Count - 1].Pose.Position, fast[fast.Count - 1].Pose.Position);
            Check($"30 and 120 fps finish {end:0.00} apart: {station.Name}", end < 0.3f);
        }
    }

    private static void CheckRobustness()
    {
        var solver = new FlightCameraSolver(new FlightCameraTuning());
        FlightCameraPose start = solver.Snap(Vector3.Zero, 10f, 5f, null);
        FlightCameraPose paused = solver.Step(new FlightCameraInput { Pivot = Vector3.One }, null, 0f);
        Check("A zero-length frame changes nothing", paused.Position == start.Position);

        solver.Step(new FlightCameraInput { Pivot = new Vector3(float.NaN, 0f, 0f) }, null, 0.016f);
        solver.Step(new FlightCameraInput { LookYaw = float.NaN, TrackTarget = new Vector3(0f, float.NaN, 0f) }, null, 0.016f);
        solver.Step(new FlightCameraInput { TrackTarget = Vector3.Zero }, null, 0.016f);
        FlightCameraPose after = solver.Step(new FlightCameraInput(), null, 5f);
        Check("Bad input and long frames leave a valid pose", float.IsFinite(after.Position.Length() + after.Yaw + after.Pitch));

        var far = new Vector3(500f, 20f, -300f);
        FlightCameraPose moved = solver.Step(new FlightCameraInput { Pivot = far }, null, 0.016f);
        Check("A respawn snaps in one frame and keeps the heading",
            MathF.Abs(moved.Distance - start.Distance) < 0.01f && MathF.Abs(moved.Yaw - 10f) < 0.01f);

        // Leftover climb or dive tilt must not leak into the next spawn.
        var diver = new FlightCameraSolver(new FlightCameraTuning());
        diver.Snap(Vector3.Zero, 0f, 0f, null);
        for (int i = 1; i <= 90; i++) diver.Step(new FlightCameraInput { Pivot = new Vector3(0f, -12f * i / 60f, 0f) }, null, 1f / 60f);
        float diving = diver.Pose.Pitch;
        float snapped = diver.Snap(Vector3.Zero, 30f, 5f, null).Pitch;
        Check($"Snap after a dive at {diving:0} uses the requested pitch, got {snapped:0.0}", diving < -30f && MathF.Abs(snapped - 5f) < 0.01f);

        // Seeded random flight through a field of blocks.
        var random = new Random(2027);
        float R(float a) => ((float)random.NextDouble() * 2f - 1f) * a;
        float gap = float.MaxValue;
        int steps = 0;
        for (int run = 0; run < 40; run++)
        {
            var world = new BoxWorld(Enumerable.Range(0, 40).Select(_ => new CourseBox(
                new Vector3(R(12f), R(12f), R(12f)), new Vector3(1f + MathF.Abs(R(4f)), 1f + MathF.Abs(R(4f)), 1f + MathF.Abs(R(4f))), R(180f))).ToArray());
            Vector3 pivot = Vector3.Zero;
            while (world.Distance(pivot) < 0.5f) pivot = new Vector3(R(12f), R(12f), R(12f));
            var fuzz = new FlightCameraSolver(new FlightCameraTuning());
            gap = MathF.Min(gap, world.Distance(fuzz.Snap(pivot, R(180f), R(80f), world).Position));
            Vector3 velocity = Vector3.Zero;
            for (int i = 0; i < 400; i++, steps++)
            {
                if (i % 20 == 0) velocity = new Vector3(R(15f), R(15f), R(15f));
                Vector3 next = pivot + velocity / 60f;
                if (world.Distance(next) > 0.5f) pivot = next;
                FlightCameraPose pose = fuzz.Step(new FlightCameraInput
                {
                    Pivot = pivot, LookYaw = R(8f), LookPitch = R(8f),
                    TrackTarget = i / 100 % 2 == 0 ? new Vector3(R(12f), R(12f), R(12f)) : (Vector3?)null
                }, world, 1f / 60f);
                gap = MathF.Min(gap, world.Distance(pose.Position));
            }
        }

        Check($"{steps} random steps keep a wall gap of {gap:0.00}", gap >= Radius - 0.005f);
    }

    // Not a pass or fail. Shows what happens if the pivot only moves on 0.02 s ticks.
    private static void ReportFixedStep()
    {
        float Shake(bool interpolated)
        {
            var solver = new FlightCameraSolver(new FlightCameraTuning());
            solver.Snap(Vector3.Zero, 0f, 0f, null);
            float min = float.MaxValue, max = 0f;
            for (int i = 1; i < 432; i++)
            {
                double time = i / 144.0;
                float z = 12f * (float)(interpolated ? time : Math.Floor(time / 0.02) * 0.02);
                FlightCameraPose pose = solver.Step(new FlightCameraInput { Pivot = new Vector3(0f, 0f, z) }, null, 1f / 144f);
                if (i < 288) continue;
                min = MathF.Min(min, pose.Distance);
                max = MathF.Max(max, pose.Distance);
            }

            return max - min;
        }

        Console.WriteLine($"Note: at 12 units/s and 144 fps the boom shakes {Shake(false):0.000} on raw 0.02 s ticks, {Shake(true):0.000} interpolated");
    }

    private readonly struct Frame
    {
        public readonly float Time;
        public readonly FlightCameraInput Input;
        public readonly FlightCameraPose Pose;

        public Frame(float time, FlightCameraInput input, FlightCameraPose pose)
        {
            Time = time;
            Input = input;
            Pose = pose;
        }
    }

    private static List<Frame> Run(CourseStation station, float rate, bool probe = true, float notches = 0f)
    {
        BoxWorld world = probe ? new BoxWorld(station.Boxes) : null;
        var solver = new FlightCameraSolver(new FlightCameraTuning());
        solver.AddZoom(notches);
        if (notches >= 50f) solver.AddZoom(1f); // Past the nearest distance, into first person.
        var frames = new List<Frame>();
        solver.Snap(station.Sample(0f).Pivot, 0f, 0f, world);
        int count = (int)MathF.Round(station.Duration * rate);
        for (int i = 1; i <= count; i++)
        {
            CourseSample sample = station.Sample(i / rate);
            var input = new FlightCameraInput
            {
                Pivot = sample.Pivot, LookYaw = sample.LookRate.X / rate, LookPitch = sample.LookRate.Y / rate,
                TrackTarget = sample.Target, TrackTargetId = sample.Locked
            };
            frames.Add(new Frame(i / rate, input, solver.Step(input, world, 1f / rate)));
        }

        return frames;
    }

    private static FlightCameraPose Hold(FlightCameraSolver solver, Vector3 pivot, ICameraObstruction world, int frames)
    {
        for (int i = 0; i < frames; i++) solver.Step(new FlightCameraInput { Pivot = pivot }, world, 1f / 60f);
        return solver.Pose;
    }

    private static float MaxVelocityChange(List<Frame> frames)
    {
        float worst = 0f;
        for (int i = 2; i < frames.Count; i++)
        {
            Vector3 a = frames[i].Pose.Position - frames[i - 1].Pose.Position;
            Vector3 b = frames[i - 1].Pose.Position - frames[i - 2].Pose.Position;
            worst = MathF.Max(worst, (a - b).Length() * 60f);
        }

        return worst;
    }

    /// <summary>How far a point sits from screen centre at 16:9. 1 is the edge, above 1 is off screen.</summary>
    private static float Edge(FlightCameraPose pose, Vector3 point)
    {
        Vector3 offset = point - pose.Position;
        float depth = Vector3.Dot(offset, FlightCameraSolver.Direction(pose.Yaw, pose.Pitch));
        if (depth <= 0.01f) return 99f;
        float half = MathF.Tan(pose.FieldOfView * MathF.PI / 360f) * depth;
        float x = Vector3.Dot(offset, FlightCameraSolver.Direction(pose.Yaw + 90f, 0f)) / (half * 16f / 9f);
        float y = Vector3.Dot(offset, FlightCameraSolver.Direction(pose.Yaw, pose.Pitch + 90f)) / half;
        return MathF.Max(MathF.Abs(x), MathF.Abs(y));
    }

    private static IEnumerable<Vector3> Sphere()
    {
        for (int pitch = -90; pitch <= 90; pitch += 10)
            for (int yaw = 0; yaw < 360; yaw += 30)
                yield return FlightCameraSolver.Direction(yaw, pitch);
    }

    private static CourseStation Station(string name) => FlightCameraCourse.Stations.Single(s => s.Name == name);

    private static void Check(string label, bool passed)
    {
        Console.WriteLine($"  {(passed ? "ok  " : "FAIL")} {label}");
        if (!passed) failures++;
    }

    private static void WriteTrace(string path)
    {
        static float[] V(Vector3 v) => new[] { v.X, v.Y, v.Z }.Select(x => MathF.Round(x, 3)).ToArray();
        static IEnumerable<float> Creatures(CourseSample sample) => sample.Creatures == null
            ? Array.Empty<float>()
            : new float[] { sample.Locked, sample.Candidate }.Concat(sample.Creatures.SelectMany(V));
        File.WriteAllText(path, JsonSerializer.Serialize(FlightCameraCourse.Stations.Select(s => new
        {
            name = s.Name,
            boxes = s.Boxes.Select(b => V(b.Center).Concat(V(b.Size)).Append(b.Yaw)),
            frames = Run(s, 60f).Select(f => V(f.Pose.Position)
                .Concat(new[] { f.Pose.Yaw, f.Pose.Pitch, f.Pose.FieldOfView, f.Pose.SubjectVisibility }.Select(x => MathF.Round(x, 2)))
                .Concat(V(f.Input.Pivot)).Concat(Creatures(s.Sample(f.Time))))
        })));
    }

    /// <summary>Exact distance to yawed boxes, swept by stepping the remaining gap.</summary>
    private sealed class BoxWorld : ICameraObstruction
    {
        private readonly IReadOnlyList<CourseBox> boxes;

        public BoxWorld(IReadOnlyList<CourseBox> boxes) => this.boxes = boxes;

        public float Distance(Vector3 point)
        {
            float nearest = float.MaxValue;
            foreach (CourseBox box in boxes)
            {
                Vector3 offset = point - box.Center;
                var local = new Vector3(
                    Vector3.Dot(offset, FlightCameraSolver.Direction(box.Yaw + 90f, 0f)), offset.Y,
                    Vector3.Dot(offset, FlightCameraSolver.Direction(box.Yaw, 0f)));
                Vector3 q = Vector3.Abs(local) - box.Size * 0.5f;
                float inside = MathF.Min(MathF.Max(q.X, MathF.Max(q.Y, q.Z)), 0f);
                nearest = MathF.Min(nearest, Vector3.Max(q, Vector3.Zero).Length() + inside);
            }

            return nearest;
        }

        public float ClearDistance(Vector3 origin, Vector3 direction, float radius, float maxDistance)
        {
            // Same retries as FlightCameraRig when the sweep starts overlapping.
            if (Distance(origin) > radius) return Sweep(origin, direction, radius, maxDistance);
            if (Distance(origin) > radius * 0.4f) return Sweep(origin, direction, radius * 0.4f, maxDistance);
            return MathF.Max(Sweep(origin, direction, 0f, maxDistance) - radius, 0f);
        }

        private float Sweep(Vector3 origin, Vector3 direction, float radius, float maxDistance)
        {
            float travelled = 0f;
            for (int i = 0; i < 400 && travelled < maxDistance; i++)
            {
                float gap = Distance(origin + direction * travelled) - radius;
                if (gap < 0.001f) return travelled;
                travelled += gap;
            }

            return MathF.Min(travelled, maxDistance);
        }

        public bool LineClear(Vector3 from, Vector3 to)
        {
            for (int i = 0; i <= 40; i++)
                if (Distance(Vector3.Lerp(from, to, i / 40f)) <= 0f) return false;
            return true;
        }
    }
}
