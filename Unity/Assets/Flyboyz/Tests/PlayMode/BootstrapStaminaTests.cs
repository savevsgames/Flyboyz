using System.Collections;
using Flyboyz.Presentation.Stamina;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Flyboyz.Tests.PlayMode
{
    /// <summary>The stamina bar beside the kid. Same fixture and devices as the rest of the class.</summary>
    public sealed partial class BootstrapFlightTests
    {
        [UnityTest, Timeout(60000)]
        public IEnumerator StaminaMeterShowsOnlyWhileSomethingIsSpent()
        {
            StaminaMeter meter = rig.GetComponent<StaminaMeter>();
            yield return StartAt(12f, 0f);
            yield return Hold(0.5f, Key.W);
            Assert.That(meter.Opacity, Is.Zero, "cruising is free");

            yield return Hold(1.5f, Key.W, Key.LeftShift);
            Assert.That(meter.Opacity, Is.EqualTo(1f));
            Assert.That(flight.Stamina, Is.LessThan(0.9f));
            Capture("StaminaSpending");

            yield return Hold(3f);
            Assert.That(flight.Stamina, Is.EqualTo(1f));
            Assert.That(meter.Opacity, Is.Zero);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator StaminaMeterShowsATiredKidAndClearsOnRespawn()
        {
            StaminaMeter meter = rig.GetComponent<StaminaMeter>();
            yield return StartAt(12f, 0f);

            // Back and forth, so he never reaches a wall, where pushing is free.
            for (int i = 0; i < 90 && flight.CanBoost; i++)
            {
                yield return Hold(0.1f, i / 10 % 2 == 0 ? Key.W : Key.S, Key.LeftShift);
            }

            Assert.That(flight.CanBoost, Is.False);
            yield return Hold(1f);
            Assert.That(flight.Stamina, Is.InRange(0.01f, 0.24f));
            Assert.That(meter.Opacity, Is.EqualTo(1f));
            Capture("StaminaTired");

            flight.RequestSpawn(Spawn);
            yield return Hold(0.2f);
            Assert.That(meter.Opacity, Is.Zero);
        }
    }
}
