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
        public IEnumerator ThreePartnersKnockOutAndReturnOnRespawn()
        {
            var enemies = new PracticeEnemy[3];
            int hits = 0, staggers = 0, knockouts = 0, resets = 0;
            for (int i = 0; i < enemies.Length; i++)
            {
                var where = Spawn + new Vector3((i - 1) * .45f, 0, 1.4f);
                var enemy = enemies[i] = Creature(where).gameObject.AddComponent<PracticeEnemy>();
                enemy.Configure(flight, where);
                enemy.Configure(flight, where); // replacing the binding must not double damage
                enemy.Hit += (kind, direction) =>
                {
                    Assert.That(direction.z, Is.GreaterThan(.9f));
                    Assert.That(kind, Is.EqualTo(hits % 3 == 2 ? StrikeKind.Kick : StrikeKind.Punch));
                    hits++;
                };
                enemy.Staggered += () => staggers++;
                enemy.KnockedOut += () => knockouts++;
                enemy.ResetPerformed += () => resets++;
            }

            for (int i = 0; i < 3; i++)
            {
                yield return Click();
                var locked = driver.Targeting.Current;
                Assert.That(locked, Is.Not.Null);
                yield return Hold(.36f);
                yield return Click();
                yield return Hold(.36f);
                yield return Click();
                yield return Hold(.4f);
                Assert.That(locked.enabled, Is.False);
                Assert.That(driver.Targeting.Current, Is.Null);
            }
            Assert.That((hits, staggers, knockouts), Is.EqualTo((9, 6, 3)));
            foreach (var enemy in enemies) enemy.transform.position += Vector3.up * 10;
            flight.RequestSpawn(Spawn);
            yield return new WaitForFixedUpdate();
            yield return null;
            Assert.That(resets, Is.EqualTo(3));
            foreach (var enemy in enemies)
            {
                Assert.That(enemy.GetComponent<Targetable>().enabled, Is.True);
                Assert.That(enemy.Health, Is.EqualTo(PracticeHealth.Maximum));
                Assert.That(enemy.transform.position.y, Is.EqualTo(Spawn.y));
            }
        }
    }
}
