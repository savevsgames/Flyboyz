using System.Collections;
using Flyboyz.Core;
using Flyboyz.Presentation.Targeting;
using Flyboyz.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Flyboyz.Tests.PlayMode
{
    public sealed partial class BootstrapFlightTests
    {
        [UnityTest, Timeout(30000)]
        public IEnumerator OpeningDashLandsOnActivePartner()
        {
            var defense = flight.gameObject.AddComponent<SparringDefense>();
            var target = Creature(Spawn + Vector3.forward * 8f);
            var enemy = target.gameObject.AddComponent<PracticeEnemy>();
            enemy.Configure(flight, target.transform.position);
            int initialHealth = enemy.Health;
            int warnings = 0;
            defense.AttackCue += (actor, deadline) =>
            {
                if (enemy.Health == initialHealth) warnings++;
            };
            yield return null;
            yield return Click();
            Assert.That(driver.Targeting.StrikeClip, Is.EqualTo("StrikeDashPunch"));
            yield return Hold(.40f);
            Assert.That(enemy.Health, Is.LessThan(initialHealth));
            Assert.That(warnings, Is.Zero);
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator TwoHitsGiveThePartnerATurn()
        {
            var defense = flight.gameObject.AddComponent<SparringDefense>();
            var front = Creature(Spawn + Vector3.forward * 6);
            var side = Creature(Spawn + new Vector3(5, 0, 4));
            var enemy = front.gameObject.AddComponent<PracticeEnemy>();
            enemy.Configure(flight, front.transform.position);
            var start = side.transform.position;
            side.gameObject.AddComponent<PracticeEnemy>().Configure(flight, start);
            yield return PressLock();
            Assert.That(driver.Targeting.Current, Is.SameAs(front));
            for (int i = 0; i < 6; i++)
            {
                yield return Click();
                yield return Hold(.11f);
            }
            Assert.That(enemy.Health, Is.EqualTo(2));
            Assert.That(defense.Attacker, Is.SameAs(front));
            Assert.That(side.transform.position.x, Is.LessThan(start.x));
            for (int i = 0; i < 8 && defense.HitsTaken == 0; ++i)
            {
                yield return Click();
                yield return Hold(.11f);
            }
            Assert.That(defense.HitsTaken, Is.EqualTo(1), "the warning survives continuing light attacks");
            flight.RequestSpawn(Spawn);
            yield return new WaitForFixedUpdate();
            Assert.That(side.transform.position, Is.EqualTo(start));
            Assert.That(enemy.Health, Is.EqualTo(4));
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator GuardDoesNotCoverAnotherPartner()
        {
            var defense = flight.gameObject.AddComponent<SparringDefense>();
            var front = Creature(Spawn + Vector3.forward * 1.8f);
            var side = Creature(Spawn + Vector3.right * 1.4f);
            side.gameObject.AddComponent<PracticeEnemy>().Configure(flight, side.transform.position);
            var right = new MouseState().WithButton(MouseButton.Right);
            InputSystem.QueueStateEvent(mouse, right);
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState());
            yield return null;
            Assert.That(driver.Targeting.Current, Is.SameAs(front));
            Assert.That(defense.Attacker, Is.SameAs(side));
            InputSystem.QueueStateEvent(mouse, right);
            yield return Hold(.8f);
            Assert.That(defense.Guard, Is.EqualTo(GuardState.Block));
            Assert.That(defense.HitsTaken, Is.EqualTo(1));
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator AttackWarningClosesInAndCallsTheParry([Values] bool locked)
        {
            var marker = rig.GetComponent<TargetMarker>();
            rig.GetComponent<Camera>().aspect = 16f / 9f;
            yield return StartAt(12f, 0f);
            Assert.That(marker.Threat, Is.Null);
            Vector3 at = flight.transform.position + Vector3.forward * 1.5f;
            Targetable target = Creature(at);
            if (locked)
            {
                yield return PressLock();
                yield return Hold(0.5f);
                Assert.That(driver.Targeting.Current, Is.SameAs(target));
            }

            target.gameObject.AddComponent<PracticeEnemy>().Configure(flight, at);
            var defense = flight.gameObject.AddComponent<SparringDefense>();
            yield return null;
            yield return null;
            Assert.That(defense.Attacker, Is.SameAs(target));
            Assert.That(marker.Threat, Is.SameAs(target.Aim));
            Assert.That(marker.ParryNow, Is.False);
            while (Time.timeAsDouble < defense.ContactTime - 0.4) yield return null;
            Capture(locked ? "AttackWarningLocked" : "AttackWarningFree");
            while (Time.timeAsDouble < defense.ContactTime - 0.15) yield return null;
            yield return null;
            Assert.That(marker.ParryNow, Is.EqualTo(locked), "only a locked attacker can be parried");
            Capture(locked ? "AttackContactLocked" : "AttackContactFree");
            yield return Hold(0.4f);
            Assert.That(defense.HitsTaken, Is.EqualTo(1));
            Assert.That(marker.Threat, Is.Null);
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator BoostSurvivesDodge()
        {
            flight.gameObject.AddComponent<SparringDefense>();
            yield return Hold(.45f, Key.W, Key.LeftShift);
            Assert.That(flight.Velocity.magnitude, Is.GreaterThan(flight.CruiseSpeed));
            Press(Key.W, Key.LeftShift, Key.Space);
            yield return null;
            Assert.That(flight.IsEvading, Is.True);
            Assert.That(flight.Velocity.magnitude, Is.GreaterThanOrEqualTo(17.5f));
            Press(Key.W, Key.LeftShift);
            while (flight.IsEvading) yield return new WaitForFixedUpdate();
            Assert.That(flight.Velocity.magnitude, Is.GreaterThan(flight.CruiseSpeed));
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator DodgeStopsAtWorld([Values(false, true)] bool fromBoost)
        {
            flight.gameObject.AddComponent<SparringDefense>();
            if (fromBoost)
            {
                yield return Hold(.5f, Key.W, Key.LeftShift);
                Assert.That(flight.Velocity.magnitude, Is.EqualTo(40f).Within(.1f));
            }
            var cover = GameObject.CreatePrimitive(PrimitiveType.Cube);
            creatures.Add(cover);
            cover.layer = 6;
            cover.transform.position = flight.transform.position + Vector3.right * 1.4f;
            cover.transform.localScale = new Vector3(.02f, 4, 24);
            Physics.SyncTransforms();
            Press(Key.D, Key.Space);
            yield return null;
            Press();
            yield return Hold(.35f);
            Assert.That(flight.transform.position.x, Is.InRange(.1f, 1.35f));
            Assert.That(flight.IsEvading, Is.False);
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator AnswerOneAttack([Values(AttackOutcome.Hit, AttackOutcome.Countered,
            AttackOutcome.Blocked, AttackOutcome.Evaded, AttackOutcome.Interrupted)] AttackOutcome expected)
        {
            var defense = flight.gameObject.AddComponent<SparringDefense>();
            Vector3 at = Spawn + Vector3.forward * 1.5f;
            var target = Creature(at);
            var enemy = target.gameObject.AddComponent<PracticeEnemy>();
            enemy.Configure(flight, at);
            int cues = 0, answers = 0;
            double due = 0;
            AttackOutcome actual = AttackOutcome.None;
            defense.AttackCue += (actor, deadline) =>
            {
                Assert.That(actor, Is.SameAs(target));
                cues++;
                due = deadline;
            };
            defense.Resolved += (_, result) =>
            {
                actual = result;
                answers++;
            };
            yield return null;
            yield return null;
            Assert.That(cues, Is.EqualTo(1));
            Assert.That(enemy.State, Is.EqualTo(EnemyState.Attacking));
            var right = new MouseState().WithButton(MouseButton.Right);
            InputSystem.QueueStateEvent(mouse, right);
            yield return null;
            Assert.That(flight.GetComponent<TargetLock>().Current, Is.SameAs(target));
            Assert.That(defense.Guard, Is.EqualTo(GuardState.None));
            if (expected != AttackOutcome.Hit)
            {
                InputSystem.QueueStateEvent(mouse, new MouseState());
                yield return null;
            }
            if (expected == AttackOutcome.Blocked)
                InputSystem.QueueStateEvent(mouse, right);
            while (Time.timeAsDouble < due - .14) yield return null;
            if (expected == AttackOutcome.Countered)
                InputSystem.QueueStateEvent(mouse, right);
            if (expected == AttackOutcome.Evaded) Press(Key.Space);
            if (expected == AttackOutcome.Interrupted)
            {
                var cover = GameObject.CreatePrimitive(PrimitiveType.Cube);
                creatures.Add(cover);
                cover.layer = 6;
                cover.transform.position = Spawn + Vector3.forward * .8f;
                cover.transform.localScale = new Vector3(4, 4, .1f);
                Physics.SyncTransforms();
            }
            yield return null;
            if (expected == AttackOutcome.Countered)
                InputSystem.QueueStateEvent(mouse, new MouseState());
            Press();
            yield return Hold(.4f);
            InputSystem.QueueStateEvent(mouse, new MouseState());
            Assert.That(actual, Is.EqualTo(expected));
            Assert.That(answers, Is.EqualTo(1));
            Assert.That(defense.HitsTaken, Is.EqualTo(expected == AttackOutcome.Hit ? 1 : 0));
            Assert.That(enemy.Health, Is.EqualTo(4));
            Assert.That(enemy.State, Is.EqualTo(EnemyState.Open));
            if (expected == AttackOutcome.Evaded)
                Assert.That(Vector3.Distance(flight.transform.position, Spawn), Is.EqualTo(3.5f).Within(.05f));
            flight.RequestSpawn(Spawn);
            yield return new WaitForFixedUpdate();
            Assert.That(defense.HitsTaken, Is.Zero);
        }
    }
}
