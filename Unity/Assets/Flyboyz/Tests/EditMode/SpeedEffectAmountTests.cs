using Flyboyz.Presentation.SpeedEffect;
using NUnit.Framework;

namespace Flyboyz.Tests.EditMode
{
    public sealed class SpeedEffectAmountTests
    {
        private const float Frame = 1f / 60f;

        [TestCase(0f, 0f)]
        [TestCase(10f, 0f)] // Precise cruise
        [TestCase(12f, 0f)] // Swift cruise
        [TestCase(20f, 1f)] // Precise boost
        [TestCase(26f, 1f)] // Swift boost
        public void OnlyBoostSpeedShowsIt(float speed, float expected)
        {
            Assert.That(Hold(new SpeedEffectAmount(), speed, 1f), Is.EqualTo(expected));
        }

        [Test]
        public void ItFadesInsteadOfJumping()
        {
            var amount = new SpeedEffectAmount();
            Assert.That(amount.Step(20f, true, Frame), Is.InRange(0.01f, 0.2f));
            Hold(amount, 20f, 1f);
            Assert.That(amount.Step(0f, false, Frame), Is.InRange(0.8f, 0.99f));
            Assert.That(Hold(amount, 0f, 0.5f), Is.Zero);
        }

        [Test]
        public void ResetClearsItAtOnce()
        {
            var amount = new SpeedEffectAmount();
            Hold(amount, 20f, 1f);
            amount.Reset();
            Assert.That(amount.Value, Is.Zero);
        }

        [Test]
        public void ADodgeDoesNotShowItButALongDashDoes()
        {
            var amount = new SpeedEffectAmount();
            Assert.That(Hold(amount, 17.5f, 0.2f, false), Is.Zero, "3.5 units in 0.2 s");
            Assert.That(Hold(amount, 0f, 0.1f, false), Is.Zero);
            Assert.That(Hold(amount, 20f, 0.6f, false), Is.EqualTo(1f));
        }

        private static float Hold(SpeedEffectAmount amount, float speed, float seconds, bool boosting = true)
        {
            for (float t = 0f; t < seconds; t += Frame)
            {
                amount.Step(speed, boosting, Frame);
            }

            return amount.Value;
        }
    }
}
