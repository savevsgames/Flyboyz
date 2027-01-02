#if UNITY_EDITOR
using System.Collections;
using Flyboyz.Core;
using Flyboyz.Presentation.Combat;
using Flyboyz.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Flyboyz.Tests.PlayMode
{
    /// <summary>What the kid and a partner show for each answer to an attack.</summary>
    public sealed partial class BootstrapFlightTests
    {
        [UnityTest, Timeout(60000)]
        public IEnumerator BothShowHowAnAttackEnds(
            [Values(AttackOutcome.Hit, AttackOutcome.Countered, AttackOutcome.Blocked, AttackOutcome.Evaded)]
            AttackOutcome outcome)
        {
            yield return StartAt(12f, 0f);
            HitReactions partner = Partner(flight.transform.position + new Vector3(0f, 0f, 1.4f));
            var defense = flight.gameObject.AddComponent<SparringDefense>();
            var show = flight.gameObject.AddComponent<DefenseAnimator>();
            var right = new MouseState().WithButton(MouseButton.Right);
            double due = 0;
            AttackOutcome seen = AttackOutcome.None;
            defense.AttackCue += (_, deadline) => due = deadline;
            defense.Resolved += (_, result) => seen = result;
            try
            {
                yield return WaitFor(() => due > 0, 1f);
                Assert.That(due, Is.GreaterThan(0));
                Assert.That(partner.Clip, Does.StartWith("Attack"), "the swing starts with the warning");

                // The first press only locks.
                InputSystem.QueueStateEvent(mouse, right);
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState());
                yield return null;
                while (Time.timeAsDouble < due - (outcome == AttackOutcome.Blocked ? 0.45 : 0.12))
                {
                    yield return null;
                }

                Capture("Attack" + outcome + "WindUp");
                if (outcome == AttackOutcome.Evaded)
                {
                    Press(Key.D, Key.Space);
                }
                else if (outcome != AttackOutcome.Hit)
                {
                    InputSystem.QueueStateEvent(mouse, right);
                }

                yield return WaitFor(() => seen != AttackOutcome.None, 1f);
                Press();
                Assert.That(seen, Is.EqualTo(outcome));
                yield return null;
                string kid = outcome == AttackOutcome.Hit ? "Hurt"
                    : outcome == AttackOutcome.Countered ? "Parry"
                    : outcome == AttackOutcome.Blocked ? "BlockHit" : "EvadeRoll";
                AssertPlaying(kid);
                if (outcome == AttackOutcome.Countered)
                {
                    Assert.That(partner.Clip, Is.EqualTo("Parried"));
                }

                yield return Hold(0.1f);
                Capture("Attack" + outcome);
                if (outcome == AttackOutcome.Blocked)
                {
                    yield return Hold(0.5f);
                    AssertPlaying("Block");
                    Assert.That(defense.Guard, Is.EqualTo(GuardState.Block));
                }

                InputSystem.QueueStateEvent(mouse, new MouseState());
                yield return WaitFor(() => partner.Clip == "Block", 1f);
                Assert.That(partner.Clip, Is.EqualTo("Block"), "it guards after the opening");
                yield return WaitFor(() => partner.Clip == "Parry", 1f);
                Assert.That(partner.Clip, Is.EqualTo("Parry"));
                yield return null;
                Assert.That(flightAnimator.Clip, Is.Not.EqualTo("Block"), "letting go lowers the guard");
            }
            finally
            {
                InputSystem.QueueStateEvent(mouse, new MouseState());
                Object.DestroyImmediate(partner.gameObject);
                Object.DestroyImmediate(show);
                Object.DestroyImmediate(defense);
            }
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator AHeldClipComesBackAfterAMove()
        {
            yield return StartAt(12f, 0f);
            Assert.That(flightAnimator.HoldMove("Block", Vector3.forward), Is.True);
            yield return Hold(1.5f);
            AssertPlaying("Block");
            Assert.That(flightAnimator.PlayMove("BlockHit", Vector3.forward), Is.True);
            yield return Hold(0.2f);
            AssertPlaying("BlockHit");
            yield return Hold(0.3f);
            AssertPlaying("Block");
            flightAnimator.EndMove();
            yield return Hold(0.3f);
            Assert.That(flightAnimator.IsMoving, Is.False);
            AssertPlaying("Hover");
        }
    }
}
#endif
