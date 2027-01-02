using System;
using System.Numerics;

namespace Flyboyz.Core
{
    // Choose by physical build. Mission identity and permissions are separate.
    public enum FlightBuild { Kid, Adult }

    public readonly struct FlightCapsule
    {
        public const float Skin = .04f;
        public readonly float Radius, Height, Sole;
        public float CenterY => Height * .5f + Skin - Sole;

        public FlightCapsule(FlightBuild build, float adultSole = .762f)
        {
            bool adult = build == FlightBuild.Adult;
            Radius = adult ? .50f : .35f;
            Height = adult ? 1.56f : FlightGround.CapsuleHeight;
            Sole = adult ? adultSole : FlightGround.Sole;
            if (!(Sole > 0 && Sole < Height + 2 * Skin)) throw new ArgumentOutOfRangeException(nameof(adultSole));
        }
    }

    // The controller samples support. Only this motor decides whether it means walking.
    public sealed class FlightGround
    {
        // Kid.json (df684cd). Playback scales with planar speed / WalkSpeed.
        public const float Sole = .504f, WalkSpeed = 1.056f, RunSpeed = 1.728f;
        // Adult-length units. Keep the soles fixed when adding clearance over the helmet.
        public const float CapsuleHeight = 1.10f;
        public const float Range = 3f, Enter = .025f, Leave = .085f, HoverHeight = .32f;
        private const float RunTime = .25f, MaxLandingSpeed = 2f;
        private float runRemaining;
        private bool turning;
        private bool lifting;

        public bool IsGrounded { get; private set; }
        public bool IsLowHover { get; private set; }
        public float SupportGap { get; private set; } = Range;

        // Unity stops one skin width outside the capsule. Put that outer surface
        // at the sole plane and use the same inflated radius for slope support.
        public static float CenterY(float height, float skin) => height * .5f + skin - Sole;

        public static float Clearance(float soleGap, float normalY, float radius, float skin) =>
            Math.Max(0, soleGap - (radius + skin) * (1f / normalY - 1f));

        // A tiny uphill sweep shortfall is not a wall normal. Keep the commanded
        // end speed for a full stride, or report only the part actually travelled.
        public static Vector3 WalkVelocity(FlightStep step, Vector3 actual)
        {
            actual.Y = 0;
            Vector3 requested = step.Displacement;
            requested.Y = 0;
            Vector3 speed = step.Velocity;
            speed.Y = 0;
            float length = requested.Length();
            if (length < 1e-6f || Vector3.Distance(requested, actual) <= .05f * length)
                return speed;
            if (Vector3.Dot(requested, actual) <= 0) return Vector3.Zero;
            return actual * (speed.Length() / Math.Max(length, actual.Length()));
        }

        public void CancelLift()
        {
            runRemaining = 0;
            lifting = false;
        }

        public void Reset(float gap)
        {
            CancelLift();
            turning = false;
            IsGrounded = false;
            Observe(gap, Vector3.Zero, false);
        }

        // gap is the vertical clearance above a supported capsule, or Range over a drop.
        public void Observe(float gap, Vector3 velocity, bool glide)
        {
            SupportGap = Math.Clamp(gap, 0, Range);
            if (SupportGap >= HoverHeight) lifting = false;
            float planarSq = velocity.X * velocity.X + velocity.Z * velocity.Z;
            bool gentle = planarSq <= RunSpeed * RunSpeed + .0001f &&
                velocity.Y >= -MaxLandingSpeed && velocity.Y <= .001f;
            IsGrounded = !lifting && !glide && (IsGrounded ? SupportGap <= Leave :
                SupportGap <= Enter && gentle);
            IsLowHover = !IsGrounded && SupportGap <= .5f;
        }

        public FlightStep Step(Vector3 velocity, Vector3 wish, bool boost, bool glide,
            FlightTuning tuning, float dt)
        {
            bool continuing = turning;
            turning = false;
            Vector3 planar = new Vector3(wish.X, 0, wish.Z);
            if (!lifting && (IsGrounded || (IsLowHover && SupportGap <= Enter)) && (boost || wish.Y > 0))
            {
                lifting = true;
                if (IsGrounded && !boost && planar.LengthSquared() > .0001f &&
                    velocity.LengthSquared() > .01f) runRemaining = RunTime;
            }
            if (wish.Y < 0 && !boost) CancelLift();
            if (boost || wish.Y <= 0 || planar.LengthSquared() <= .0001f) runRemaining = 0;

            if (IsGrounded && !lifting && !glide)
            {
                // Slow from touchdown to the walk loop over the clip's remaining 0.29 s.
                float brake = velocity.LengthSquared() > WalkSpeed * WalkSpeed &&
                    Vector3.Dot(velocity, planar) > 0 ? (RunSpeed - WalkSpeed) / .29f : tuning.Brake;
                return FlightMotor.Step(velocity, planar, false,
                    new FlightTuning(WalkSpeed, WalkSpeed, tuning.Acceleration, brake), dt);
            }

            // Even a tap or a horizontal boost clears the floor. No animation lock.
            if (lifting && wish.Y <= 0)
                wish.Y = boost ? 3.2f / tuning.Boost : 2.4f / tuning.Cruise;
            if (runRemaining > 0)
            {
                runRemaining = Math.Max(0, runRemaining - dt);
                float speed = RunSpeed - (RunSpeed - WalkSpeed) * runRemaining / RunTime;
                Vector3 along = Vector3.Normalize(planar) * speed * Math.Min(1, wish.Length());
                var horizontal = FlightMotor.Step(new Vector3(velocity.X, 0, velocity.Z),
                    along / tuning.Cruise, false, tuning, dt);
                var vertical = FlightMotor.Step(Vector3.UnitY * velocity.Y,
                    Vector3.UnitY * wish.Y, false, tuning, dt);
                return new FlightStep(horizontal.Velocity + vertical.Velocity,
                    horizontal.Displacement + vertical.Displacement);
            }
            if (glide && !lifting && !boost && wish.Y == 0 && SupportGap <= .5f)
            {
                // Floor fighting: settle to boot contact, never pull the actor down over a ledge.
                wish = planar * (RunSpeed / tuning.Cruise);
                wish.Y = -Math.Min(SupportGap / dt, MaxLandingSpeed) / tuning.Cruise;
            }
            else if (wish.Y < 0 && !boost && SupportGap < 1.5f &&
                planar.LengthSquared() * tuning.Cruise * tuning.Cruise <= RunSpeed * RunSpeed)
            {
                // Slow a controlled descent without slowing a fast pass or a dive in open air.
                wish.Y = Math.Max(wish.Y, -MaxLandingSpeed / tuning.Cruise);
            }
            // A reversal passes through zero. Finish that turn at the same rate.
            bool redirect = wish != Vector3.Zero && (continuing || FlightMotor.Redirecting(velocity, wish));
            var step = FlightMotor.Step(velocity, wish, boost, tuning, dt, redirect);
            Vector3 target = wish.LengthSquared() > 1 ? Vector3.Normalize(wish) : wish;
            turning = redirect && step.Velocity != target * (boost ? tuning.Boost : tuning.Cruise);
            return step;
        }
    }
}
