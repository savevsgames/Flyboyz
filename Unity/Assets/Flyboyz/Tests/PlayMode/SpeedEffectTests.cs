using System.Collections;
using Flyboyz.Presentation.Flight;
using Flyboyz.Presentation.SpeedEffect;
using Flyboyz.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Flyboyz.Tests.PlayMode
{
    /// <summary>Flies Bootstrap at cruise and boost and checks when the speed effect shows.</summary>
    public sealed class SpeedEffectTests
    {
        private FlightController flight;
        private SpeedEffectDriver effect;

        [UnitySetUp]
        public IEnumerator LoadBootstrap()
        {
            yield return SceneManager.LoadSceneAsync("Bootstrap", LoadSceneMode.Single);
            flight = GameObject.Find("/PlayerRoot").GetComponent<FlightController>();
            flight.GetComponent<FlightInputDriver>().enabled = false; // the test steers
            effect = Camera.main.GetComponent<SpeedEffectDriver>();
            Assert.That(effect, Is.Not.Null, "The Main Camera needs a SpeedEffectDriver");
            flight.RequestSpawn(new Vector3(-25f, 12f, 60f));
            yield return Fly(0.3f, 0f, false);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator ShowsAtBoostAndClearsAfterBraking()
        {
            yield return Fly(0.8f, 1f, false);
            Assert.That(effect.Amount, Is.Zero, "cruise");
            yield return Fly(0.8f, 1f, true);
            Assert.That(effect.Amount, Is.GreaterThan(0.95f), "boost");
            yield return Fly(1f, 0f, false);
            Assert.That(effect.Amount, Is.Zero, "after braking");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator RespawnClearsItAtOnce()
        {
            yield return Fly(0.8f, 1f, true);
            float atReset = -1f;
            flight.PoseReset += () => atReset = effect.Amount;
            flight.RequestSpawn(new Vector3(0f, 2f, 0f));
            yield return new WaitForFixedUpdate();
            yield return null;
            Assert.That(atReset, Is.Zero);
            Assert.That(effect.Amount, Is.Zero);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator StrengthZeroTurnsItOff()
        {
            effect.Strength = 0f;
            yield return Fly(0.8f, 1f, true);
            Assert.That(effect.Amount, Is.Zero);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator DetailDropsOnlyWhileThisCameraDraws()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                Assert.Ignore("Needs a graphics device");
            }

            float normal = QualitySettings.lodBias;
            float lowest = normal;
            void Watch(ScriptableRenderContext context, Camera rendering) =>
                lowest = Mathf.Min(lowest, QualitySettings.lodBias);

            // Added after the effect's own handler, so it sees the value culling will use.
            RenderPipelineManager.beginCameraRendering += Watch;
            yield return Fly(0.8f, 1f, true);
            Camera.main.Render();
            RenderPipelineManager.beginCameraRendering -= Watch;
            Assert.That(lowest, Is.LessThan(normal));
            Assert.That(QualitySettings.lodBias, Is.EqualTo(normal));
        }

        private IEnumerator Fly(float seconds, float ahead, bool boost)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                flight.SetIntent(new Vector2(0f, ahead), 0f, boost);
                yield return null;
            }
        }
    }
}
