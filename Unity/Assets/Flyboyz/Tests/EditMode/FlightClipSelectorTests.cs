using System;
using System.IO;
using System.Linq;
using Flyboyz.Presentation.Characters.Editor;
using Flyboyz.Presentation.Flight;
using NUnit.Framework;
using UnityEngine;

namespace Flyboyz.Tests.EditMode
{
    public sealed class FlightClipSelectorTests
    {
        private const float Frame = 1f / 60f;
        private FlightClipSelector selector;

        [SetUp]
        public void Create() => selector = new FlightClipSelector();

        [TestCase(0f, 0f, 0f, FlightClipSelector.Hover)]
        [TestCase(20f, 0f, 0f, FlightClipSelector.FlyForward)]
        [TestCase(24f, 0f, 0f, FlightClipSelector.FlyForward)] // Swift cruise is not boost
        [TestCase(40f, 0f, 0f, FlightClipSelector.Boost)]
        [TestCase(0f, 20f, 0f, FlightClipSelector.Climb)]
        [TestCase(0f, -20f, 0f, FlightClipSelector.Dive)]
        [TestCase(14.14f, 14.14f, 0f, FlightClipSelector.FlyForward)]
        [TestCase(10f, 17.3f, 0f, FlightClipSelector.FlyForward)] // 60 degrees, he tilts instead
        [TestCase(10f, -17.3f, 0f, FlightClipSelector.FlyForward)]
        [TestCase(20f, 34.6f, 0f, FlightClipSelector.Boost)]
        [TestCase(20f, 0f, 150f, FlightClipSelector.BankRight)]
        [TestCase(20f, 0f, -150f, FlightClipSelector.BankLeft)]
        [TestCase(40f, 0f, 150f, FlightClipSelector.Boost)]
        public void SteadyMotionPicksItsClip(float horizontal, float vertical, float turnRate, string clip)
        {
            Assert.That(Hold(horizontal, vertical, 0.5f, turnRate), Is.EqualTo(clip));
        }

        [TestCase(20f)]
        [TestCase(40f)]
        public void StoppingFromSpeedBrakesOnceThenHovers(float speed)
        {
            Hold(speed, 0f, 2f);
            SlowDown(speed);
            Assert.That(Hold(0f, 0f, 0.2f), Is.EqualTo(FlightClipSelector.BrakeToHover));
            Assert.That(Hold(0f, 0f, 0.4f), Is.EqualTo(FlightClipSelector.BrakeToHover));
            Assert.That(Hold(0f, 0f, 0.3f), Is.EqualTo(FlightClipSelector.Hover));
            Assert.That(Hold(0f, 0f, 2f), Is.EqualTo(FlightClipSelector.Hover));
        }

        [TestCase(20f, 0.3f, FlightClipSelector.Hover)]
        [TestCase(20f, 1.2f, FlightClipSelector.Hover)]
        [TestCase(20f, 1.7f, FlightClipSelector.BrakeToHover)]
        [TestCase(40f, 0.4f, FlightClipSelector.Hover)]
        [TestCase(40f, 1f, FlightClipSelector.BrakeToHover)]
        public void OnlyALongEnoughFlightEndsInAFullStop(float speed, float seconds, string clip)
        {
            Hold(0f, 0f, 1f);
            Hold(speed, 0f, seconds);
            SlowDown(speed);
            Assert.That(Hold(0f, 0f, 0.2f), Is.EqualTo(clip));
        }

        [Test]
        public void ShortHopsDoNotAddUpToAFullStop()
        {
            for (int i = 0; i < 6; i++)
            {
                Hold(20f, 0f, 0.5f);
                SlowDown(20f);
                Assert.That(Hold(0f, 0f, 0.4f), Is.EqualTo(FlightClipSelector.Hover));
            }
        }

        [Test]
        public void TheFullStopDistanceCanBeTuned()
        {
            selector.FullStopDistance = 3f;
            Hold(20f, 0f, 0.5f);
            SlowDown(20f);
            Assert.That(Hold(0f, 0f, 0.2f), Is.EqualTo(FlightClipSelector.BrakeToHover));
        }

        [Test]
        public void StoppingFromSlowFlightSkipsTheBrake()
        {
            Assert.That(Hold(4f, 0f, 0.5f), Is.EqualTo(FlightClipSelector.FlyForward));
            Assert.That(Hold(0f, 0f, 0.3f), Is.EqualTo(FlightClipSelector.Hover));
        }

        [Test]
        public void ReversingDirectionNeverHovers()
        {
            Hold(20f, 0f, 0.5f);
            for (float v = 20f; v > -20f; v -= 100f * Frame)
            {
                Assert.That(selector.Step(Mathf.Abs(v), 0f, 0f, Frame), Is.EqualTo(FlightClipSelector.FlyForward));
            }
        }

        // Each pair straddles the point where a clip starts, so a single threshold would flicker.
        [TestCase(27f, 0f, 29f, 0f, 0f, 0f)]
        [TestCase(2f, 0f, 3f, 0f, 0f, 0f)]
        [TestCase(7f, 6.5f, 6.5f, 7f, 0f, 0f)]
        [TestCase(3f, 9f, 3f, 9.6f, 0f, 0f)]
        [TestCase(3f, -9f, 3f, -9.6f, 0f, 0f)]
        [TestCase(20f, 0f, 20f, 0f, 90f, 110f)]
        public void WobbleAtAThresholdChangesTheClipAtMostOnce(
            float h1, float v1, float h2, float v2, float turn1, float turn2)
        {
            Hold(h1, v1, 1f, turn1);
            string clip = selector.Clip;
            int changes = 0;
            for (int i = 0; i < 240; i++)
            {
                bool odd = (i & 1) == 1;
                string now = selector.Step(odd ? h2 : h1, odd ? v2 : v1, odd ? turn2 : turn1, Frame);
                changes += now == clip ? 0 : 1;
                clip = now;
            }

            Assert.That(changes, Is.LessThanOrEqualTo(1));
        }

        [Test]
        public void ClipsExistAndTimingsMatchTheExport()
        {
            AnimationClip[] clips = KidImport.LoadClips();
            Assert.That(
                new[]
                {
                    FlightClipSelector.Hover, FlightClipSelector.FlyForward, FlightClipSelector.Boost,
                    FlightClipSelector.Climb, FlightClipSelector.Dive, FlightClipSelector.BankLeft,
                    FlightClipSelector.BankRight, FlightClipSelector.BrakeToHover,
                    FlightClipSelector.Stand, FlightClipSelector.Walk, FlightClipSelector.WalkTakeOff,
                    FlightClipSelector.WalkLanding, FlightClipSelector.GroundGuard,
                    FlightClipSelector.GroundForward, FlightClipSelector.GroundBack,
                    FlightClipSelector.GroundLeft, FlightClipSelector.GroundRight
                },
                Is.SubsetOf(clips.Select(clip => clip.name)));
            AnimationClip brake = clips.Single(clip => clip.name == FlightClipSelector.BrakeToHover);
            Assert.That(brake.length, Is.EqualTo(FlightClipSelector.BrakeSeconds).Within(0.02f));
            Assert.That(clips.Single(clip => clip.name == FlightClipSelector.WalkTakeOff).length,
                Is.EqualTo(FlightClipSelector.TakeOffLength).Within(0.02f));
            Assert.That(clips.Single(clip => clip.name == FlightClipSelector.WalkLanding).length,
                Is.EqualTo(FlightClipSelector.LandingLength).Within(0.02f));

            Export export = JsonUtility.FromJson<Export>(
                File.ReadAllText(Path.Combine(Application.dataPath, "../../Art/Characters/export/Kid.json")));
            Assert.That(export.walk.speed, Is.EqualTo(FlightClipSelector.WalkSpeed).Within(1e-4f));
            Assert.That(export.walk.take_off_release, Is.EqualTo(FlightClipSelector.TakeOffRelease).Within(1e-4f));
            Assert.That(export.walk.landing_touch, Is.EqualTo(FlightClipSelector.LandingTouch).Within(1e-4f));
        }

        [Test]
        public void StandsWalksAndStandsAgain()
        {
            Assert.That(Floor(0f, 0.3f), Is.EqualTo(FlightClipSelector.Stand));
            Assert.That(Floor(1.056f, 0.3f), Is.EqualTo(FlightClipSelector.Walk));
            Assert.That(Floor(0f, 0.3f), Is.EqualTo(FlightClipSelector.Stand));
        }

        [Test]
        public void ASpeedDropForOneTickDoesNotBreakTheWalk()
        {
            Floor(1.056f, 0.5f);
            for (int i = 0; i < 120; i++)
            {
                Floor(i % 4 < 2 ? 0f : 1f, Frame);
                Assert.That(selector.Clip, Is.EqualTo(FlightClipSelector.Walk));
            }
        }

        [Test]
        public void ClimbingOutOfAWalkTakesOffOnTheFirstFrame()
        {
            Floor(0f, 0.3f);
            Floor(1.056f, 0.17f); // just after the clip changed
            Assert.That(Near(1.1f, 1f, 0.02f, Frame), Is.EqualTo(FlightClipSelector.WalkTakeOff));
            Assert.That(selector.StartTime, Is.InRange(0.3f, FlightClipSelector.TakeOffRelease));
            Assert.That(Near(1.7f, 5f, 0.3f, 0.2f), Is.EqualTo(FlightClipSelector.WalkTakeOff));
            Assert.That(Hold(7f, 7f, 0.3f), Is.EqualTo(FlightClipSelector.FlyForward));
        }

        [Test]
        public void BoostCutsTheTakeOffShort()
        {
            Floor(1.056f, 0.5f);
            Near(2f, 1f, 0.05f, 0.05f);
            Assert.That(Hold(40f, 3f, 0.2f), Is.EqualTo(FlightClipSelector.Boost));
        }

        [Test]
        public void ClimbingFromAStandSkipsTheSteps()
        {
            Floor(0f, 0.5f);
            Assert.That(Near(0f, 10f, 0.3f, 0.3f), Is.EqualTo(FlightClipSelector.Climb));
        }

        [Test]
        public void WalkingOffALedgeIsNotATakeOff()
        {
            Floor(1.056f, 0.5f);
            Assert.That(Hold(5f, 0f, 0.3f), Is.EqualTo(FlightClipSelector.FlyForward));
        }

        [Test]
        public void TouchingDownRunningLandsOnceThenWalks()
        {
            Hold(5f, -1f, 0.5f);
            Assert.That(Floor(1.7f, 0.1f), Is.EqualTo(FlightClipSelector.WalkLanding));
            Assert.That(selector.StartTime, Is.EqualTo(FlightClipSelector.LandingTouch));
            Assert.That(Floor(1.056f, 0.35f), Is.EqualTo(FlightClipSelector.WalkLanding));
            Assert.That(Floor(1.056f, 0.2f), Is.EqualTo(FlightClipSelector.Walk));
            Assert.That(Floor(1.5f, 1f), Is.EqualTo(FlightClipSelector.Walk));
        }

        [Test]
        public void StoppingDuringALandingStands()
        {
            Hold(5f, -1f, 0.5f);
            Floor(1.7f, 0.2f);
            Assert.That(Floor(0f, 0.2f), Is.EqualTo(FlightClipSelector.Stand));
        }

        [Test]
        public void SettlingStraightDownStands()
        {
            Hold(0f, -2f, 0.5f);
            Assert.That(Floor(0f, 0.2f), Is.EqualTo(FlightClipSelector.Stand));
        }

        [TestCase(0f, FlightClipSelector.GroundForward)]
        [TestCase(40f, FlightClipSelector.GroundForward)]
        [TestCase(90f, FlightClipSelector.GroundRight)]
        [TestCase(-90f, FlightClipSelector.GroundLeft)]
        [TestCase(180f, FlightClipSelector.GroundBack)]
        [TestCase(-180f, FlightClipSelector.GroundBack)]
        public void StanceGlidesRelativeToHisFacing(float bearing, string clip)
        {
            Assert.That(Near(0f, 0f, 0.04f, 0.3f), Is.EqualTo(FlightClipSelector.GroundGuard));
            Assert.That(Near(1.728f, 0f, 0.04f, 0.3f, bearing), Is.EqualTo(clip));
            Assert.That(Near(0f, 0f, 0.04f, 0.3f), Is.EqualTo(FlightClipSelector.GroundGuard));
        }

        [Test]
        public void StanceNeedsTheFloorCloseAndASlowGlide()
        {
            Assert.That(Near(0f, 0f, 0.36f, 0.5f), Is.EqualTo(FlightClipSelector.Hover), "boots would stand on air");
            Assert.That(Near(20f, 0f, 0.05f, 0.5f), Is.EqualTo(FlightClipSelector.FlyForward), "a fast skim is flight");
        }

        [Test]
        public void StanceDirectionDoesNotFlickerOnADiagonal()
        {
            Near(1.728f, 0f, 0.04f, 0.5f, 42f);
            for (int i = 0; i < 240; i++)
            {
                Assert.That(Near(1.728f, 0f, 0.04f, Frame, (i & 15) < 8 ? 42f : 50f), Is.EqualTo(FlightClipSelector.GroundForward));
            }
        }

        private void SlowDown(float speed)
        {
            for (float v = speed; v > 0f; v -= 160f * Frame)
            {
                selector.Step(v, 0f, 0f, Frame);
            }
        }

        [Serializable]
        private sealed class Export
        {
            public WalkData walk = null;
        }

        [Serializable]
        private sealed class WalkData
        {
            public float speed = 0f;
            public float take_off_release = 0f;
            public float landing_touch = 0f;
        }

        private string Floor(float horizontal, float seconds)
        {
            return Run(new FlightMotion { Horizontal = horizontal, Grounded = true }, seconds);
        }

        private string Near(float horizontal, float vertical, float gap, float seconds, float bearing = 0f)
        {
            return Run(
                new FlightMotion
                {
                    Horizontal = horizontal, Vertical = vertical, LowHover = gap <= 0.5f, GroundDistance = gap, Bearing = bearing
                },
                seconds);
        }

        private string Run(FlightMotion motion, float seconds)
        {
            for (float t = 0f; t < seconds; t += Frame)
            {
                selector.Step(motion, Frame);
            }

            return selector.Clip;
        }

        private string Hold(float horizontal, float vertical, float seconds, float turnRate = 0f)
        {
            for (float t = 0f; t < seconds; t += Frame)
            {
                selector.Step(horizontal, vertical, turnRate, Frame);
            }

            return selector.Clip;
        }
    }
}
