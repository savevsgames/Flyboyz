using System.Collections;
using System.Reflection;
using Flyboyz.Core;
using Flyboyz.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Flyboyz.Tests.PlayMode
{
    public sealed partial class BootstrapFlightTests
    {
        [UnityTest, Timeout(30000)]
        public IEnumerator HeavyKnocksDownOnTheNearSideOnly()
        {
            var at = Spawn + Vector3.up * 500;
            flight.RequestSpawn(at);
            yield return new WaitForFixedUpdate();
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            creatures.Add(wall);
            wall.layer = 6;
            wall.transform.position = at + Vector3.forward * 7;
            wall.transform.localScale = new Vector3(30, 30, .02f);
            Physics.SyncTransforms();
            var body = RingPartner(at + Vector3.forward * 1.5f);
            var near = RingPartner(at + Vector3.forward * 4);
            var far = RingPartner(at + Vector3.forward * 8);
            typeof(Targetable).GetMethod("Receive", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(body.GetComponent<Targetable>(), new object[]
                    { StrikeKind.Punch, at, StrikeZone.None, StrikeWeight.Heavy });
            Assert.That(body.IsThrown, Is.True);
            yield return Hold(.35f);
            Assert.That(body.transform.position.z - at.z, Is.InRange(6.3f, 6.46f));
            Assert.That(body.IsThrown, Is.False);
            Assert.That(near.IsStaggered, Is.True);
            Assert.That(far.IsStaggered, Is.False);
            flight.RequestSpawn(at);
            yield return new WaitForFixedUpdate();
            Assert.That(near.IsStaggered, Is.False);
        }
    }
}
