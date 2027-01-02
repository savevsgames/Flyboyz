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
        public IEnumerator PracticeCoverChangesWithTheLastAimedHit()
        {
            var where = Spawn + Vector3.forward * 3;
            var target = Creature(where);
            var enemy = target.gameObject.AddComponent<PracticeEnemy>();
            enemy.Configure(flight, where);
            var receive = typeof(Targetable).GetMethod("Receive",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            void Aim(StrikeZone zone) => receive.Invoke(target,
                new object[] { StrikeKind.Punch, Spawn, zone, StrikeWeight.Light });
            Aim(StrikeZone.Low);
            Assert.That(enemy.CoveredZone, Is.EqualTo(StrikeZone.Low));
            Aim(StrikeZone.Low);
            Assert.That(enemy.Health, Is.EqualTo(2));
            receive.Invoke(target, new object[] { StrikeKind.Punch, Spawn, StrikeZone.Low, StrikeWeight.Heavy });
            Assert.That(enemy.CoveredZone, Is.EqualTo(StrikeZone.None));
            Assert.That(enemy.IsStaggered, Is.True);
            Assert.That(enemy.Health, Is.EqualTo(2), "guard break leaves the follow-up for damage");
            Aim(StrikeZone.High);
            Assert.That(enemy.IsKnockedOut, Is.True);
            yield return null;
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator ApproachUsesSweptBody([Values(false, true)] bool obstructed)
        {
            Vector3 where = Spawn + Vector3.forward * 7;
            var enemy = Creature(where).gameObject.AddComponent<PracticeEnemy>();
            enemy.Configure(flight, where);
            if (obstructed)
            {
                // Clear centre ray, but a shoulder catches the edge of the wall.
                var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                creatures.Add(wall);
                wall.layer = 6;
                wall.transform.position = Spawn + new Vector3(1.1f, 0, 3);
                wall.transform.localScale = new Vector3(2, 4, .5f);
                Physics.SyncTransforms();
            }
            yield return Click();
            Assert.That(driver.Targeting.StrikeClip, Is.EqualTo("StrikeDashPunch"));
            yield return Hold(.5f);
            if (obstructed)
            {
                Assert.That(flight.transform.position.z, Is.LessThan(3f));
                Assert.That(enemy.Health, Is.EqualTo(4));
            }
            else
            {
                Assert.That(Vector3.Distance(flight.transform.position, where), Is.EqualTo(1.3f).Within(.05f));
                Assert.That(enemy.Health, Is.EqualTo(3));
            }
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator RapidDashStopsAtPartnerBeforeLockedTarget()
        {
            var target = Creature(Spawn + Vector3.forward * 8);
            var enemy = target.gameObject.AddComponent<PracticeEnemy>();
            enemy.Configure(flight, target.transform.position);
            yield return PressLock();
            Assert.That(driver.Targeting.Current, Is.SameAs(target));
            var at = Spawn + Vector3.forward * 3;
            var partner = Creature(at).gameObject.AddComponent<PracticeEnemy>();
            partner.Configure(flight, at);
            for (int i = 0; i < 8; i++)
            {
                yield return Click();
                yield return Hold(.06f);
                Assert.That(flight.transform.position.z, Is.LessThanOrEqualTo(at.z - SparringRing.PilotSpacing + .002f));
            }
            Assert.That(flight.transform.position.z, Is.GreaterThan(1.7f), "dash never approached");
            Assert.That(enemy.Health, Is.EqualTo(PracticeHealth.Maximum));
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator BoostStopsAtPartnerAndCanBackAway()
        {
            var at = Spawn + Vector3.forward * 4;
            var partner = Creature(at).gameObject.AddComponent<PracticeEnemy>();
            partner.Configure(flight, at);
            yield return Hold(.45f, UnityEngine.InputSystem.Key.W, UnityEngine.InputSystem.Key.LeftShift);
            Assert.That(flight.transform.position.z, Is.EqualTo(at.z - SparringRing.PilotSpacing).Within(.02f));
            yield return Hold(.15f, UnityEngine.InputSystem.Key.S);
            Assert.That(flight.transform.position.z, Is.LessThan(at.z - 2));
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator BoostGrazesPartnerWithoutStalling()
        {
            var at = Spawn + new Vector3(1.15f, 0, 6);
            var partner = Creature(at).gameObject.AddComponent<PracticeEnemy>();
            partner.Configure(flight, at);
            Press(UnityEngine.InputSystem.Key.W, UnityEngine.InputSystem.Key.LeftShift);
            yield return null;
            for (int i = 0; i < 30 && flight.transform.position.z < 7; i++)
            {
                yield return new WaitForFixedUpdate();
                Assert.That(Vector3.Distance(flight.transform.position, at),
                    Is.GreaterThanOrEqualTo(SparringRing.PilotSpacing - .002f));
                if (flight.transform.position.z >= 5.7f)
                    Assert.That(flight.Velocity.z, Is.GreaterThan(36), "lost over 10% of boost speed");
            }
            Assert.That(flight.transform.position.z, Is.GreaterThanOrEqualTo(7));
            Assert.That(flight.transform.position.x, Is.LessThan(-.01f), "missed graze");
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator StandingDodgeEscapesTwelveFruitFlies()
        {
            flight.gameObject.AddComponent<SparringDefense>();
            var ring = new Vector3[12];
            for (int i = 0; i < ring.Length; i++)
            {
                float angle = (i + .5f) * Mathf.PI / 6;
                ring[i] = Spawn + new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle)) * 3.84f;
                var partner = Creature(ring[i]).gameObject.AddComponent<PracticeEnemy>();
                partner.IsLightweight = true;
                partner.Configure(flight, ring[i]);
            }
            Press(UnityEngine.InputSystem.Key.W, UnityEngine.InputSystem.Key.Space);
            yield return null;
            Assert.That(flight.IsEvading, Is.True);
            Press();
            while (flight.IsEvading) yield return new WaitForFixedUpdate();
            Assert.That(flight.transform.position.z, Is.GreaterThan(3.84f));
            foreach (var at in ring)
                Assert.That(Vector3.Distance(flight.transform.position, at),
                    Is.GreaterThanOrEqualTo(SparringRing.PilotSpacing));
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator MarksShowWhatAStrikeReaches()
        {
            rig.GetComponent<Camera>().aspect = 16f / 9f;
            yield return StartAt(12f, 0f);
            Vector3 from = flight.transform.position, where = from + Vector3.forward * 13.4f;
            Targetable target = Creature(where);
            target.gameObject.AddComponent<PracticeEnemy>().Configure(flight, where);
            yield return Hold(.3f);
            Assert.That(driver.Targeting.Lockable, Is.SameAs(target));
            Assert.That(driver.Targeting.CanReach(target), Is.False);
            Capture("ReachReticleFar");
            yield return PressLock();
            yield return Hold(.5f);
            Capture("ReachLockFar");
            target.transform.position = from + Vector3.forward * 9;
            yield return Hold(.3f);
            Assert.That(driver.Targeting.CanReach(target), Is.True);
            Capture("ReachLockNear");
        }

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
                yield return PressLock();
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
