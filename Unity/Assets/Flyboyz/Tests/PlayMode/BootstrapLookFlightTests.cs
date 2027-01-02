using System.Collections;
using Flyboyz.Core;
using Flyboyz.Presentation.Flight;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Flyboyz.Tests.PlayMode
{
    /// <summary>W and S follow the look direction. Same fixture and devices as the rest of the class.</summary>
    public sealed partial class BootstrapFlightTests
    {
        // Open floor beside the tube, 75 units long.
        private static readonly Vector3 Lane = new Vector3(-12f, FlightGround.Sole, -25f);

        private int groundChanges;
        private float slowest, lowest;

        [UnityTest, Timeout(60000)]
        public IEnumerator NearTheHorizonHeKeepsHisHeight([Values(0f, 2.5f, -2.5f)] float pitch)
        {
            yield return StartAt(3f, pitch);
            float height = flight.transform.position.y;
            yield return Hold(1f, Key.W);
            Assert.That(flight.transform.position.y, Is.EqualTo(height).Within(1e-4f));
            Assert.That(flight.Velocity.z, Is.EqualTo(20f).Within(0.01f));
            AssertTilt(0f);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator ForwardAndBackFollowTheLook(
            [Values(20f, 45f, 80f, -20f, -45f, -80f)] float pitch, [Values(Key.W, Key.S)] Key key)
        {
            yield return StartAt(12f, pitch);
            yield return Hold(0.6f, key);
            float sign = key == Key.W ? 1f : -1f;
            Vector3 velocity = flight.Velocity;
            Assert.That(velocity.magnitude, Is.EqualTo(20f).Within(0.05f));
            Assert.That(Vector3.Angle(velocity, sign * Camera.main.transform.forward), Is.LessThan(3f));
            Assert.That(ViewPitch(), Is.EqualTo(pitch).Within(0.2f), "the view tipped by itself");

            bool up = sign * pitch > 0f;
            AssertPlaying(Mathf.Abs(pitch) < 60f ? FlightClipSelector.FlyForward
                : up ? FlightClipSelector.Climb : FlightClipSelector.Dive);
            // At normal speed his pose leans head-up, so he tilts less on a climb and more on a dive.
            AssertTilt(Mathf.Abs(pitch) < 60f ? sign * pitch * (up ? 0.6f : 1.25f) : 0f);
            if (key == Key.W)
            {
                Capture("Look" + pitch);
            }

            yield return Hold(1f);
            AssertTilt(0f);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator BoostFollowsTheLook()
        {
            yield return StartAt(3f, 45f);
            yield return Hold(0.8f, Key.W, Key.LeftShift);
            Assert.That(flight.Velocity.magnitude, Is.EqualTo(40f).Within(0.1f));
            Assert.That(Vector3.Angle(flight.Velocity, Camera.main.transform.forward), Is.LessThan(3f));
            AssertPlaying(FlightClipSelector.Boost);
            AssertTilt(45f);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator AShallowDiveSkimsTheFloorAtFullSpeed([Values] bool boost)
        {
            yield return StartAt(2f, -20f);
            Key[] keys = boost ? new[] { Key.W, Key.LeftShift } : new[] { Key.W };
            yield return Hold(0.4f, keys);
            yield return Watch(1.5f, keys);
            float speed = boost ? 40f : 20f;
            Assert.That(groundChanges, Is.EqualTo(0));
            Assert.That(flight.IsGrounded, Is.False);
            Assert.That(slowest, Is.GreaterThan(speed * Mathf.Cos(20f * Mathf.Deg2Rad) - 0.1f));
            Assert.That(lowest, Is.GreaterThan(FlightGround.Enter));
            Assert.That(flight.GroundDistance, Is.InRange(0.05f, 0.15f));
            Assert.That(flight.Velocity.z, Is.EqualTo(speed).Within(0.05f));
            Assert.That(flight.Velocity.y, Is.EqualTo(0f).Within(1e-3f));
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator ASteepDiveLandsOnceThenWalks([Values(-35f, -45f, -75f)] float pitch)
        {
            yield return StartAt(3f, pitch);
            yield return Watch(2.5f, Key.W);
            Assert.That(groundChanges, Is.EqualTo(1));
            Assert.That(flight.IsGrounded, Is.True, "gap " + flight.GroundDistance);
            Assert.That(flight.Velocity.z, Is.EqualTo(FlightGround.WalkSpeed).Within(0.02f));
            AssertPlaying(FlightClipSelector.Walk);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator LettingGoJustAboveTheFloorAndTappingAgainLands()
        {
            yield return StartAt(1.5f, -45f);
            Press(Key.W);
            for (float t = 0f; flight.GroundDistance > 0.35f && t < 2f; t += Time.deltaTime)
            {
                yield return null;
            }

            yield return Hold(0.5f);
            Debug.Log($"Let go above the floor: gap {flight.GroundDistance:0.000}, grounded {flight.IsGrounded}");
            yield return Watch(0.3f, Key.W);
            yield return Hold(0.4f);
            Assert.That(flight.IsGrounded, Is.True, "gap " + flight.GroundDistance);
            AssertPlaying(FlightClipSelector.Stand);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator OnTheFloorHeWalksWhateverIsBelow(
            [Values(20f, -15f, -60f)] float pitch, [Values(Key.W, Key.S)] Key key)
        {
            yield return StartAt(0f, pitch);
            yield return Watch(1f, key);
            Assert.That(groundChanges, Is.EqualTo(0));
            Assert.That(flight.IsGrounded, Is.True);
            float sign = key == Key.W ? 1f : -1f;
            Assert.That(flight.Velocity.z, Is.EqualTo(sign * FlightGround.WalkSpeed).Within(0.02f));
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator LookingUpTakesOffAlongTheLook([Values(30f, 45f, 75f)] float pitch)
        {
            yield return StartAt(0f, pitch);
            yield return Watch(0.3f, Key.W);
            Capture("TakeOffLook" + pitch);
            yield return Watch(0.7f, Key.W);
            Assert.That(flight.IsGrounded, Is.False);
            Assert.That(flight.transform.position.y, Is.GreaterThan(2f));
            Assert.That(Vector3.Angle(flight.Velocity, Camera.main.transform.forward), Is.LessThan(3f));
        }

        private IEnumerator StartAt(float gap, float pitch)
        {
            flight.RequestSpawn(Lane + Vector3.up * gap);
            yield return Hold(0.3f);
            Assert.That(flight.IsGrounded, Is.EqualTo(gap == 0f));
            yield return LookTo(pitch);
        }

        /// <summary>Moves the virtual mouse, 0.1 degrees per count.</summary>
        private IEnumerator LookTo(float pitch, float turn = 0f)
        {
            var counts = new Vector2(turn, pitch - ViewPitch()) * 10f;
            InputSystem.QueueStateEvent(mouse, new MouseState { delta = counts });
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState());
            yield return null;
            yield return null;
            Assert.That(ViewPitch(), Is.EqualTo(pitch).Within(0.2f));
        }

        /// <summary>Nose up is positive. Tilt closes smoothly, so steady motion is within a few degrees.</summary>
        private void AssertTilt(float degrees)
        {
            float tilt = Mathf.DeltaAngle(0f, -visual.eulerAngles.x);
            Assert.That(tilt, Is.EqualTo(degrees).Within(3f), "tilt");
        }

        private static float ViewPitch()
        {
            return Mathf.Asin(Camera.main.transform.forward.y) * Mathf.Rad2Deg;
        }

        private IEnumerator Watch(float seconds, params Key[] keys)
        {
            Press(keys);
            groundChanges = 0;
            slowest = lowest = float.MaxValue;
            bool grounded = flight.IsGrounded;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                yield return null;
                groundChanges += flight.IsGrounded != grounded ? 1 : 0;
                grounded = flight.IsGrounded;
                slowest = Mathf.Min(slowest, new Vector2(flight.Velocity.x, flight.Velocity.z).magnitude);
                lowest = Mathf.Min(lowest, flight.GroundDistance);
            }
        }
    }
}
