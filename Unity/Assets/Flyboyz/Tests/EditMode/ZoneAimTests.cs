using Flyboyz.Core;
using Flyboyz.Presentation.Flight;
using Flyboyz.Presentation.Targeting;
using NUnit.Framework;

namespace Flyboyz.Tests.EditMode
{
    public sealed class ZoneAimTests
    {
        [Test]
        public void TheMouseSlidesBetweenThreeZones()
        {
            var aim = new ZoneAim();
            Assert.That(aim.Zone, Is.EqualTo(StrikeZone.Middle));
            aim.Add(5f);
            Assert.That(aim.Zone, Is.EqualTo(StrikeZone.Middle), "a small movement must not leave the middle");
            aim.Add(5f);
            Assert.That(aim.Zone, Is.EqualTo(StrikeZone.High));
            aim.Add(500f);
            Assert.That(aim.Height, Is.EqualTo(1f));
            aim.Add(-ZoneAim.Limit);
            Assert.That(aim.Zone, Is.EqualTo(StrikeZone.Middle), "turning back must answer at once");
            aim.Add(-10f);
            Assert.That(aim.Zone, Is.EqualTo(StrikeZone.Low));
            aim.Centre();
            Assert.That(aim.Zone, Is.EqualTo(StrikeZone.Middle));
        }

        [Test]
        public void TheHoverKeyTurnsItOnAndOff()
        {
            var hover = new LowHoverToggle();
            Assert.That(hover.Step(true, false, 0f), Is.True);
            Assert.That(hover.Step(false, false, 0f), Is.True, "stays on without the key");
            Assert.That(hover.Step(true, false, 0f), Is.False);

            hover.Step(true, false, 0f);
            Assert.That(hover.Step(false, true, 0f), Is.False, "taking off ends it");
            Assert.That(hover.Step(false, false, 0f), Is.False, "and it stays off");

            hover.Step(true, false, 0f);
            Assert.That(hover.Step(false, false, LowHoverToggle.Reach), Is.False, "so does leaving the floor behind");
            Assert.That(hover.Step(true, false, LowHoverToggle.Reach), Is.False, "it needs a floor in reach");
            Assert.That(hover.Step(true, false, 12f), Is.True, "he sinks to a floor further down");
        }
    }
}
