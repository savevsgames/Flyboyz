using System.Collections;
using Flyboyz.Presentation.SpeedEffect;
using Flyboyz.Presentation.Targeting;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Flyboyz.Tests.PlayMode
{
    /// <summary>Pictures of the speed effect, through the real controls.</summary>
    public sealed partial class BootstrapFlightTests
    {
        [UnityTest, Timeout(60000)]
        public IEnumerator SpeedEffectPictures()
        {
            var effect = rig.GetComponent<SpeedEffectDriver>();
            rig.GetComponent<Camera>().aspect = 16f / 9f;
            flight.RequestSpawn(new Vector3(-25f, 12f, 60f));
            yield return Hold(0.3f);
            yield return Hold(0.6f, Key.W);
            Assert.That(effect.Amount, Is.Zero, "cruise");

            // The presenter would clear these, because nothing is really locked.
            rig.GetComponent<TargetPresenter>().enabled = false;
            yield return null;
            Transform offScreen = Creature(rig.transform.position + rig.transform.right * 20f).transform;
            Transform onScreen = Creature(rig.transform.TransformPoint(new Vector3(-14f, 7f, 16f))).transform;
            offScreen.SetParent(rig.transform);
            onScreen.SetParent(rig.transform);
            var marker = rig.GetComponent<TargetMarker>();
            marker.SetLocked(offScreen);
            marker.SetCandidate(onScreen);

            yield return Hold(0.9f, Key.W, Key.LeftShift);
            Assert.That(effect.Amount, Is.GreaterThan(0.95f), "boost");
            Capture("SpeedAhead");
            effect.Strength = 0f;
            Capture("SpeedAheadOff");
            effect.Strength = 1f;

            yield return Hold(0.9f, Key.D, Key.LeftShift);
            Assert.That(effect.Amount, Is.GreaterThan(0.95f), "sideways");
            Capture("SpeedSideways");
        }
    }
}
