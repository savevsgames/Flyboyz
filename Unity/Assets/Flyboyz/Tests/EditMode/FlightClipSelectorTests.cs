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
        [TestCase(10f, 0f, 0f, FlightClipSelector.FlyForward)]
        [TestCase(12f, 0f, 0f, FlightClipSelector.FlyForward)] // Swift cruise is not boost
        [TestCase(20f, 0f, 0f, FlightClipSelector.Boost)]
        [TestCase(0f, 10f, 0f, FlightClipSelector.Climb)]
        [TestCase(0f, -10f, 0f, FlightClipSelector.Dive)]
        [TestCase(7.07f, 7.07f, 0f, FlightClipSelector.FlyForward)]
        [TestCase(10f, 0f, 150f, FlightClipSelector.BankRight)]
        [TestCase(10f, 0f, -150f, FlightClipSelector.BankLeft)]
        [TestCase(20f, 0f, 150f, FlightClipSelector.Boost)]
        public void SteadyMotionPicksItsClip(float horizontal, float vertical, float turnRate, string clip)
        {
            Assert.That(Hold(horizontal, vertical, 0.5f, turnRate), Is.EqualTo(clip));
        }

        [TestCase(10f)]
        [TestCase(20f)]
        public void StoppingFromSpeedBrakesOnceThenHovers(float speed)
        {
            Hold(speed, 0f, 0.5f);
            for (float v = speed; v > 0f; v -= 80f * Frame)
            {
                selector.Step(v, 0f, 0f, Frame);
            }

            Assert.That(Hold(0f, 0f, 0.2f), Is.EqualTo(FlightClipSelector.BrakeToHover));
            Assert.That(Hold(0f, 0f, 0.4f), Is.EqualTo(FlightClipSelector.BrakeToHover));
            Assert.That(Hold(0f, 0f, 0.3f), Is.EqualTo(FlightClipSelector.Hover));
            Assert.That(Hold(0f, 0f, 2f), Is.EqualTo(FlightClipSelector.Hover));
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
            Hold(10f, 0f, 0.5f);
            for (float v = 10f; v > -10f; v -= 50f * Frame)
            {
                Assert.That(selector.Step(Mathf.Abs(v), 0f, 0f, Frame), Is.EqualTo(FlightClipSelector.FlyForward));
            }
        }

        // Each pair straddles the point where a clip starts, so a single threshold would flicker.
        [TestCase(13.5f, 0f, 14.5f, 0f, 0f, 0f)]
        [TestCase(2f, 0f, 3f, 0f, 0f, 0f)]
        [TestCase(7f, 6.5f, 6.5f, 7f, 0f, 0f)]
        [TestCase(6f, 7.3f, 6f, 7.7f, 0f, 0f)]
        [TestCase(10f, 0f, 10f, 0f, 90f, 110f)]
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
        public void ClipsExistAndTheBrakeLengthMatches()
        {
            AnimationClip[] clips = KidImport.LoadClips();
            Assert.That(
                new[]
                {
                    FlightClipSelector.Hover, FlightClipSelector.FlyForward, FlightClipSelector.Boost,
                    FlightClipSelector.Climb, FlightClipSelector.Dive, FlightClipSelector.BankLeft,
                    FlightClipSelector.BankRight, FlightClipSelector.BrakeToHover
                },
                Is.SubsetOf(clips.Select(clip => clip.name)));
            AnimationClip brake = clips.Single(clip => clip.name == FlightClipSelector.BrakeToHover);
            Assert.That(brake.length, Is.EqualTo(FlightClipSelector.BrakeSeconds).Within(0.02f));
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
