using System;
using System.Numerics;

namespace Flyboyz.Presentation.FlightCamera
{
    public interface ICameraObstruction
    {
        /// <summary>
        /// Distance a sphere can travel from origin along the unit direction before touching the level,
        /// up to maxDistance. Must ignore the followed character.
        /// </summary>
        float ClearDistance(Vector3 origin, Vector3 direction, float radius, float maxDistance);
    }

    public struct FlightCameraInput
    {
        /// <summary>World position of the CameraTarget pivot, sampled after movement.</summary>
        public Vector3 Pivot;

        /// <summary>Degrees to turn this step. Positive yaw is right. Ignored while tracking.</summary>
        public float LookYaw;

        /// <summary>Degrees to tilt this step. Positive pitch is up. Ignored while tracking.</summary>
        public float LookPitch;

        /// <summary>World position to keep in frame with the pivot, or null for free look.</summary>
        public Vector3? TrackTarget;

        /// <summary>Any number that differs between targets, so a switch is not mistaken for a fast target.</summary>
        public int TrackTargetId;
    }

    public struct FlightCameraPose
    {
        public Vector3 Position;

        /// <summary>Degrees about +Y. Zero faces +Z and 90 faces +X.</summary>
        public float Yaw;

        /// <summary>Degrees above the horizon. There is no roll, so the horizon is always level.</summary>
        public float Pitch;

        /// <summary>
        /// Degrees above the horizon for flying "forward". The view pitch in free look, and the line from the pivot
        /// to the target while tracking, because the view then aims beside and below the target.
        /// </summary>
        public float AimPitch;

        public float FieldOfView;

        /// <summary>Distance from the pivot to the camera.</summary>
        public float Distance;

        /// <summary>1 when the character should be fully drawn, 0 when the camera is inside it.</summary>
        public float SubjectVisibility;
    }

    /// <summary>
    /// Third-person flight camera without engine references. Yaw only changes through look input or target
    /// tracking, never through velocity, so camera-relative movement cannot feed back into the camera.
    /// </summary>
    public sealed class FlightCameraSolver
    {
        private const float MaxStep = 0.1f;
        private const float DegToRad = MathF.PI / 180f;

        private readonly FlightCameraTuning tuning;

        private bool started;
        private Vector3 pivot;
        private Vector3 lag;
        private Vector3 velocity;
        private float yaw;
        private float yawRate;
        private float basePitch;
        private float assistPitch;
        private float assistRate;
        private float steepTime;
        private float trackPitchRate;
        private float aimOffset;
        private float aimRate;
        private bool targetKnown;
        private int targetId;
        private float targetHeading;
        private float targetPitch;
        private float targetElevation;
        private float nominalPitch;
        private float roomBehind;
        private float lift;
        private float liftRate;
        private bool lifting;
        private float side = 1f;
        private float sideRate;
        private float sideChoice = 1f;
        private float trackBlend;
        private float speedBlend;
        private float drop;
        private float rise;
        private float squeeze;
        private float lowestPitch = -90f;
        private float ground;
        private float shortfall;
        private float returnDelay;
        private float peek;
        private float peekRoom;
        private float zoom = 1f;
        private float scale = 1f;
        private FlightCameraPose pose;

        public FlightCameraSolver(FlightCameraTuning tuning)
        {
            this.tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
        }

        public FlightCameraPose Pose => pose;

        /// <summary>
        /// How far back the player wants the camera: 1 is the normal distance and 0 is first person. Survives a snap.
        /// </summary>
        public float Zoom => zoom;

        /// <summary>
        /// Wheel notches, positive to come closer. The last notch in goes to first person, because between there and
        /// the nearest distance the camera would be inside him.
        /// </summary>
        public void AddZoom(float notches)
        {
            if (!float.IsFinite(notches) || notches == 0f)
            {
                return;
            }

            float from = zoom;
            if (from <= 0f)
            {
                zoom = notches < 0f ? tuning.ZoomNearest : 0f;
                return;
            }

            zoom = MathF.Min(from * MathF.Pow(tuning.ZoomStep, notches), tuning.ZoomFarthest);
            if (zoom < tuning.ZoomNearest)
            {
                // Stop at the nearest distance first, so first person always takes a notch of its own.
                zoom = from > tuning.ZoomNearest * 1.001f ? tuning.ZoomNearest : 0f;
            }
        }

        /// <summary>Flat unit heading for camera-relative movement. Valid at every pitch.</summary>
        public Vector3 PlanarForward => Direction(yaw, 0f);

        /// <summary>Place the camera at once, for spawns, retries and character switches.</summary>
        public FlightCameraPose Snap(Vector3 newPivot, float newYaw, float newPitch, ICameraObstruction obstruction)
        {
            yaw = WrapAngle(newYaw);
            basePitch = Clamp(newPitch, -tuning.MaxPitch, tuning.MaxPitch);
            assistPitch = 0f;
            lowestPitch = -tuning.MaxPitch;
            Settle(newPivot, obstruction);
            Place(obstruction, 0f);
            return pose;
        }

        public FlightCameraPose Step(in FlightCameraInput input, ICameraObstruction obstruction, float deltaTime)
        {
            if (!IsFinite(input.Pivot))
            {
                return pose;
            }

            if (!started || Vector3.Distance(input.Pivot, pivot) > tuning.SnapDistance)
            {
                Settle(input.Pivot, obstruction);
                Place(obstruction, 0f);
                return pose;
            }

            if (!(deltaTime > 0f))
            {
                return pose;
            }

            float dt = MathF.Min(deltaTime, MaxStep);
            scale += (zoom - scale) * Blend(dt, tuning.ZoomTime);
            Follow(input.Pivot, dt);
            FeelGround(obstruction, dt);

            bool tracking = input.TrackTarget.HasValue && IsFinite(input.TrackTarget.Value);
            if (tracking)
            {
                float aim = Pitch + aimOffset;
                Track(input.TrackTarget.Value, input.TrackTargetId != targetId, ref aim, dt);
                aimOffset = aim - Pitch;
                targetId = input.TrackTargetId;
            }
            else
            {
                // Once he moves while a ceiling limits the view, the limit becomes his aim. Otherwise the view would
                // tip back as he leaves the ceiling and bend his path without any input.
                if (velocity.LengthSquared() > 1f)
                {
                    basePitch = MathF.Max(basePitch, Pitch - assistPitch);
                }

                Look(input.LookYaw, input.LookPitch, dt);

                // What a released target leaves behind fades out.
                aimOffset *= 1f - Blend(dt, tuning.TrackBlendTime);
                aimRate = 0f;
                targetKnown = false;
            }

            trackBlend += ((tracking ? 1f : 0f) - trackBlend) * Blend(dt, tuning.TrackBlendTime);
            float wantSpeed = SmoothStep(tuning.CruiseSpeed, tuning.FastSpeed, velocity.Length());
            speedBlend += (wantSpeed - speedBlend) * Blend(dt, tuning.SpeedResponseTime);

            Place(obstruction, dt);
            return pose;
        }

        private void Settle(Vector3 newPivot, ICameraObstruction obstruction)
        {
            started = true;
            pivot = newPivot;
            lag = Vector3.Zero;
            velocity = Vector3.Zero;
            basePitch = Pitch;
            assistPitch = 0f;
            assistRate = 0f;
            steepTime = 0f;
            yawRate = 0f;
            trackPitchRate = 0f;
            trackBlend = 0f;
            aimRate = 0f;
            targetKnown = false;
            lift = 0f;
            liftRate = 0f;
            lifting = false;
            side = 1f;
            sideRate = 0f;
            sideChoice = 1f;
            speedBlend = 0f;
            peek = -1f;
            shortfall = 0f;
            returnDelay = 0f;
            scale = zoom;
            FeelGround(obstruction, float.PositiveInfinity);
            aimOffset = 0f;
        }

        private void FeelGround(ICameraObstruction obstruction, float dt)
        {
            // How far the camera may sink below and rise above the pivot before its probe meets a surface, either
            // at the character or at the camera itself, such as a table he has just flown off.
            float range = tuning.FastBoomLength * MathF.Max(scale, 1f) + tuning.MaxLag;
            float floor = range;
            float lowest = range;
            float highest = range;
            roomBehind = range;
            if (obstruction != null)
            {
                Vector3 back = Direction(yaw + 180f, 0f);
                float reach = obstruction.ClearDistance(
                    pivot, back, tuning.ProbeRadius, MathF.Max(MathF.Max(tuning.FastBoomLength, tuning.BoomLength) * scale, 0.05f));
                roomBehind = reach;
                Vector3 behind = pivot + back * MathF.Max(reach - tuning.ProbeSkin, 0f);
                floor = Surface(obstruction, pivot, -Vector3.UnitY, range);
                lowest = MathF.Min(floor, Surface(obstruction, behind, -Vector3.UnitY, range));
                highest = MathF.Min(
                    Surface(obstruction, pivot, Vector3.UnitY, range), Surface(obstruction, behind, Vector3.UnitY, range));
            }

            // Give way at once, but take space back at a steady rate so leaving an edge is not a lurch.
            float margin = tuning.ProbeRadius + tuning.ProbeSkin;
            drop += Clamp((lowest - margin - drop) * Blend(dt, 0.1f), -30f * dt, 5f * dt);
            rise += Clamp(highest - margin - rise, -30f * dt, 5f * dt);

            float slope = tuning.GroundFrameEdge * MathF.Tan(tuning.FieldOfView * 0.5f * DegToRad);
            float angle = MathF.Atan(slope);
            float room = Clamp((rise + MathF.Min(Trail().Y, 0f)) * MathF.Cos(angle) / MathF.Max(tuning.CeilingMinDistance * Near, 0.05f), -1f, 1f);
            float limit = MathF.Max(-(angle + MathF.Asin(room)) / DegToRad, -tuning.MaxPitch);
            lowestPitch = MathF.Max(limit, lowestPitch - 60f * dt);

            float near = 1f - SmoothStep(tuning.GroundFullHeight, tuning.GroundEndHeight, floor);
            ground += (near - ground) * Blend(dt, tuning.GroundBlendTime);
        }

        // Offsets shrink with the distance as the camera comes in, and keep their size as it goes out.
        private float Near => MathF.Min(scale, 1f);

        private float Pitch =>
            Clamp(basePitch + assistPitch, MathF.Max(Lerp(lowestPitch, -tuning.MaxPitch, LiftBlend), -tuning.MaxPitch), tuning.MaxPitch);

        private void Follow(Vector3 newPivot, float dt)
        {
            Vector3 stepVelocity = (newPivot - pivot) / dt;
            pivot = newPivot;
            velocity += (stepVelocity - velocity) * Blend(dt, 0.1f);

            // Exact for constant velocity across the step, so trailing distance does not depend on frame rate.
            float blend = Blend(dt, tuning.LagTime);
            lag += (stepVelocity * tuning.LagTime - lag) * blend;
        }

        private void Look(float lookYaw, float lookPitch, float dt)
        {
            yawRate = 0f;
            trackPitchRate = 0f;
            lookYaw = float.IsFinite(lookYaw) ? lookYaw : 0f;
            lookPitch = float.IsFinite(lookPitch) ? lookPitch : 0f;

            if (MathF.Abs(lookYaw) + MathF.Abs(lookPitch) > 1e-4f)
            {
                yaw = WrapAngle(yaw + lookYaw);
                basePitch = Clamp(Pitch + lookPitch, -tuning.MaxPitch, tuning.MaxPitch);
                assistPitch = 0f;
                assistRate = 0f;
                steepTime = 0f;
                return;
            }

            if (tuning.ClimbAssistPitch <= 0f)
            {
                return;
            }

            float speed = velocity.Length();
            bool moving = speed >= tuning.ClimbAssistMinSpeed;
            if (!moving && ground < 0.5f)
            {
                // Hold the view while hovering.
                assistRate = 0f;
                steepTime = 0f;
                return;
            }

            // Near the ground the view stays level, so a take-off does not push the camera into the floor and a
            // landing does not end staring at it.
            float climb = moving ? MathF.Asin(Clamp(velocity.Y / speed, -1f, 1f)) / DegToRad : 0f;
            float steepness = SmoothStep(35f, 75f, MathF.Abs(climb)) * (1f - ground);
            steepTime = steepness > 0f ? steepTime + dt : 0f;
            if (steepness > 0f && steepTime < tuning.ClimbAssistDelay)
            {
                return;
            }

            float want = 0f;
            if (steepness > 0f)
            {
                float angle = tuning.ClimbAssistPitch * steepness;
                want = climb > 0f ? MathF.Max(angle - basePitch, 0f) : MathF.Min(-angle - basePitch, 0f);
            }

            assistPitch = Spring(assistPitch, want, ref assistRate, tuning.ClimbAssistTime, 120f, dt);
        }

        private void Track(Vector3 target, bool changed, ref float aim, float dt)
        {
            basePitch = Pitch;
            assistPitch = 0f;
            assistRate = 0f;
            steepTime = 0f;

            Vector3 offset = target - pivot;
            if (offset.LengthSquared() < 1e-4f)
            {
                targetKnown = false;
                return;
            }

            float flat = MathF.Sqrt(offset.X * offset.X + offset.Z * offset.Z);
            float heading = MathF.Atan2(offset.X, offset.Z) / DegToRad;
            float elevation = MathF.Atan2(offset.Y, flat) / DegToRad;
            float wantPitch = Clamp(elevation - tuning.TrackPitchBias * Near, tuning.TrackMinPitch, tuning.MaxPitch);

            nominalPitch = wantPitch;
            if (lift > 0f)
            {
                // Lifted over him, look halfway between the two.
                wantPitch = Lerp(wantPitch, Halfway(target), LiftBlend);
            }

            // Turn along with the same target, so circling it does not leave the view behind. The springs then
            // only close what remains, which after a new lock or a switch is the whole turn.
            bool carry = targetKnown && !changed;
            float carryYaw = carry ? WrapAngle(heading - targetHeading) : 0f;
            float carryPitch = carry ? wantPitch - targetPitch : 0f;
            float carryAim = carry ? elevation - targetElevation : 0f;
            targetKnown = true;
            targetHeading = heading;
            targetPitch = wantPitch;
            targetElevation = elevation;

            // Heading is meaningless for a target overhead, so let go of yaw as it gets there.
            float hold = SmoothStep(0.5f, 2.5f, flat);
            yaw = WrapAngle(yaw + Turn(carryYaw * hold, WrapAngle(heading - yaw) * hold, ref yawRate, dt));
            basePitch += Turn(carryPitch, wantPitch - basePitch, ref trackPitchRate, dt);
            aim += Turn(carryAim, elevation - aim, ref aimRate, dt);
        }

        /// <summary>Degrees to turn this step: what the target moved, plus a spring over the rest.</summary>
        private float Turn(float carry, float error, ref float rate, float dt)
        {
            float limit = tuning.TrackMaxTurnRate * dt;
            carry = Clamp(carry, -limit, limit);
            float close = Spring(0f, error - carry, ref rate, tuning.TrackTime, tuning.TrackMaxTurnRate, dt);
            return Clamp(carry + close, -limit, limit);
        }

        /// <summary>
        /// Picks a shoulder, 1 for right and -1 for left, that keeps walls from pushing the camera in. Share is how
        /// much of the distance it can then keep.
        /// </summary>
        private float ChooseSide(Vector3 behind, Vector3 right, ICameraObstruction obstruction, out float share)
        {
            float best = float.MinValue;
            float chosen = sideChoice;
            share = 0f;
            for (int i = -2; i <= 2; i++)
            {
                float choice = i * 0.5f;
                Vector3 arm = behind + right * (tuning.TrackShoulder * Near * choice);
                float reach = MathF.Max(arm.Length(), 1e-3f);
                float clear = obstruction.ClearDistance(pivot, arm / reach, tuning.ProbeRadius, reach) / reach;

                // Prefer an offset, so he does not cover the target, and prefer staying where it is.
                float score = clear + 0.1f * MathF.Abs(choice) + (choice == sideChoice ? 0.1f : 0f);
                if (score > best)
                {
                    best = score;
                    chosen = choice;
                    share = clear;
                }
            }

            return chosen;
        }

        private float LiftBlend => SmoothStep(0f, 20f, lift);

        private float Halfway(Vector3 target)
        {
            Vector3 eye = pose.Position;
            Vector3 ahead = Direction(yaw, 0f);
            float Angle(Vector3 point) => MathF.Atan2(
                point.Y - eye.Y, MathF.Max(Vector3.Dot(point - eye, ahead), 0.01f)) / DegToRad;
            return Clamp((Angle(pivot) + Angle(target)) * 0.5f, -tuning.MaxPitch, tuning.MaxPitch);
        }

        /// <summary>
        /// With a wall close behind him while tracking, there is no room to sit behind, so go up and over instead.
        /// Turning aside would work too, but would turn his controls with it.
        /// </summary>
        private Vector3 Lift(Vector3 arm, bool tracking, float dt)
        {
            float want = 0f;
            float length = MathF.Max(new Vector2(tuning.BoomLength, tuning.Height).Length() * scale, 0.05f);
            float level = MathF.Atan2(tuning.Height, tuning.BoomLength) / DegToRad - nominalPitch;
            float back = MathF.Max(roomBehind - tuning.ProbeRadius, 0.05f);

            // With the target high above, the view comes from below and needs little room behind.
            if (tracking && level > -10f && back < length * MathF.Cos(level * DegToRad))
            {
                want = MathF.Max(MathF.Acos(back / length) / DegToRad - level, 0f);
            }

            lift = MathF.Max(Spring(lift, want, ref liftRate, tuning.LiftTime, tuning.LiftMaxRate, dt), 0f);
            if (lift < 0.01f)
            {
                return arm;
            }

            // Under a low ceiling come closer, rather than back into the wall.
            float angle = MathF.Min(level + lift, 89f);
            float sin = MathF.Max(MathF.Sin(angle * DegToRad), 1e-3f);
            Vector3 over = Direction(yaw + 180f, angle) * MathF.Min(length, MathF.Max(rise, 0.5f) / sin);
            return Vector3.Lerp(arm, over, LiftBlend);
        }

        private void Place(ICameraObstruction obstruction, float dt)
        {
            float pitch = Pitch;
            Vector3 forward = Direction(yaw, pitch);
            Vector3 up = Direction(yaw, pitch + 90f);
            Vector3 right = Direction(yaw + 90f, 0f);

            Vector3 trail = Trail();
            float boom = Lerp(
                Lerp(tuning.BoomLength, tuning.GroundBoomLength, ground), tuning.FastBoomLength, speedBlend);
            boom = MathF.Max(boom * scale, 0.05f);
            float fieldOfView = Lerp(tuning.FieldOfView, tuning.FastFieldOfView, speedBlend);
            float height = tuning.Height * scale;
            SkimSurfaces(pitch, fieldOfView, trail.Y, dt, ref boom, ref height);
            Vector3 arm = up * height - forward * boom;
            if (targetKnown && obstruction != null)
            {
                // Looking past a shoulder is enough beside a wall. Go over him only when no shoulder has room.
                ChooseSide(arm - trail, right, obstruction, out float share);
                lifting = share < (lifting ? 0.8f : 0.6f);
            }

            arm = Lift(arm, targetKnown && lifting, dt) - trail;
            if (targetKnown && obstruction != null)
            {
                sideChoice = ChooseSide(arm, right, obstruction, out _);
            }

            side = Spring(side, sideChoice, ref sideRate, tuning.LiftTime, 4f, dt);
            arm += right * (tuning.TrackShoulder * Near * side * trackBlend);
            fieldOfView = Lerp(fieldOfView, MathF.Max(fieldOfView, tuning.LiftFieldOfView), LiftBlend);

            arm = Peek(arm, obstruction, dt);

            // Sweep from the real pivot so the camera always keeps a clear line to the character.
            float reach = arm.Length();
            Vector3 direction = reach > 1e-4f ? arm / reach : -forward;
            float clear = reach;
            if (obstruction != null)
            {
                float hit = obstruction.ClearDistance(pivot, direction, tuning.ProbeRadius, reach);
                clear = hit < reach ? MathF.Max(hit - tuning.ProbeSkin, 0f) : reach;
            }

            // Pull in at once, wait a moment, then ease back out.
            float needed = reach - clear;
            if (needed >= shortfall)
            {
                shortfall = needed;
                returnDelay = needed > 0f ? tuning.ReturnDelay : 0f;
            }
            else if (returnDelay > 0f)
            {
                returnDelay -= dt;
            }
            else
            {
                shortfall += (needed - shortfall) * Blend(dt, tuning.ReturnTime);
            }

            if (peek > 0f)
            {
                // Rising shortens the arm. What the longer arm lost to the wall must not be taken off again.
                shortfall = MathF.Min(shortfall, MathF.Max(needed, reach - pose.Distance));
            }

            shortfall = MathF.Min(shortfall, reach);
            float distance = reach - shortfall;

            pose.Position = pivot + direction * distance;
            pose.Yaw = yaw;
            pose.Pitch = pitch;
            pose.AimPitch = pitch + aimOffset;
            pose.FieldOfView = fieldOfView;
            pose.Distance = distance;
            pose.SubjectVisibility = SmoothStep(tuning.FadeEnd, tuning.FadeStart, distance);
        }

        /// <summary>
        /// A wall behind him pushes the camera in along its arm until his helmet and wings fill the view. In free look
        /// rise over his head instead and look past him. Tracking has Lift for this.
        /// </summary>
        private Vector3 Peek(Vector3 arm, ICameraObstruction obstruction, float dt)
        {
            float length = arm.Length();
            bool settled = peek < 0f; // after a snap there is nothing to ease from
            peek = MathF.Max(peek, 0f);
            float want = 0f;
            if (obstruction != null && !targetKnown && length > tuning.PeekEnd)
            {
                // Only for a wall. SkimSurfaces has dealt with a floor or ceiling, which leaves room straight behind him.
                float room = obstruction.ClearDistance(pivot, arm / length, tuning.ProbeRadius, length);
                room = MathF.Max(room, MathF.Min(roomBehind, length));
                peekRoom = settled || room < peekRoom ? room : peekRoom + (room - peekRoom) * Blend(dt, tuning.ReturnTime);
                if (room < length - 0.01f)
                {
                    want = 1f - SmoothStep(tuning.PeekEnd, tuning.PeekStart, peekRoom);
                }
            }

            peek = settled ? want : peek + (want - peek) * Blend(dt, tuning.PeekTime);
            if (peek < 0.001f)
            {
                return arm;
            }

            // Along the view's own axes, so he keeps his place on screen whether the player looks up or down.
            float height = MathF.Min(tuning.PeekHeight, MathF.Max(rise, 0f));
            Vector3 over = Direction(yaw, Pitch + 90f) * height - Direction(yaw, Pitch) * MathF.Max(peekRoom - tuning.ProbeSkin, 0f);
            return Vector3.Lerp(arm, over, peek);
        }

        private Vector3 Trail()
        {
            // Nearly linear at cruise speed, so the camera eases through reversals instead of copying them.
            float stretch = lag.Length() / MathF.Max(tuning.MaxLag, 1e-3f);
            Vector3 trail = lag * (Near / MathF.Sqrt(1f + stretch * stretch));

            // Trailing may use up half the space to a floor or ceiling, never push the camera into it.
            trail.Y = Clamp(trail.Y, -0.5f * MathF.Max(rise, 0f), 0.5f * MathF.Max(drop, 0f));
            return trail;
        }

        private float Surface(ICameraObstruction obstruction, Vector3 from, Vector3 direction, float range)
        {
            float clear = obstruction.ClearDistance(from, direction, tuning.ProbeRadius, range);
            if (clear > tuning.ProbeRadius)
            {
                return clear + tuning.ProbeRadius;
            }

            // Measure close surfaces with a thin probe, because the pivot can be nearer than the camera's own radius.
            const float thin = 0.05f;
            return obstruction.ClearDistance(from, direction, thin, range) + thin;
        }

        private void SkimSurfaces(float pitch, float fieldOfView, float trailing, float dt, ref float boom, ref float height)
        {
            float sin = MathF.Sin(pitch * DegToRad);
            float cos = MathF.Cos(pitch * DegToRad);
            float slope = tuning.GroundFrameEdge * MathF.Tan(fieldOfView * 0.5f * DegToRad);

            // Slide across the view first, which moves the body up or down in the frame. Move in only when it
            // would leave.
            float below = drop - trailing;
            float above = rise + trailing;
            float fits = boom;
            float lowSlope = MathF.Max(slope, height / boom);
            if (boom * sin - height * cos > below)
            {
                float closing = sin - lowSlope * cos;
                fits = closing > 1e-3f ? MathF.Min(boom, MathF.Max(below, 0.01f) / closing) : boom;
            }
            else if (height * cos - boom * sin > above)
            {
                float closing = -sin - slope * cos;
                fits = closing > 1e-3f ? MathF.Min(boom, MathF.Max(above, 0.01f) / closing) : boom;
            }

            // Move in at a limited speed when he leaves a ceiling, where the space changes faster than he does.
            // Looking up from a floor follows the player's own input, so there it keeps pace.
            float change = boom - fits - squeeze;
            squeeze += dt > 0f && pitch < 0f ? Clamp(change, -30f * dt, 30f * dt) : change;
            boom = MathF.Max(boom - squeeze, 0.05f);

            height = MathF.Min(MathF.Min(height, lowSlope * boom), (above + boom * sin) / cos);
            height = MathF.Max(height, (boom * sin - below) / cos);
        }

        /// <summary>Unit vector for a heading and elevation in degrees, +Y up, +Z forward, +X right.</summary>
        public static Vector3 Direction(float yawDegrees, float pitchDegrees)
        {
            float y = yawDegrees * DegToRad;
            float p = pitchDegrees * DegToRad;
            return new Vector3(MathF.Sin(y) * MathF.Cos(p), MathF.Sin(p), MathF.Cos(y) * MathF.Cos(p));
        }

        private static float Spring(float value, float target, ref float rate, float time, float maxRate, float dt)
        {
            // Closed-form critically damped spring. Limiting the error limits the turn rate.
            float omega = 2f / MathF.Max(time, 1e-3f);
            float limit = maxRate * time;
            float error = Clamp(value - target, -limit, limit);
            float anchor = value - error;
            float c = rate + omega * error;
            float decay = MathF.Exp(-omega * dt);
            rate = (rate - omega * c * dt) * decay;
            return anchor + (error + c * dt) * decay;
        }

        private static float Blend(float dt, float time) => 1f - MathF.Exp(-dt / MathF.Max(time, 1e-3f));

        private static float SmoothStep(float from, float to, float value)
        {
            float t = Clamp((value - from) / MathF.Max(to - from, 1e-4f), 0f, 1f);
            return t * t * (3f - 2f * t);
        }

        private static float WrapAngle(float degrees) => degrees - 360f * MathF.Floor((degrees + 180f) / 360f);

        private static float Lerp(float a, float b, float t) => a + (b - a) * t;

        private static float Clamp(float value, float min, float max) => MathF.Min(MathF.Max(value, min), max);

        private static bool IsFinite(Vector3 v) => float.IsFinite(v.X) && float.IsFinite(v.Y) && float.IsFinite(v.Z);
    }
}
