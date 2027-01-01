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
    }

    public struct FlightCameraPose
    {
        public Vector3 Position;

        /// <summary>Degrees about +Y. Zero faces +Z and 90 faces +X.</summary>
        public float Yaw;

        /// <summary>Degrees above the horizon. There is no roll, so the horizon is always level.</summary>
        public float Pitch;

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
        private float trackBlend;
        private float speedBlend;
        private float drop;
        private float ground;
        private float shortfall;
        private float returnDelay;
        private FlightCameraPose pose;

        public FlightCameraSolver(FlightCameraTuning tuning)
        {
            this.tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
        }

        public FlightCameraPose Pose => pose;

        /// <summary>Flat unit heading for camera-relative movement. Valid at every pitch.</summary>
        public Vector3 PlanarForward => Direction(yaw, 0f);

        /// <summary>Place the camera at once, for spawns, retries and character switches.</summary>
        public FlightCameraPose Snap(Vector3 newPivot, float newYaw, float newPitch, ICameraObstruction obstruction)
        {
            yaw = WrapAngle(newYaw);
            basePitch = Clamp(newPitch, -tuning.MaxPitch, tuning.MaxPitch);
            assistPitch = 0f;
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
            Follow(input.Pivot, dt);
            FeelGround(obstruction, dt);

            bool tracking = input.TrackTarget.HasValue && IsFinite(input.TrackTarget.Value);
            if (tracking)
            {
                Track(input.TrackTarget.Value, dt);
            }
            else
            {
                Look(input.LookYaw, input.LookPitch, dt);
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
            speedBlend = 0f;
            shortfall = 0f;
            returnDelay = 0f;
            FeelGround(obstruction, float.PositiveInfinity);
        }

        private void FeelGround(ICameraObstruction obstruction, float dt)
        {
            // How far the camera may sink below the pivot before its probe meets a floor, either under the
            // character or under the camera itself, such as a table he has just flown off.
            float range = tuning.FastBoomLength + tuning.MaxLag;
            float clear = range;
            float lowest = range;
            if (obstruction != null)
            {
                float radius = tuning.ProbeRadius;
                clear = obstruction.ClearDistance(pivot, -Vector3.UnitY, radius, range);
                Vector3 back = Direction(yaw + 180f, 0f);
                float reach = obstruction.ClearDistance(pivot, back, radius, tuning.FastBoomLength);
                Vector3 behind = pivot + back * MathF.Max(reach - tuning.ProbeSkin, 0f);
                lowest = MathF.Min(clear, obstruction.ClearDistance(behind, -Vector3.UnitY, radius, range));
            }

            // Rise quickly, but sink at a steady rate so leaving an edge is not a lurch.
            float want = MathF.Max(lowest - tuning.ProbeSkin, 0f);
            drop += MathF.Min((want - drop) * Blend(dt, 0.1f), 5f * dt);

            float near = 1f - SmoothStep(tuning.GroundFullHeight, tuning.GroundEndHeight, clear + tuning.ProbeRadius);
            ground += (near - ground) * Blend(dt, tuning.GroundBlendTime);
        }

        private float Pitch => Clamp(basePitch + assistPitch, -tuning.MaxPitch, tuning.MaxPitch);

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

        private void Track(Vector3 target, float dt)
        {
            basePitch = Pitch;
            assistPitch = 0f;
            assistRate = 0f;
            steepTime = 0f;

            Vector3 offset = target - pivot;
            if (offset.LengthSquared() < 1e-4f)
            {
                return;
            }

            // Heading is meaningless for a target overhead, so let go of yaw as it gets there.
            float flat = MathF.Sqrt(offset.X * offset.X + offset.Z * offset.Z);
            float turn = WrapAngle(MathF.Atan2(offset.X, offset.Z) / DegToRad - yaw);
            float wantYaw = yaw + turn * SmoothStep(0.5f, 2.5f, flat);
            yaw = WrapAngle(Spring(yaw, wantYaw, ref yawRate, tuning.TrackTime, tuning.TrackMaxTurnRate, dt));

            float elevation = MathF.Atan2(offset.Y, flat) / DegToRad;
            float wantPitch = Clamp(elevation - tuning.TrackPitchBias, tuning.TrackMinPitch, tuning.MaxPitch);
            basePitch = Spring(basePitch, wantPitch, ref trackPitchRate, tuning.TrackTime, tuning.TrackMaxTurnRate, dt);
        }

        private void Place(ICameraObstruction obstruction, float dt)
        {
            float pitch = Pitch;
            Vector3 forward = Direction(yaw, pitch);
            Vector3 up = Direction(yaw, pitch + 90f);
            Vector3 right = Direction(yaw + 90f, 0f);

            // Nearly linear at cruise speed, so the camera eases through reversals instead of copying them.
            float stretch = lag.Length() / MathF.Max(tuning.MaxLag, 1e-3f);
            Vector3 trail = lag / MathF.Sqrt(1f + stretch * stretch);
            float boom = Lerp(
                Lerp(tuning.BoomLength, tuning.GroundBoomLength, ground), tuning.FastBoomLength, speedBlend);
            float fieldOfView = Lerp(tuning.FieldOfView, tuning.FastFieldOfView, speedBlend);
            float height = tuning.Height;
            SkimFloor(pitch, fieldOfView, ref boom, ref height);
            Vector3 arm = up * height + right * (tuning.TrackShoulder * trackBlend) - forward * boom - trail;

            // Sweep from the real pivot so the camera always keeps a clear line to the character.
            float reach = arm.Length();
            Vector3 direction = arm / reach;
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

            shortfall = MathF.Min(shortfall, reach);
            float distance = reach - shortfall;

            pose.Position = pivot + direction * distance;
            pose.Yaw = yaw;
            pose.Pitch = pitch;
            pose.FieldOfView = fieldOfView;
            pose.Distance = distance;
            pose.SubjectVisibility = SmoothStep(tuning.FadeEnd, tuning.FadeStart, distance);
        }

        private void SkimFloor(float pitch, float fieldOfView, ref float boom, ref float height)
        {
            float sin = MathF.Sin(pitch * DegToRad);
            float cos = MathF.Cos(pitch * DegToRad);
            if (boom * sin - height * cos <= drop)
            {
                return;
            }

            // Rise along the view first, which lowers the body in the frame. Move in only when it would leave.
            float slope = MathF.Max(
                tuning.GroundFrameEdge * MathF.Tan(fieldOfView * 0.5f * DegToRad), height / boom);
            float rise = (boom * sin - drop) / cos;
            if (rise > slope * boom)
            {
                boom = MathF.Max(drop, 0.01f) / (sin - slope * cos);
                rise = slope * boom;
            }

            height = rise;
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
