using System;
using System.Numerics;

namespace Flyboyz.Core
{
    // Speeds in adult body lengths/s, rates in body lengths/s².
    public readonly struct FlightTuning
    {
        public readonly float Cruise, Boost, Acceleration, Brake, Turn;

        public FlightTuning(float cruise, float boost, float acceleration, float brake, float? turn = null)
        {
            Cruise = cruise;
            Boost = boost;
            Acceleration = acceleration;
            Brake = brake;
            Turn = turn ?? acceleration;
            Validate();
        }

        public static FlightTuning Precise => new FlightTuning(20, 40, 200, 320, 400);
        public static FlightTuning Swift => new FlightTuning(24, 52, 240, 208, 480);

        internal void Validate()
        {
            if (!(Cruise > 0 && Boost >= Cruise && Acceleration > 0 && Brake > 0 && Turn > 0) || float.IsInfinity(Turn)
                || float.IsInfinity(Boost) || float.IsInfinity(Acceleration) || float.IsInfinity(Brake))
                throw new ArgumentException("Flight tuning requires positive finite rates and boost >= cruise.");
        }
    }

    public readonly struct FlightStep
    {
        public readonly Vector3 Velocity, Displacement;

        internal FlightStep(Vector3 velocity, Vector3 displacement)
        {
            Velocity = velocity;
            Displacement = displacement;
        }
    }

    public static class FlightMotor
    {
        // Use the last valid horizontal heading when the camera looks straight up or down.
        public static Vector3 Heading(Vector3 view, Vector3 last)
        {
            view.Y = 0;
            if (view.LengthSquared() > 1e-6f) return Vector3.Normalize(view);
            last.Y = 0;
            return last.LengthSquared() > 1e-6f ? Vector3.Normalize(last) : Vector3.UnitZ;
        }

        // Local components are strafe, climb, forward. Preserve partial stick deflection.
        public static Vector3 Wish(Vector3 local, Vector3 heading)
        {
            if (local.LengthSquared() > 1) local = Vector3.Normalize(local);
            Vector3 forward = Heading(heading, Vector3.UnitZ);
            return Vector3.Cross(Vector3.UnitY, forward) * local.X
                + Vector3.UnitY * local.Y + forward * local.Z;
        }

        public static bool Redirecting(Vector3 velocity, Vector3 wish)
        {
            float product = velocity.LengthSquared() * wish.LengthSquared();
            return product > 1e-6f && Vector3.Dot(velocity, wish) < .98f * (float)Math.Sqrt(product);
        }

        // Integrate to the instant target speed is reached, then coast for the rest of the tick.
        public static FlightStep Step(Vector3 velocity, Vector3 wish, bool boost, FlightTuning tuning, float dt, bool continuingTurn = false)
        {
            tuning.Validate();
            if (!(dt > 0) || float.IsInfinity(dt)) throw new ArgumentOutOfRangeException(nameof(dt));
            if (!Finite(velocity) || !Finite(wish)) throw new ArgumentException("Non-finite flight input.");
            if (wish.LengthSquared() > 1) wish = Vector3.Normalize(wish);
            Vector3 target = wish * (boost ? tuning.Boost : tuning.Cruise);
            Vector3 delta = target - velocity;
            float rate = target != Vector3.Zero && (continuingTurn || Redirecting(velocity, wish))
                ? tuning.Turn : target.LengthSquared() < velocity.LengthSquared() ? tuning.Brake : tuning.Acceleration;
            float duration = delta.Length() / rate;
            float ramp = Math.Min(duration, dt);
            Vector3 next = duration <= dt ? target : velocity + delta * (dt / duration);
            return new FlightStep(next, (velocity + next) * (0.5f * ramp) + next * (dt - ramp));
        }

        // Sweep the slightly inset capsule ahead, then reserve skin clearance.
        // Clip only inward travel. A wall must not change the vertical command.
        public const float WallInset = .002f, WallGap = .01f;

        public static Vector3 ClipWall(Vector3 travel, Vector3 normal, float hitDistance)
        {
            if (Math.Abs(normal.Y) > .001f || hitDistance <= 0) return travel;
            normal.Y = 0;
            if (normal.LengthSquared() < .99f) return travel;
            normal = Vector3.Normalize(normal);
            float inward = -Vector3.Dot(travel, normal);
            if (inward <= 0) return travel;
            float room = hitDistance * (inward / travel.Length()) - WallInset - WallGap;
            return travel + normal * Math.Max(0, inward - Math.Max(0, room));
        }

        // Choose the nearest legal horizontal velocity for two upright faces.
        // Reversing away from either wall and climbing along both remain legal.
        private static Vector3 CornerVelocity(Vector3 velocity, Vector3 a, Vector3 b)
        {
            a.Y = b.Y = 0;
            a = Vector3.Normalize(a);
            b = Vector3.Normalize(b);
            float va = Vector3.Dot(velocity, a), vb = Vector3.Dot(velocity, b);
            if (va >= 0 && vb >= 0) return velocity;
            Vector3 alongA = velocity - a * va;
            if (va < 0 && Vector3.Dot(alongA, b) >= 0) return alongA;
            Vector3 alongB = velocity - b * vb;
            if (vb < 0 && Vector3.Dot(alongB, a) >= 0) return alongB;
            return new Vector3(0, velocity.Y, 0);
        }

        // Infer the blocked horizontal direction from the sweep, not individual triangle normals.
        // Keep the end-of-tick velocity (not the average speed) on unobstructed axes.
        public static Vector3 AfterContact(FlightStep step, Vector3 actual, float dt,
            Vector3 firstWall = default, Vector3 secondWall = default)
        {
            Vector3 velocity = step.Velocity;
            Vector3 lost = step.Displacement - actual;
            lost.Y = 0;
            float into = Vector3.Dot(velocity, lost);
            // At a corner the combined displacement loss looks like one diagonal
            // face. Projecting onto that fictitious tangent leaves alternating
            // sideways speed as acceleration changes direction inside the tick.
            if (Math.Abs(firstWall.X * secondWall.Z - firstWall.Z * secondWall.X) > .0001f)
                velocity = CornerVelocity(velocity, firstWall, secondWall);
            else if (lost.LengthSquared() > 1e-8f && into > 0)
                velocity -= lost * (into / lost.LengthSquared());

            // A wall seam must never turn horizontal motion into lift. Keep reversals
            // away from a ceiling even if this tick's net travel was still upward.
            float requested = step.Displacement.Y;
            if (requested * velocity.Y > 0 && Math.Sign(requested) * actual.Y + 1e-5f < Math.Abs(requested))
                velocity.Y *= Math.Max(0, actual.Y / requested);
            return velocity;
        }

        private static bool Finite(Vector3 value) =>
            !float.IsInfinity(value.LengthSquared()) && !float.IsNaN(value.LengthSquared());
    }
}
