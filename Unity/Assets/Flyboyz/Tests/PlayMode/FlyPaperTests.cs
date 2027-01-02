using System.Collections;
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
        public IEnumerator ReelTiesTwoEnemiesAndReloadsWithoutPullingTheKid()
        {
            Vector3 at = Spawn + Vector3.up * 500;
            flight.RequestSpawn(at);
            yield return new WaitForFixedUpdate();
            var gear = flight.gameObject.AddComponent<PilotWeaponry>();
            gear.Bind(new CampaignProgress(), null);
            gear.Teach(Weapon.Staff);
            gear.Teach(Weapon.Pebble);
            Assert.That(gear.Teach(Weapon.Reel) && gear.Select(Weapon.Reel), Is.True);
            var enemy = RingPartner(at + Vector3.forward * 7);
            yield return Hold(.1f);
            yield return Click();
            float limit = Time.realtimeSinceStartup + 1f;
            while (Time.realtimeSinceStartup < limit && (!enemy.IsSnared || enemy.transform.position.z >= at.z + 7))
                yield return null;
            var line = flight.GetComponent<FlyPaperLine>();
            Assert.That(line, Is.Not.Null);
            Assert.That(enemy.IsSnared && enemy.transform.position.z < at.z + 7, Is.True);
            var other = RingPartner(at + Vector3.right * 5);
            Assert.That(line.TryHook(other.GetComponent<Targetable>(), rig.transform), Is.True);
            Assert.That(line.Loaded && other.IsSnared, Is.True);
            yield return Hold(.25f);
            Assert.That(Vector3.Distance(flight.transform.position, at), Is.LessThan(.05f));
            flight.RequestSpawn(at);
            yield return new WaitForFixedUpdate();
            Assert.That(enemy.IsSnared || other.IsSnared, Is.False);
        }
    }
}
