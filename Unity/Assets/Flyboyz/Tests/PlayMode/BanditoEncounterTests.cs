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
        public IEnumerator BanditosRetryAndClearOnce()
        {
            Vector3 at = Spawn + Vector3.up * 500;
            flight.RequestSpawn(at);
            yield return new WaitForFixedUpdate();
            var fight = flight.gameObject.AddComponent<BanditoEncounter>();
            int clears = 0;
            fight.FightCleared += () => clears++;
            fight.Begin(new Bounds(at, Vector3.one * 42),
                new[] { at, at + Vector3.forward * 15, at + Vector3.right * 15 }, 1, 2);
            yield return null;
            Assert.That(fight.Wave, Is.EqualTo(1));
            var receive = typeof(Targetable).GetMethod("Receive", BindingFlags.Instance | BindingFlags.NonPublic);
            void Defeat(string suffix)
            {
                var target = GameObject.Find("Mosquito Bandito " + suffix).GetComponent<Targetable>();
                Assert.That(Vector3.Distance(target.transform.position, at), Is.GreaterThan(1.18f));
                var kick = new object[] { StrikeKind.Kick, at, StrikeZone.None, StrikeWeight.Light };
                receive.Invoke(target, kick);
                receive.Invoke(target, kick);
                Assert.That(target.gameObject.activeSelf, Is.False);
            }
            Defeat("1-1");
            yield return null;
            Assert.That(fight.Remaining, Is.EqualTo(2));
            flight.RequestSpawn(at);
            yield return new WaitForFixedUpdate();
            yield return null;
            Assert.That(fight.Wave, Is.EqualTo(1));
            Assert.That(GameObject.Find("Mosquito Bandito 2-1"), Is.Null);
            Defeat("1-1");
            yield return null;
            Defeat("2-1");
            Assert.That(fight.Cleared, Is.False);
            Defeat("2-2");
            yield return null;
            yield return null;
            Assert.That(fight.Cleared, Is.True);
            Assert.That(clears, Is.EqualTo(1));
            Assert.That(flight.GetComponent<SparringDefense>().Attacker, Is.Null);
        }
    }
}
