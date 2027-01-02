using System.Numerics;
using Flyboyz.Core;
using Flyboyz.Presentation.Flight;
using NUnit.Framework;
using Math = System.Math;

namespace Flyboyz.Tests.EditMode
{
    public sealed class LookFlightTests
    {
        private const float High = FlightGround.Range;
        private const float Tick = 0.02f;

        [Test]
        public void TheHorizonIsExactlyLevelAndSteepAnglesAreTrue()
        {
            for (float pitch = -3f; pitch <= 3f; pitch += 0.5f)
            {
                Assert.That(Forward(pitch).Climb, Is.EqualTo(0f));
                Assert.That(Forward(pitch).Forward, Is.EqualTo(1f));
            }

            foreach (float pitch in new[] { 8f, 20f, 45f, 80f })
            {
                Assert.That(LookFlight.Angle(pitch), Is.EqualTo(pitch).Within(1e-3f));
                Assert.That(LookFlight.Angle(-pitch), Is.EqualTo(-pitch).Within(1e-3f));
            }
        }

        [Test]
        public void TheAngleEasesInWithoutAJumpOrATurnBack()
        {
            float last = 0f;
            for (float pitch = 2f; pitch <= 10f; pitch += 0.01f)
            {
                float angle = LookFlight.Angle(pitch);
                Assert.That(angle - last, Is.InRange(0f, 0.03f), "at " + pitch);
                last = angle;
            }
        }

        [TestCase(45f)]
        [TestCase(-45f)]
        [TestCase(80f)]
        [TestCase(-80f)]
        public void ForwardFollowsTheLookAndBackwardReversesIt(float pitch)
        {
            LookFlight.Command forward = Forward(pitch);
            Assert.That(Math.Atan2(forward.Climb, forward.Forward) * 180 / Math.PI, Is.EqualTo(pitch).Within(0.01));
            LookFlight.Command back = LookFlight.Steer(0f, -1f, 0f, pitch, false, false, High);
            Assert.That(back.Forward, Is.EqualTo(-forward.Forward));
            Assert.That(back.Climb, Is.EqualTo(-forward.Climb));
        }

        [Test]
        public void StrafeStaysLevelAndClimbInputAdds()
        {
            LookFlight.Command command = LookFlight.Steer(1f, 0f, 0.5f, 60f, false, false, High);
            Assert.That(command.Strafe, Is.EqualTo(1f));
            Assert.That(command.Forward, Is.EqualTo(0f));
            Assert.That(command.Climb, Is.EqualTo(0.5f));
        }

        [TestCase(1f, -80f, 0f)]
        [TestCase(1f, -15f, 0f)]
        [TestCase(1f, 25f, 0f)]
        [TestCase(-1f, -60f, 0f)]
        [TestCase(-1f, 60f, 0f)]
        [TestCase(1f, 45f, 0.7071f)]
        public void OnTheFloorOnlyLookingWellUpTakesOff(float forward, float pitch, float climb)
        {
            LookFlight.Command command = LookFlight.Steer(0f, forward, 0f, pitch, false, true, 0f);
            Assert.That(command.Climb, Is.EqualTo(climb).Within(1e-3f));
            if (climb == 0f)
            {
                Assert.That(command.Forward, Is.EqualTo(forward));
            }
        }

        [Test]
        public void AShallowSkimSettlesAboveTheFloorAtFullSpeed(
            [Values] bool swift, [Values] bool boost, [Values(-10f, -20f, -29f)] float pitch)
        {
            Flight flight = Fly(swift, boost, pitch, 2.5f, 3f);
            FlightTuning tuning = swift ? FlightTuning.Swift : FlightTuning.Precise;
            Assert.That(flight.Landings, Is.EqualTo(0));
            Assert.That(flight.Lowest, Is.GreaterThan(FlightGround.Enter), "close enough to bounce or land");
            Assert.That(flight.Gap, Is.InRange(0.05f, 0.15f));
            Assert.That(flight.Velocity.Y, Is.EqualTo(0f).Within(1e-4f));
            Assert.That(flight.Velocity.Z, Is.EqualTo(boost ? tuning.Boost : tuning.Cruise).Within(0.01f));
        }

        [Test]
        public void ASteepDescentLandsOnceAndWalks(
            [Values] bool swift, [Values(-31f, -45f, -80f)] float pitch, [Values(0.06f, 0.3f, 2.5f)] float from)
        {
            Flight flight = Fly(swift, false, pitch, from, 3f);
            Assert.That(flight.Landings, Is.EqualTo(1));
            Assert.That(flight.Grounded, Is.True);
            Assert.That(flight.Velocity.Z, Is.EqualTo(FlightGround.WalkSpeed).Within(0.01f));
        }

        private struct Flight
        {
            public Vector3 Velocity;
            public float Gap, Lowest;
            public int Landings;
            public bool Grounded;
        }

        /// <summary>Holds forward over a flat floor with the real motor, in the order FlightController uses it.</summary>
        private static Flight Fly(bool swift, bool boost, float pitch, float gap, float seconds)
        {
            FlightTuning tuning = swift ? FlightTuning.Swift : FlightTuning.Precise;
            var ground = new FlightGround();
            ground.Reset(gap);
            var flight = new Flight { Gap = gap, Lowest = gap };
            for (float t = 0f; t < seconds; t += Tick)
            {
                bool was = ground.IsGrounded;
                LookFlight.Command command = LookFlight.Steer(0f, 1f, 0f, pitch, boost, was, flight.Gap, tuning.Cruise, tuning.Boost);
                Vector3 wish = FlightMotor.Wish(
                    new Vector3(command.Strafe, command.Climb, command.Forward), Vector3.UnitZ);
                ground.Observe(flight.Gap, flight.Velocity, false);
                FlightStep step = ground.Step(flight.Velocity, wish, boost, false, tuning, Tick);
                flight.Velocity = step.Velocity;
                flight.Gap += step.Displacement.Y;
                if (flight.Gap <= 0f || ground.IsGrounded)
                {
                    flight.Gap = 0f;
                    flight.Velocity.Y = 0f;
                }

                ground.Observe(flight.Gap, flight.Velocity, false);
                flight.Landings += ground.IsGrounded && !was ? 1 : 0;
                flight.Lowest = Math.Min(flight.Lowest, flight.Gap);
            }

            flight.Grounded = ground.IsGrounded;
            return flight;
        }

        private static LookFlight.Command Forward(float pitch)
        {
            return LookFlight.Steer(0f, 1f, 0f, pitch, false, false, High);
        }
    }
}
