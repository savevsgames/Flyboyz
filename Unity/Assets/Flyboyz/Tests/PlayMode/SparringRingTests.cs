using System.Collections;
using System.Collections.Generic;
using Flyboyz.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Flyboyz.Tests.PlayMode
{
    public sealed partial class BootstrapFlightTests
    {
        private PracticeEnemy RingPartner(Vector3 position)
        {
            var enemy = Creature(position).gameObject.AddComponent<PracticeEnemy>();
            enemy.Configure(flight, position);
            return enemy;
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator IdlePilotFacesThreeAttackersInTurn()
        {
            var at = Spawn + Vector3.up * 500;
            flight.RequestSpawn(at);
            yield return new WaitForFixedUpdate();
            var defense = flight.gameObject.AddComponent<SparringDefense>();
            var bounds = new Bounds(at + Vector3.forward * 15, new Vector3(52, 22, 32));
            defense.SetArena(bounds);
            var partners = new[]
            {
                RingPartner(at + new Vector3(-3.5f, -1, 12)),
                RingPartner(at + new Vector3(0, 2, 17)),
                RingPartner(at + new Vector3(3.5f, 0, 12))
            };
            var warnings = new List<Targetable>();
            defense.AttackCue += (target, _) => warnings.Add(target);
            for (float t = 0; t < 10 && defense.HitsTaken < 3; t += Time.deltaTime)
            {
                yield return null;
                for (int i = 0; i < partners.Length; i++)
                {
                    var p = partners[i].transform.position;
                    Assert.That(bounds.Contains(p), Is.True);
                    Assert.That(p.z, Is.GreaterThan(at.z - 1 + .54f));
                    for (int j = 0; j < i; j++)
                        Assert.That(Vector3.Distance(p, partners[j].transform.position), Is.GreaterThan(1.84f));
                }
            }
            Assert.That(defense.HitsTaken, Is.EqualTo(3));
            Assert.That(warnings.Count, Is.EqualTo(3));
            for (int i = 0; i < 3; i++) Assert.That(warnings[i].gameObject, Is.SameAs(partners[i].gameObject));
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator CommittedDashCatchesCirclingPartner()
        {
            Vector3 at = Spawn + Vector3.up * 500;
            flight.RequestSpawn(at);
            yield return new WaitForFixedUpdate();
            var defense = flight.gameObject.AddComponent<SparringDefense>();
            defense.SetArena(new Bounds(at, Vector3.one * 52));
            RingPartner(at + Vector3.left * 22);
            var partner = RingPartner(at + Vector3.forward * 8);
            yield return null;
            Assert.That(partner.Velocity.magnitude, Is.GreaterThan(0));
            yield return Click();
            Assert.That(driver.Targeting.StrikeClip, Is.EqualTo("StrikeDashPunch"));
            var committed = partner.transform.position;
            yield return Hold(.39f);
            Assert.That(partner.Health, Is.EqualTo(3));
            Assert.That(Vector3.Distance(partner.transform.position, committed), Is.LessThan(.01f));
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator PartnerCannotCrossThinWorldWall()
        {
            Vector3 at = Spawn + Vector3.up * 500;
            flight.RequestSpawn(at);
            yield return new WaitForFixedUpdate();
            var defense = flight.gameObject.AddComponent<SparringDefense>();
            defense.SetArena(new Bounds(at, Vector3.one * 24));
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            creatures.Add(wall);
            wall.layer = 6;
            wall.transform.position = at + Vector3.forward * 4;
            wall.transform.localScale = new Vector3(30, 30, .02f);
            Physics.SyncTransforms();
            var enemy = RingPartner(at + Vector3.forward * 8);
            yield return Hold(1f);
            Assert.That(enemy.transform.position.z - at.z, Is.InRange(4.54f, 7.99f));
            Assert.That(defense.Attacker, Is.Null);
        }
    }
}
