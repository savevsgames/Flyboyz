using System.Collections;
using Flyboyz.Presentation.Flight;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Flyboyz.Tests.PlayMode
{
    public sealed partial class BootstrapFlightTests
    {
        [UnityTest, Timeout(30000)]
        public IEnumerator CurtainFoldHidesPilotAndExposureRestartsTheMemory()
        {
            GameObject.Find("/Course").SetActive(false);
            var dad = new GameObject("Dad mark");
            creatures.Add(dad);
            var spy = flight.gameObject.AddComponent<CurtainRailSpy>();
            spy.Configure(dad.transform);
            flight.RequestSpawn(Vector3.zero);
            yield return new WaitForFixedUpdate();
            yield return Hold(3.4f);
            Assert.That(spy.Heard, Is.GreaterThanOrEqualTo(1));
            Assert.That(spy.Retries, Is.Zero);
            flight.RequestSpawn(Vector3.left * 5);
            yield return new WaitForFixedUpdate();
            yield return Hold(1.2f);
            Assert.That(spy.Retries, Is.EqualTo(1));
            Assert.That(spy.Heard, Is.Zero);
            Assert.That(Vector3.Distance(flight.transform.position, CurtainRailSpy.Spawn), Is.LessThan(.1f));
            Object.DestroyImmediate(spy);
        }
    }
}
