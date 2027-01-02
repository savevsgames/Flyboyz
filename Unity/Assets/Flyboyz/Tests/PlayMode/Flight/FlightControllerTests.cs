using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Flyboyz.Core;
using Flyboyz.Presentation.FlightCamera;
using Flyboyz.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Flyboyz.Tests.PlayMode
{
    /// <summary>
    /// Flies the real FlightController against Unity collision with the real camera, set up as docs/Flight.md says.
    /// Measured numbers are logged with the prefix FLIGHT.
    /// </summary>
    public sealed class FlightControllerTests
    {
        private const int WorldLayer = 6;
        private const int World = 1 << WorldLayer;
        private const float BodyRadius = 0.35f;

        private readonly List<Object> spawned = new List<Object>();
        private FlightController flight;
        private FlightCameraRig rig;
        private Transform root;
        private Transform presentation;
        private Pilot pilot;

        [UnitySetUp]
        public IEnumerator LeaveBootstrap()
        {
            Scene bootstrap = SceneManager.GetSceneByName("Bootstrap");
            if (bootstrap.isLoaded)
            {
                SceneManager.SetActiveScene(SceneManager.CreateScene("FlightControllerTests"));
                yield return SceneManager.UnloadSceneAsync(bootstrap);
            }

            Assert.That(Object.FindObjectsByType<Collider>(FindObjectsInactive.Include), Is.Empty);
        }

        [TearDown]
        public void Clean()
        {
            Time.captureFramerate = 0;
            foreach (Object item in spawned)
            {
                Object.DestroyImmediate(item);
            }

            spawned.Clear();
        }

        [Test]
        public void ResetSetsTheDocumentedCapsule()
        {
            MakePlayer(FlightController.Profile.Precise, Vector3.zero);
            var body = root.GetComponent<CharacterController>();
            Assert.That(body.height * .5f + body.skinWidth - body.center.y, Is.EqualTo(FlightGround.Sole).Within(.0001f));
            Assert.That(body.height, Is.EqualTo(FlightGround.CapsuleHeight));
            Assert.That(body.radius, Is.EqualTo(0.35f));
            Assert.That(body.stepOffset, Is.Zero);
            Assert.That(body.slopeLimit, Is.EqualTo(90f));
            Assert.That(body.skinWidth, Is.EqualTo(0.04f));
            Assert.That(body.minMoveDistance, Is.Zero);
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator HandoffChangesFloorAndCeilingTogether()
        {
            Time.captureFramerate = 50;
            Box(Vector3.down * .5f, new Vector3(40, 1, 40));
            Box(Vector3.up * 4.5f, new Vector3(40, 1, 40));
            MakePlayer(FlightController.Profile.Precise, Vector3.up * FlightGround.Sole);
            var body = root.GetComponent<CharacterController>();
            foreach (var build in new[] { FlightBuild.Adult, FlightBuild.Kid })
            {
                bool adult = build == FlightBuild.Adult;
                Vector3 spawn = Vector3.up * (adult ? .762f : .504f);
                flight.RequestSpawn(spawn, build);
                yield return Ticks(2);
                Assert.That(flight.Build, Is.EqualTo(build));
                Assert.That(body.radius, Is.EqualTo(adult ? .50f : .35f));
                Assert.That(flight.GroundDistance, Is.LessThan(.01f));
                Assert.That(flight.IsGrounded, Is.True);
                Fly(Vector2.zero, 1, false);
                yield return Ticks(50);
                Assert.That(root.position.y, Is.EqualTo(4f - (adult ? .878f : .676f)).Within(.025f));
                Fly(Vector2.zero, 0, false);
                flight.RequestSpawn(spawn);
                yield return Ticks(2);
                Assert.That(flight.Build, Is.EqualTo(build));
                Assert.That(flight.IsGrounded, Is.True);
            }
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator HeldBoostExhaustsAtCruiseAndRefillsOnRespawn()
        {
            Time.captureFramerate = 50;
            MakePlayer(FlightController.Profile.Precise, Vector3.zero);
            Fly(Vector2.zero, 0, true);
            yield return Ticks(10);
            Assert.That(flight.Stamina, Is.EqualTo(1f));
            Assert.That(flight.IsBoosting, Is.False);
            Fly(Vector2.up, 0, true);
            yield return Ticks(50);
            Assert.That(flight.IsBoosting, Is.True);
            yield return Ticks(270);
            Assert.That(flight.IsBoosting, Is.False);
            Assert.That(flight.Stamina, Is.Zero);
            Assert.That(flight.Velocity.z, Is.EqualTo(flight.CruiseSpeed).Within(.01f));
            yield return Ticks(60);
            Assert.That(flight.IsBoosting, Is.True);
            flight.RequestSpawn(Vector3.zero);
            yield return new WaitForFixedUpdate();
            Assert.That(flight.Stamina, Is.EqualTo(1f));
            Assert.That(flight.IsBoosting, Is.False);
        }

        [UnityTest]
        public IEnumerator WalkLiftHoverAndLand([Values] FlightController.Profile profile)
        {
            Time.captureFramerate = 50;
            Box(Vector3.down * .5f, new Vector3(40, 1, 40));
            MakePlayer(profile, Vector3.up * FlightGround.Sole);
            Fly(Vector2.up, 0, false);
            yield return Ticks(25);
            Assert.That(flight.IsGrounded, Is.True);
            Assert.That(flight.GroundDistance, Is.LessThan(.025f));
            Assert.That(flight.Velocity.z, Is.EqualTo(1.056f).Within(.01f));

            Fly(Vector2.up, 1, false);
            yield return new WaitForFixedUpdate();
            Assert.That(flight.IsGrounded, Is.False);
            Assert.That(root.position.y, Is.GreaterThan(FlightGround.Sole));
            yield return Ticks(12);
            Assert.That(flight.Velocity.z, Is.EqualTo(1.728f).Within(.02f));

            Fly(Vector2.zero, -1, false);
            yield return Ticks(80);
            Assert.That(flight.IsGrounded, Is.True);
            Assert.That(root.position.y, Is.EqualTo(FlightGround.Sole).Within(.02f));
            Fly(Vector2.zero, 0, true);
            yield return new WaitForFixedUpdate();
            Assert.That(flight.IsGrounded, Is.False);
            Fly(Vector2.zero, 0, false);
            yield return Ticks(30);
            Assert.That(flight.IsLowHover, Is.True);
            Assert.That(flight.GroundDistance, Is.InRange(.3f, .5f));

            flight.SetLowHover(true);
            Fly(Vector2.right, 0, false);
            yield return Ticks(40);
            Assert.That(flight.IsLowHover, Is.True);
            Assert.That(flight.IsGrounded, Is.False);
            Assert.That(flight.Velocity.x, Is.EqualTo(1.728f).Within(.02f));
            flight.SetLowHover(false);
            yield return Ticks(18);
            Assert.That(flight.IsGrounded, Is.True);
            Assert.That(flight.Velocity.x, Is.EqualTo(1.056f).Within(.02f));
        }

        [UnityTest]
        public IEnumerator LandsAndWalksOnGrade(
            [Values] FlightController.Profile profile,
            [Values(5f, 10f, 20f, 30f, -30f)] float degrees)
        {
            Time.captureFramerate = 50;
            // Rotate around the top-face centre so the surface passes through the origin.
            Quaternion tilt = Quaternion.AngleAxis(degrees, Vector3.forward);
            var ramp = Box(tilt * (Vector3.down * .5f), new Vector3(24, 1, 12));
            ramp.transform.rotation = tilt;
            Physics.SyncTransforms();
            MakePlayer(profile, Vector3.up * 2f);
            Fly(Vector2.zero, -1, false);
            yield return Ticks(70);
            Assert.That(flight.IsGrounded, Is.True, "Land from above on the slope");
            float start = root.position.x;
            Fly(Vector2.right, 0, false);
            float slowest = float.MaxValue;
            for (int i = 0; i < 150; ++i)
            {
                yield return new WaitForFixedUpdate();
                Assert.That(flight.IsGrounded, Is.True, "Lost support at tick " + i);
                if (i >= 3) slowest = Mathf.Min(slowest, flight.Velocity.x);
            }
            float distance = root.position.x - start;
            Debug.Log($"FLIGHT grade {profile} {degrees} deg: {distance:F3} planar, minimum speed {slowest:F3}");
            Assert.That(distance, Is.InRange(3f, 3.22f), "Three seconds at walk speed");
            Assert.That(slowest, Is.GreaterThan(.9f), "Walk stalled");
            float soleGap = root.position.y - root.position.x * Mathf.Tan(degrees * Mathf.Deg2Rad) - FlightGround.Sole;
            float expected = (BodyRadius + .04f) * (1f / Mathf.Cos(degrees * Mathf.Deg2Rad) - 1f);
            Assert.That(soleGap, Is.EqualTo(expected).Within(.02f));
        }

        [UnityTest]
        public IEnumerator LedgeSkimAndRespawn()
        {
            Time.captureFramerate = 50;
            Box(new Vector3(0, -.5f, -1), new Vector3(4, 1, 2));
            MakePlayer(FlightController.Profile.Precise, new Vector3(0, FlightGround.Sole, -.25f));
            Fly(Vector2.up, 0, false);
            yield return Ticks(20);
            Assert.That(flight.IsGrounded, Is.False);
            Assert.That(flight.GroundDistance, Is.EqualTo(FlightGround.Range));

            // Start above the landing threshold and skim over a slightly higher floor.
            Box(new Vector3(0, -.46f, 18), new Vector3(10, 1, 20));
            flight.RequestSpawn(Vector3.up * (FlightGround.Sole + .05f));
            yield return new WaitForFixedUpdate();
            Fly(Vector2.up, 0, false);
            yield return Ticks(70);
            Assert.That(root.position.z, Is.GreaterThan(9f));
            Assert.That(flight.IsGrounded, Is.False);
            Assert.That(flight.IsLowHover, Is.True);
            Assert.That(flight.Velocity.z, Is.GreaterThan(19.9f));

            flight.RequestSpawn(new Vector3(0, FlightGround.Sole, -1));
            yield return new WaitForFixedUpdate();
            Assert.That(flight.IsGrounded, Is.True);
            Assert.That(flight.IsLowHover, Is.False);
            Assert.That(flight.Velocity, Is.EqualTo(Vector3.zero));
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator TubeDoesNotSnag(
            [Values("Mesh", "Box")] string shape,
            [Values] FlightController.Profile profile,
            [Values(false, true)] bool boost,
            [Values(false, true)] bool scrape)
        {
            const float end = 64f;
            if (shape == "Mesh")
            {
                MeshTube(-12f, end);
            }
            else
            {
                BoxTube(-12f, end);
            }

            MakePlayer(profile, Vector3.zero);
            CameraProbe probe = Add<CameraProbe>("Probe");
            probe.Eye = rig.transform;
            probe.Pivot = presentation;

            // Scraping pushes sideways and up into the wall for the whole flight.
            Vector3 wish = (scrape ? new Vector3(0.25f, 0.15f, 1f) : Vector3.forward).normalized;
            float speed = Speed(profile, boost);
            float expected = speed * wish.z;
            Fly(new Vector2(wish.x, wish.z), wish.y, boost);

            float slowest = float.MaxValue, widest = 0f, last = root.position.z;
            bool cruising = false;
            int ticks = 0;
            while (root.position.z < 52f && ticks++ < 400)
            {
                yield return new WaitForFixedUpdate();
                float forward = (root.position.z - last) / Time.fixedDeltaTime;
                last = root.position.z;
                cruising |= forward > expected * 0.98f;
                if (cruising)
                {
                    slowest = Mathf.Min(slowest, forward);
                }

                widest = Mathf.Max(widest, shape == "Mesh"
                    ? new Vector2(root.position.x, root.position.y).magnitude
                    : Mathf.Max(Mathf.Abs(root.position.x), Mathf.Abs(root.position.y)));
            }

            Debug.Log($"FLIGHT tube {shape} {profile} boost={boost} scrape={scrape}: end z {root.position.z:0.0} in {ticks} ticks, " +
                $"slowest {slowest:0.00} of {expected:0.00}, widest {widest:0.000}, camera closest {probe.Closest:0.00}, " +
                $"camera in wall {probe.InWall}/{probe.Frames} frames, blocked view {probe.Blocked}");
            Assert.That(root.position.z, Is.GreaterThanOrEqualTo(52f), "Stuck in the tube");
            Assert.That(slowest, Is.GreaterThan(expected * 0.95f), "Lost forward speed on the wall");
            Assert.That(widest, scrape ? Is.InRange(1f, 2f) : Is.LessThan(0.01f));
            Assert.That(probe.InWall, Is.Zero, "Camera entered the wall");
            Assert.That(probe.Blocked, Is.Zero, "Wall between camera and actor");
        }

        [UnityTest]
        public IEnumerator BrakesFromBoostInsideTheLandingRing(
            [Values] FlightController.Profile profile, [Values(-1f, 0f)] float climb)
        {
            Time.captureFramerate = 50;
            float expected = profile == FlightController.Profile.Precise ? 2.5f : 6.5f;
            MakePlayer(profile, new Vector3(0f, 1f, 0f));
            bool diving = climb < 0f;
            Fly(diving ? Vector2.zero : Vector2.up, climb, true);
            yield return Ticks(60);
            Assert.That(flight.Velocity.magnitude, Is.EqualTo(Speed(profile, true)).Within(0.01f));

            // The ring's near edge is where the player lets go.
            Vector3 release = root.position;
            Vector3 center = release + Vector3.forward * 4f;
            if (!diving)
            {
                Ring(center + Vector3.down * 1.5f, 4f);
            }

            Fly(Vector2.zero, 0f, false);
            int ticks = 0;
            while (flight.Velocity != Vector3.zero && ticks++ < 200)
            {
                yield return new WaitForFixedUpdate();
            }

            float distance = Vector3.Distance(release, root.position);
            Vector3 stop = root.position;
            yield return Ticks(25);
            float drift = Vector3.Distance(stop, root.position);
            float spare = (8f - distance) / Speed(profile, true);
            Debug.Log($"FLIGHT brake {profile} {(diving ? "dive" : "level")}: {distance:0.000} (doc {expected:0.00}) in {ticks} ticks, " +
                $"drift {drift:0.0000}, late release allowed by the 8-unit ring {spare * 1000f:0} ms");
            Assert.That(distance, Is.EqualTo(expected).Within(0.05f));
            Assert.That(drift, Is.LessThan(1e-4f));
            if (!diving)
            {
                Assert.That(Vector3.Distance(root.position, center), Is.LessThan(4f), "Stopped outside the ring");
            }
        }

        [UnityTest]
        public IEnumerator WallSlideKeepsSpeedAndStaysOutside(
            [Values] FlightController.Profile profile, [Values(false, true)] bool boost,
            [Values(5f, 10f, 12f, 15f, 18f, 20f, 25f, 30f, 35f, 40f, 42f, 45f, 75f, 90f)] float degreesIntoWall,
            [Values(0f, 10f, -10f, 20f, -20f)] float pitch)
        {
            Time.captureFramerate = 50;
            const float face = 6f;
            // Keep the original thin-wall seam for level runs. Extend the face for climbs and dives.
            Box(new Vector3(face + .1f, 0, 100), new Vector3(.2f, pitch == 0 ? 40 : 200, 300));
            float angle = degreesIntoWall * Mathf.Deg2Rad;
            // Keep the full run-up for comparison with previous wall trials.
            MakePlayer(profile, boost ? Vector3.left * (7f * Mathf.Sin(angle)) : Vector3.zero);
            float rise = pitch * Mathf.Deg2Rad;
            var tangent = new Vector3(0, Mathf.Sin(rise), Mathf.Cos(rise));
            Vector3 wish = Vector3.right * Mathf.Sin(angle) + tangent * Mathf.Cos(angle);
            Fly(new Vector2(wish.x, wish.z), wish.y, boost);
            float expected = Speed(profile, boost) * Mathf.Cos(angle);
            float slowest = float.MaxValue, farthest = 0, drift = 0;
            Vector3 last = root.position, worst = last, first = default, second = default;
            int touching = 0;
            int duration = !boost && degreesIntoWall == 5f ? 390 : 220;
            for (int i = 0; i < duration; i++)
            {
                yield return new WaitForFixedUpdate();
                Vector3 at = root.position;
                float along = Vector3.Dot(at - last, tangent) / Time.fixedDeltaTime;
                last = at;
                farthest = Mathf.Max(farthest, at.x);
                drift = Mathf.Max(drift, Mathf.Abs(at.y * tangent.z - at.z * tangent.y));
                if (at.x > face - BodyRadius - .1f && ++touching > 1 && along < slowest)
                {
                    slowest = along;
                    worst = at;
                    first = flight.WallNormal;
                    second = flight.SecondWallNormal;
                }
            }
            string report = $"FLIGHT wall {profile} boost={boost} angle={degreesIntoWall} pitch={pitch} " +
                $"slowest={slowest:F3}/{expected:F3} at {worst:F4} normals={first:F4},{second:F4} " +
                $"gap={face - BodyRadius - farthest:F4} drift={drift:F4} ticks={touching}";
            Debug.Log(report);
            Assert.That(touching, Is.GreaterThan(20), report);
            Assert.That(farthest, Is.LessThan(face - BodyRadius + .005f), report);
            Assert.That(slowest, Is.GreaterThan(expected * .95f - .01f), report);
            Assert.That(drift, Is.LessThan(.01f), report);
        }

        [UnityTest]
        public IEnumerator LevelBoostLeavesFloorAtFullSpeed([Values] FlightController.Profile profile)
        {
            Time.captureFramerate = 50;
            Box(Vector3.down * .5f, new Vector3(40, 1, 80));
            MakePlayer(profile, Vector3.up * FlightGround.Sole);
            Assert.That(flight.IsGrounded, Is.True);
            Fly(Vector2.up, 0, true);
            yield return Ticks(40);
            Assert.That(root.position.z, Is.GreaterThan(10f));
            Assert.That(flight.Velocity.z, Is.EqualTo(Speed(profile, true)).Within(.05f));
        }

        [UnityTest]
        public IEnumerator FlyAwayAfterPressingIntoWall([Values] FlightController.Profile profile)
        {
            Time.captureFramerate = 50;
            Box(new Vector3(6.1f, 0, 0), new Vector3(.2f, 20, 20));
            MakePlayer(profile, Vector3.zero);
            Fly(Vector2.right, 0, true);
            yield return Ticks(35);
            Assert.That(root.position.x, Is.InRange(5.5f, 5.65f));
            Fly(Vector2.left, 0, false);
            yield return Ticks(25);
            Assert.That(root.position.x, Is.LessThan(2.5f));
            Assert.That(flight.Velocity.x, Is.EqualTo(-Speed(profile, false)).Within(.05f));
        }

        [UnityTest]
        public IEnumerator SlideRetryStopsAtRealCorner()
        {
            Time.captureFramerate = 50;
            Box(new Vector3(6.1f, 0, 50), new Vector3(.2f, 40, 140));
            Box(new Vector3(0, 0, 40.1f), new Vector3(40, 40, .2f));
            MakePlayer(FlightController.Profile.Swift, Vector3.zero);
            Fly(new Vector2(.26f, .966f), 0, true);
            yield return Ticks(130);
            Assert.That(root.position.x, Is.InRange(5.5f, 6f - BodyRadius + .005f));
            Assert.That(root.position.z, Is.InRange(39.5f, 40f - BodyRadius + .005f));
            Assert.That(flight.Velocity.magnitude, Is.LessThan(.1f));
            Fly(Vector2.down, 0, false);
            yield return Ticks(10);
            Assert.That(root.position.z, Is.LessThan(39f));
        }

        [UnityTest]
        public IEnumerator CeilingStopsClimbAndReleasesAtOnce(
            [Values] FlightController.Profile profile, [Values(false, true)] bool boost)
        {
            Time.captureFramerate = 50;
            const float ceiling = 10f;
            Box(new Vector3(0f, ceiling + 0.5f, 0f), new Vector3(40f, 1f, 40f));
            MakePlayer(profile, Vector3.zero);
            Fly(Vector2.zero, 1f, boost);
            yield return Ticks(110);
            var body = root.GetComponent<CharacterController>();
            float gap = ceiling - (body.height * .5f + body.center.y + body.skinWidth) - root.position.y;
            Assert.That(ceiling - root.position.y, Is.GreaterThan(.658f), "Hover body crossed the ceiling");
            float upward = flight.Velocity.y;
            Vector3 start = root.position;

            Fly(Vector2.zero, -1f, boost);
            yield return new WaitForFixedUpdate();
            float firstTick = start.y - root.position.y;
            yield return Ticks(9);
            float dropped = start.y - root.position.y;
            FlightTuning tuning = Tuning(profile);
            float speed = Speed(profile, boost);
            float ramp = Mathf.Min(.2f, speed / tuning.Acceleration);
            float ideal = .5f * tuning.Acceleration * ramp * ramp + speed * (.2f - ramp);
            Debug.Log($"FLIGHT ceiling {profile} boost={boost}: gap {gap:0.000}, velocity up while held {upward:0.000}, " +
                $"first tick down {firstTick:0.0000}, after 0.2 s {dropped:0.000} of {ideal:0.000}");
            Assert.That(gap, Is.InRange(-0.005f, 0.1f));
            Assert.That(upward, Is.EqualTo(0f).Within(0.01f), "Blocked climb speed was kept");
            Assert.That(firstTick, Is.GreaterThan(0.005f), "Stuck to the ceiling");
            Assert.That(dropped, Is.EqualTo(ideal).Within(0.06f));
            Assert.That(new Vector2(root.position.x, root.position.z).magnitude, Is.LessThan(0.01f));
        }

        [UnityTest]
        public IEnumerator VerticalReversal(
            [Values] FlightController.Profile profile, [Values(false, true)] bool boost)
        {
            Time.captureFramerate = 50;
            MakePlayer(profile, Vector3.zero);
            Fly(Vector2.zero, 1f, boost);
            yield return Ticks(60);
            float speed = Speed(profile, boost);
            Assert.That(flight.Velocity.y, Is.EqualTo(speed).Within(0.01f));

            float start = root.position.y, top = start;
            Fly(Vector2.zero, -1f, boost);
            int ticks = 0, turn = 0;
            while (flight.Velocity.y > -speed + 0.01f && ticks++ < 200)
            {
                yield return new WaitForFixedUpdate();
                top = Mathf.Max(top, root.position.y);
                turn += flight.Velocity.y > 0f ? 1 : 0;
            }

            FlightTuning tuning = Tuning(profile);
            float overshoot = top - start;
            float expected = speed * speed / (2f * tuning.Turn);
            Debug.Log($"FLIGHT reversal {profile} boost={boost}: overshoot {overshoot:0.000} (rate predicts {expected:0.000}, " +
                $"letting go stops in {speed * speed / (2f * tuning.Brake):0.000}), turns after {turn * 0.02f:0.00} s, full speed after {ticks * 0.02f:0.00} s");
            Assert.That(overshoot, Is.EqualTo(expected).Within(0.05f));
            Assert.That(ticks * 0.02f, Is.EqualTo(2f * speed / tuning.Turn).Within(0.041f));
            Assert.That(new Vector2(root.position.x, root.position.z).magnitude, Is.LessThan(0.01f));
        }

        [UnityTest]
        public IEnumerator RespawnHasNoStreakAndSnapsTheCamera(
            [Values(6f, 60f)] float distance, [Values(false, true)] bool inputHeld)
        {
            MakePlayer(FlightController.Profile.Precise, Vector3.zero);
            RespawnProbe probe = Add<RespawnProbe>("Probe");
            probe.Presentation = presentation;
            probe.Eye = rig.transform;

            Fly(Vector2.up, 0f, true);
            yield return Ticks(50);
            Vector3 spawn = root.position + new Vector3(-distance, 0f, 0f);
            int resets = 0;
            Vector3 velocityAtReset = Vector3.one;
            flight.PoseReset += () =>
            {
                resets++;
                velocityAtReset = flight.Velocity;
                probe.ResetTime = Time.fixedTime;
                rig.Snap(0f);
            };
            probe.Spawn = spawn;
            flight.RequestSpawn(spawn);
            if (!inputHeld)
            {
                Fly(Vector2.zero, 0f, false);
            }

            for (float t = 0f; t < 0.5f; t += Time.deltaTime)
            {
                yield return null;
            }

            Debug.Log($"FLIGHT respawn {distance:0} units held={inputHeld}: PoseReset {resets}, speed at reset {velocityAtReset.magnitude:0.000}, " +
                $"frames before {probe.Before} after {probe.After}, worst stray {probe.WorstStray:0.0000}, " +
                $"camera distance after {probe.NearestEye:0.00} to {probe.FarthestEye:0.00}");
            Assert.That(resets, Is.EqualTo(1));
            Assert.That(velocityAtReset, Is.EqualTo(Vector3.zero));
            Assert.That(probe.After, Is.GreaterThan(5), "No rendered frames after the respawn");
            Assert.That(probe.WorstStray, Is.LessThan(0.01f), "A frame was drawn between the old and new place");
            Assert.That(probe.FirstEye, Is.EqualTo(5.08f).Within(0.1f), "Camera did not snap");
            Assert.That(probe.FarthestEye, Is.LessThan(7.5f));
        }

        [UnityTest]
        public IEnumerator PresentationMovesSmoothly([Values(0, 30, 60, 144)] int framesPerSecond)
        {
            MakePlayer(FlightController.Profile.Precise, Vector3.zero);
            Time.captureFramerate = framesPerSecond;
            Fly(Vector2.up, 0f, false);
            yield return Ticks(40);

            SmoothProbe probe = Add<SmoothProbe>("Probe");
            probe.Presentation = presentation;
            for (float t = 0f; t < 1f; t += Time.deltaTime)
            {
                yield return null;
            }

            float slowest = probe.Slowest, fastest = probe.Fastest;
            int frames = probe.Frames, still = probe.Still;

            // Turns and stops must not jump either.
            Fly(Vector2.right, 0f, true);
            yield return Ticks(30);
            Fly(Vector2.zero, 0f, false);
            yield return Ticks(30);
            Debug.Log($"FLIGHT smooth {(framesPerSecond == 0 ? "real time" : framesPerSecond + " fps")}: {frames} frames at 20 units/s, " +
                $"drawn speed {slowest:0.000} to {fastest:0.000}, frames without motion {still}, fastest in turn and stop {probe.Fastest:0.000}");
            Assert.That(frames, Is.GreaterThan(20));
            Assert.That(still, Is.Zero);
            Assert.That(slowest, Is.GreaterThan(19.6f));
            Assert.That(fastest, Is.LessThan(20.4f));
            Assert.That(probe.Fastest, Is.LessThan(40.8f));
        }

        [UnityTest]
        public IEnumerator LiveResponseAndMaximumSpeedSweep()
        {
            Time.captureFramerate = 50;
            Box(new Vector3(0, 0, 30.01f), new Vector3(20, 20, .02f));
            MakePlayer(FlightController.Profile.Precise, Vector3.zero);
            Fly(Vector2.up, 0, false);
            yield return Ticks(5);
            Assert.That(flight.Velocity.z, Is.EqualTo(20).Within(.01f));
            Fly(Vector2.down, 0, false);
            yield return Ticks(5);
            Assert.That(flight.Velocity.z, Is.EqualTo(-20).Within(.01f));
            var response = flight.LiveResponse;
            response.cruise = 45;
            response.boost = 100;
            response.start = response.turn = response.brake = 800;
            Fly(Vector2.up, 0, true);
            yield return Ticks(8);
            Assert.That(flight.CruiseSpeed, Is.EqualTo(45));
            Assert.That(flight.Velocity.z, Is.EqualTo(80).Within(.01f));
            yield return Ticks(30);
            Assert.That(root.position.z, Is.InRange(29.5f, 30f - BodyRadius + .005f));
            Assert.That(flight.Velocity.magnitude, Is.LessThan(.1f));
        }

        private static FlightTuning Tuning(FlightController.Profile profile) =>
            profile == FlightController.Profile.Swift ? FlightTuning.Swift : FlightTuning.Precise;

        private static float Speed(FlightController.Profile profile, bool boost) =>
            boost ? Tuning(profile).Boost : Tuning(profile).Cruise;

        private static IEnumerator Ticks(int count)
        {
            for (int i = 0; i < count; i++)
            {
                yield return new WaitForFixedUpdate();
            }
        }

        /// <summary>Applies from the next physics tick and is repeated every Update, as the handoff notes ask.</summary>
        private void Fly(Vector2 planar, float climb, bool boost)
        {
            pilot.Planar = planar;
            pilot.Climb = climb;
            pilot.Boost = boost;
            flight.SetIntent(planar, climb, boost);
        }

        private void MakePlayer(FlightController.Profile profile, Vector3 position)
        {
            var player = new GameObject("PlayerRoot") { layer = 7 };
            spawned.Add(player);
            player.SetActive(false);
            root = player.transform;
            root.position = position;
            presentation = Child("PresentationRoot", root);
            Child("Visual", presentation);
            Transform target = Child("CameraTarget", presentation);

            rig = Add<FlightCameraRig>("Camera");
            rig.Follow(root, target, 0f);

            // Adding the component in the editor runs Reset, which play mode does not.
            flight = player.AddComponent<FlightController>();
            typeof(FlightController).GetMethod("Reset", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(flight, null);
            var fields = new SerializedObject(flight);
            fields.FindProperty("presentationRoot").objectReferenceValue = presentation;
            fields.FindProperty("view").objectReferenceValue = rig.transform;
            fields.FindProperty("profile").enumValueIndex = (int)profile;
            fields.FindProperty("usePreviewKeyboard").boolValue = false;
            fields.ApplyModifiedPropertiesWithoutUndo();
            pilot = player.AddComponent<Pilot>();
            pilot.Flight = flight;
            player.SetActive(true);
            Physics.SyncTransforms();
            Assert.That(flight.enabled, "FlightController rejected its setup");
        }

        private static Transform Child(string name, Transform parent)
        {
            Transform child = new GameObject(name) { layer = 7 }.transform;
            child.SetParent(parent, false);
            return child;
        }

        private T Add<T>(string name) where T : Component
        {
            var item = new GameObject(name);
            spawned.Add(item);
            return item.AddComponent<T>();
        }

        private GameObject Box(Vector3 center, Vector3 size)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            spawned.Add(box);
            box.layer = WorldLayer;
            box.transform.position = center;
            box.transform.localScale = size;
            Physics.SyncTransforms();
            return box;
        }

        /// <summary>Four walls in short pieces, so seams get crossed.</summary>
        private void BoxTube(float from, float to)
        {
            const float piece = 4f;
            for (float z = from; z < to; z += piece)
            {
                float mid = z + piece * 0.5f;
                Box(new Vector3(2.25f, 0f, mid), new Vector3(0.5f, 5f, piece));
                Box(new Vector3(-2.25f, 0f, mid), new Vector3(0.5f, 5f, piece));
                Box(new Vector3(0f, 2.25f, mid), new Vector3(4f, 0.5f, piece));
                Box(new Vector3(0f, -2.25f, mid), new Vector3(4f, 0.5f, piece));
            }
        }

        /// <summary>Inward-facing 24-sided bore with at least 4 units clear, split along its length.</summary>
        private void MeshTube(float from, float to)
        {
            const int sides = 24;
            float radius = 2f / Mathf.Cos(Mathf.PI / sides);
            int rings = Mathf.CeilToInt((to - from) / 2f) + 1;
            var vertices = new Vector3[sides * rings];
            var triangles = new List<int>();
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < sides; s++)
                {
                    float angle = s * Mathf.PI * 2f / sides;
                    vertices[r * sides + s] = new Vector3(Mathf.Sin(angle) * radius, Mathf.Cos(angle) * radius, from + r * 2f);
                    if (r + 1 < rings)
                    {
                        int a = r * sides + s, c = r * sides + (s + 1) % sides, b = a + sides, d = c + sides;
                        triangles.AddRange(new[] { a, c, b, b, c, d });
                    }
                }
            }

            var mesh = new Mesh { vertices = vertices, triangles = triangles.ToArray() };
            spawned.Add(mesh);
            MeshCollider bore = Add<MeshCollider>("Bore");
            bore.gameObject.layer = WorldLayer;
            bore.sharedMesh = mesh;
            Physics.SyncTransforms();
            Assert.That(Physics.Raycast(Vector3.zero, Vector3.right, 3f, World), "Triangles must face inward");
        }

        private void Ring(Vector3 center, float radius)
        {
            for (int i = 0; i < 24; i++)
            {
                float angle = i * Mathf.PI * 2f / 24f;
                Box(center + new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * (radius + 0.25f), Vector3.one * 0.5f);
            }
        }

        private sealed class Pilot : MonoBehaviour
        {
            public FlightController Flight;
            public Vector2 Planar;
            public float Climb;
            public bool Boost;

            private void Update() => Flight.SetIntent(Planar, Climb, Boost);
        }

        [DefaultExecutionOrder(2000)]
        private sealed class CameraProbe : MonoBehaviour
        {
            public Transform Eye, Pivot;
            public int Frames, InWall, Blocked;
            public float Closest = float.MaxValue;

            private void LateUpdate()
            {
                Frames++;
                InWall += Physics.CheckSphere(Eye.position, 0.2f, World) ? 1 : 0;
                Blocked += Physics.Linecast(Pivot.position, Eye.position, World) ? 1 : 0;
                Closest = Mathf.Min(Closest, Vector3.Distance(Eye.position, Pivot.position));
            }
        }

        [DefaultExecutionOrder(2000)]
        private sealed class RespawnProbe : MonoBehaviour
        {
            public Transform Presentation, Eye;
            public Vector3 Spawn;
            public float ResetTime = -1f;
            public int Before, After;
            public float WorstStray, FirstEye, NearestEye = float.MaxValue, FarthestEye;

            private void LateUpdate()
            {
                Vector3 drawn = Presentation.position;
                if (ResetTime < 0f)
                {
                    // Still on the original straight path along Z.
                    Before++;
                    WorstStray = Mathf.Max(WorstStray, new Vector2(drawn.x, drawn.y).magnitude);
                    return;
                }

                // With input held he may already be accelerating away from the spawn, but no faster than Precise allows.
                float t = Time.time - ResetTime;
                float allowed = 0.5f * FlightTuning.Precise.Acceleration * t * t;
                Vector3 offset = drawn - Spawn;
                WorstStray = Mathf.Max(WorstStray, Mathf.Max(Mathf.Abs(offset.x), offset.z - allowed, -offset.z));
                float eye = Vector3.Distance(Eye.position, drawn);
                FirstEye = After++ == 0 ? eye : FirstEye;
                NearestEye = Mathf.Min(NearestEye, eye);
                FarthestEye = Mathf.Max(FarthestEye, eye);
            }
        }

        [DefaultExecutionOrder(2000)]
        private sealed class SmoothProbe : MonoBehaviour
        {
            public Transform Presentation;
            public int Frames, Still;
            public float Slowest = float.MaxValue, Fastest;
            private Vector3? last;

            private void LateUpdate()
            {
                if (last.HasValue && Time.deltaTime > 0f)
                {
                    float speed = Vector3.Distance(Presentation.position, last.Value) / Time.deltaTime;
                    Frames++;
                    Still += speed < 1e-3f ? 1 : 0;
                    Slowest = Mathf.Min(Slowest, speed);
                    Fastest = Mathf.Max(Fastest, speed);
                }

                last = Presentation.position;
            }
        }
    }
}
