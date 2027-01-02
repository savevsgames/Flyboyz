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
        private static void FinishWithHeavy(Targetable target, Vector3 origin)
        {
            var receive = typeof(Targetable).GetMethod("Receive", BindingFlags.Instance | BindingFlags.NonPublic);
            foreach (var weight in new[] { StrikeWeight.Light, StrikeWeight.Heavy })
                receive.Invoke(target, new object[] { StrikeKind.Kick, origin, StrikeZone.None, weight });
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator KnockoutMovesTheOriginalRootAndResetCancelsTravel()
        {
            var at = Spawn + Vector3.up * 500;
            flight.RequestSpawn(at);
            yield return new WaitForFixedUpdate();
            Vector3 start = at + Vector3.forward * 3;
            var body = RingPartner(start);
            var target = body.GetComponent<Targetable>();
            int roots = body.gameObject.scene.rootCount;
            FinishWithHeavy(target, at);
            Assert.That(body.gameObject.scene.rootCount, Is.EqualTo(roots), "no detached projectile");
            Assert.That(body.Health, Is.Zero);
            Assert.That(target.enabled, Is.False);
            Assert.That(body.IsThrown, Is.True);
            yield return Hold(.5f);
            Assert.That(body.transform.position.z - start.z, Is.EqualTo(HeavyStrike.Distance).Within(.01f));
            Assert.That(body.gameObject.activeSelf, Is.True, "training keeps the downed partner");
            Assert.That(body.IsThrown, Is.False);
            Assert.That(target.enabled, Is.False);

            flight.RequestSpawn(at);
            yield return new WaitForFixedUpdate();
            FinishWithHeavy(target, at);
            Assert.That(body.IsThrown, Is.True);
            flight.RequestSpawn(at);
            yield return new WaitForFixedUpdate();
            yield return Hold(.1f);
            Assert.That(body.transform.position, Is.EqualTo(start));
            Assert.That(body.IsThrown, Is.False);
            Assert.That(target.enabled, Is.True);
            Assert.That(body.Health, Is.EqualTo(PracticeHealth.Maximum));
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator BanditoWaveWaitsForTheFinishingThrow()
        {
            var at = Spawn + Vector3.up * 500;
            flight.RequestSpawn(at);
            yield return new WaitForFixedUpdate();
            var fight = flight.gameObject.AddComponent<BanditoEncounter>();
            int clears = 0;
            fight.FightCleared += () => clears++;
            fight.Begin(new Bounds(at, Vector3.one * 52),
                new[] { at + Vector3.forward * 10, at + Vector3.right * 10 }, 1, 1);
            yield return null;
            for (int wave = 1; wave <= 2; ++wave)
            {
                var root = GameObject.Find($"Mosquito Bandito {wave}-1");
                var target = root.GetComponent<Targetable>();
                FinishWithHeavy(target, at);
                Assert.That(fight.Remaining, Is.Zero, "KO counts now");
                Assert.That(root.activeSelf, Is.True);
                Assert.That(target.enabled, Is.False);
                yield return null;
                Assert.That(fight.Wave, Is.EqualTo(wave));
                Assert.That(fight.Cleared, Is.False);
                Assert.That(clears, Is.Zero);
                yield return Hold(.5f);
                Assert.That(root == null || !root.activeSelf, Is.True);
            }
            Assert.That(fight.Cleared, Is.True);
            Assert.That(clears, Is.EqualTo(1));
        }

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
            var beside = RingPartner(at + new Vector3(2.3f, 0, .3f));
            var second = RingPartner(at + new Vector3(-2.3f, 0, 4));
            var outside = RingPartner(at + new Vector3(2.8f, 0, 4));
            var far = RingPartner(at + Vector3.forward * 8);
            typeof(Targetable).GetMethod("Receive", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(body.GetComponent<Targetable>(), new object[]
                    { StrikeKind.Punch, at, StrikeZone.None, StrikeWeight.Heavy });
            Assert.That(body.IsThrown, Is.True);
            Assert.That(body.Health, Is.Zero, "a fully charged fist knocks out the partner");
            Assert.That(beside.IsStaggered, Is.True, "initial shock");
            yield return Hold(.35f);
            Assert.That(second.IsStaggered, Is.True, "all along the path");
            Assert.That(outside.IsStaggered, Is.False);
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
