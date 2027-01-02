using System.Collections;
using Flyboyz.Core;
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
        public IEnumerator AnswerOneAttack([Values(AttackOutcome.Hit, AttackOutcome.Countered,
            AttackOutcome.Evaded, AttackOutcome.Interrupted)] AttackOutcome expected)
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
            while (Time.timeAsDouble < due - .21) yield return null;
            if (expected == AttackOutcome.Countered)
                InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Right));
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
            InputSystem.QueueStateEvent(mouse, new MouseState());
            Press();
            yield return Hold(.4f);
            Assert.That(actual, Is.EqualTo(expected));
            Assert.That(answers, Is.EqualTo(1));
            Assert.That(defense.HitsTaken, Is.EqualTo(expected == AttackOutcome.Hit ? 1 : 0));
            Assert.That(enemy.Health, Is.EqualTo(expected == AttackOutcome.Countered ? 3 : 4));
            if (expected == AttackOutcome.Evaded)
                Assert.That(Vector3.Distance(flight.transform.position, Spawn), Is.EqualTo(2).Within(.05f));
            flight.RequestSpawn(Spawn);
            yield return new WaitForFixedUpdate();
            Assert.That(defense.HitsTaken, Is.Zero);
        }
    }
}
