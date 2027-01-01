using System;
using System.Numerics;

namespace Flyboyz.Core
{
    // Speeds in adult body lengths/s, rates in body lengths/s².
    public readonly struct FlightTuning
    {
        public readonly float Cruise, Boost, Acceleration, Brake;

        public FlightTuning(float cruise, float boost, float acceleration, float brake)
        {
            Cruise = cruise;
            Boost = boost;
            Acceleration = acceleration;
            Brake = brake;
            Validate();
        }

        public static FlightTuning Precise => new FlightTuning(10, 20, 50, 80);
        public static FlightTuning Swift => new FlightTuning(12, 26, 60, 52);

        internal void Validate()
        {
            if (!(Cruise > 0 && Boost >= Cruise && Acceleration > 0 && Brake > 0)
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

        // Integrate to the instant target speed is reached, then coast for the rest of the tick.
        public static FlightStep Step(Vector3 velocity, Vector3 wish, bool boost, FlightTuning tuning, float dt)
        {
            tuning.Validate();
            if (!(dt > 0) || float.IsInfinity(dt)) throw new ArgumentOutOfRangeException(nameof(dt));
            if (!Finite(velocity) || !Finite(wish)) throw new ArgumentException("Non-finite flight input.");
            if (wish.LengthSquared() > 1) wish = Vector3.Normalize(wish);
            Vector3 target = wish * (boost ? tuning.Boost : tuning.Cruise);
            Vector3 delta = target - velocity;
            float rate = target.LengthSquared() < velocity.LengthSquared() ? tuning.Brake : tuning.Acceleration;
            float duration = delta.Length() / rate;
            float ramp = Math.Min(duration, dt);
            Vector3 next = duration <= dt ? target : velocity + delta * (dt / duration);
            return new FlightStep(next, (velocity + next) * (0.5f * ramp) + next * (dt - ramp));
        }

        private static bool Finite(Vector3 value) =>
            !float.IsInfinity(value.LengthSquared()) && !float.IsNaN(value.LengthSquared());
    }
}
