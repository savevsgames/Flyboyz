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

        [UnityTest, Timeout(60000)]
        public IEnumerator HeavyChargePicture()
        {
            yield return StartAt(12f, 0f);
            HitReactions partner = Partner(flight.transform.position + new Vector3(0f, 0f, 1.4f));
            var targeting = flight.GetComponent<TargetLock>();
            try
            {
                yield return Hold(0.1f);
                InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
                targeting.SetCombatInput(false, true, StrikeZone.None);
                yield return WaitFor(() => flightAnimator.Clip == "HeavyHold", 0.5f);
                yield return null; // Allow Animator to evaluate the requested clip.
                AssertPlaying("HeavyHold");
                Capture("HeavyCharge");
            }
            finally
            {
                InputSystem.QueueStateEvent(mouse, new MouseState());
                Object.DestroyImmediate(partner.gameObject);
            }
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator FirstPersonReplyAfterHurt([Values(0, 1, 2, 3)] int placement)
        {
            yield return StartAt(12f, 0f);
            yield return Scroll(4);
            var partner = Partner(flight.transform.position + Vector3.forward * 1.4f);
            var enemy = partner.GetComponent<PracticeEnemy>();
            var target = partner.GetComponent<Targetable>();
            var defense = flight.gameObject.AddComponent<SparringDefense>();
            var show = flight.gameObject.AddComponent<DefenseAnimator>();
            var targeting = driver.Targeting;
            bool struck = false;
            defense.Resolved += (_, result) => struck |= result == AttackOutcome.Hit;
            void Place(float distance, float angle)
            {
                var point = flight.transform.position + Quaternion.Euler(0, angle, 0) * Vector3.forward * distance;
                partner.transform.position += point - target.Aim.position;
            }
            void MoveAfterStart(Targetable recipient, StrikeKind kind, int count)
            {
                if (placement == 2) Place(1.2f, 35);
                if (placement == 3) Place(6, 0);
            }
            try
            {
                yield return WaitFor(() => struck, 3f);
                Assert.That(struck, Is.True);
                Assert.That(flightAnimator.Clip, Is.EqualTo("Hurt"));
                defense.enabled = false; // Isolate the reply from further ring movement.
                if (placement == 1) Place(1.2f, 35);
                else Place(1.9f, 0);
                targeting.StrikeRequested += MoveAfterStart;
                int drops = targeting.DroppedContacts;
                yield return Click();
                yield return Hold(.45f);
                var sample = targeting.LastContact;
                Assert.That(sample.Clip, Is.EqualTo(placement == 1 ? "StrikePunch" : "StrikeDashPunch"));
                Assert.That(sample.Click, Is.EqualTo(placement == 1 ? 1.2f : 1.9f).Within(.06f));
                Assert.That(sample.Start, Is.EqualTo(sample.Click).Within(.01f));
                Assert.That(sample.Check, Is.EqualTo(placement == 3 ? ContactCheck.OutOfReach : ContactCheck.Delivered));
                Assert.That(sample.Contact <= 1.55f, Is.EqualTo(placement != 3));
                Assert.That(targeting.DroppedContacts - drops, Is.EqualTo(placement == 3 ? 1 : 0));
                Assert.That(enemy.Health, Is.EqualTo(placement == 3 ? 4 : 3));
            }
            finally
            {
                targeting.StrikeRequested -= MoveAfterStart;
                Object.DestroyImmediate(partner.gameObject);
                Object.DestroyImmediate(show);
                Object.DestroyImmediate(defense);
            }
        }

        /// <summary>He takes the blow, then charges into the block that follows it.</summary>
        [UnityTest, Timeout(60000)]
        public IEnumerator AHeavyAttackBreaksTheGuard()
        {
            yield return StartAt(12f, 0f);
            HitReactions partner = Partner(flight.transform.position + new Vector3(0f, 0f, 1.4f));
            var defense = flight.gameObject.AddComponent<SparringDefense>();
            var show = flight.gameObject.AddComponent<DefenseAnimator>();
            var targeting = flight.GetComponent<TargetLock>();
            bool struck = false;
            defense.Resolved += (_, result) => struck |= result == AttackOutcome.Hit;
            try
            {
                yield return WaitFor(() => struck, 3f);
                Assert.That(struck, Is.True);
                yield return Hold(0.1f);
                InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
                targeting.SetCombatInput(false, true, StrikeZone.None);
                yield return WaitFor(() => flightAnimator.Clip == "HeavyHold", 0.5f);
                yield return null; // Allow Animator to evaluate the requested clip.
                AssertPlaying("HeavyHold");
                // Wait for his next swing. His raised guard is breakable through windup.
                yield return WaitFor(() => targeting.ChargeProgress == 1f &&
                    partner.GetComponent<PracticeEnemy>().State == EnemyState.Attacking, 1.8f);
                Assert.That(targeting.ChargeProgress, Is.EqualTo(1f));
                AssertPlaying("HeavyHold");
                InputSystem.QueueStateEvent(mouse, new MouseState());
                targeting.SetCombatInput(false, false, StrikeZone.None);
                yield return WaitFor(() => flightAnimator.Clip == "HeavyPunch", 0.5f);
                yield return null; // Allow Animator to evaluate the requested clip.
                AssertPlaying("HeavyPunch");
                yield return WaitFor(() => partner.Clip == "GuardBroken", 0.5f);
                Assert.That(partner.Clip, Is.EqualTo("GuardBroken"));
                Assert.That(partner.GetComponent<PracticeEnemy>().Health, Is.EqualTo(4), "a broken guard costs no health");
                yield return Hold(0.1f);
                Capture("HeavyGuardBroken");
            }
            finally
            {
                InputSystem.QueueStateEvent(mouse, new MouseState());
                targeting.SetCombatInput(false, false, StrikeZone.None);
                Object.DestroyImmediate(partner.gameObject);
                Object.DestroyImmediate(show);
                Object.DestroyImmediate(defense);
            }
        }

        /// <summary>
        /// In slow time a heavy attack is quicker than his swing. The reaction plays on after the attack is called off.
        /// </summary>
        [UnityTest, Timeout(60000)]
        public IEnumerator AnInterruptedSwingKeepsItsReaction()
        {
            yield return StartAt(12f, 0f);
            HitReactions partner = Partner(flight.transform.position + new Vector3(0f, 0f, 1.4f));
            var targeting = flight.GetComponent<TargetLock>();
            InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Right)); // only locks
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState());
            yield return null;
            var defense = flight.gameObject.AddComponent<SparringDefense>();
            bool interrupted = false;
            defense.Resolved += (_, result) => interrupted |= result == AttackOutcome.Interrupted;
            try
            {
                yield return WaitFor(() => partner.Clip.StartsWith("Attack"), 1f);
                Assert.That(partner.Clip, Does.StartWith("Attack"));
                Press(Key.LeftCtrl);
                InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
                for (float t = 0f; !interrupted && t < 2f; t += Time.deltaTime)
                {
                    bool charge = t < 1.05f; // player clock, even in Fly Time
                    if (!charge)
                    {
                        InputSystem.QueueStateEvent(mouse, new MouseState());
                    }

                    targeting.SetCombatInput(true, charge, StrikeZone.None);
                    yield return null;
                }

                Assert.That(interrupted, Is.True);
                for (float t = 0f; t < 0.2f; t += Time.deltaTime)
                {
                    targeting.SetCombatInput(true, false, StrikeZone.None);
                    yield return null;
                }

                Assert.That(partner.Clip, Is.EqualTo("GuardBroken"));
                Capture("HeavyInterrupt");
            }
            finally
            {
                Press();
                InputSystem.QueueStateEvent(mouse, new MouseState());
                targeting.Clear();
                Object.DestroyImmediate(partner.gameObject);
                Object.DestroyImmediate(defense);
            }
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator ChargeIsVulnerableAndStationary([Values("hit","block","dodge","early")] string end)
        {
            yield return StartAt(12f, 0f);
            var partner = Partner(flight.transform.position + Vector3.forward * 1.4f);
            var targeting = driver.Targeting;
            var defense = flight.gameObject.AddComponent<SparringDefense>();
            try
            {
                yield return PressLock();
                float bar = flight.Stamina;
                InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
                yield return WaitFor(() => targeting.ChargeProgress > 0, .45f);
                Assert.That(targeting.StrikeClip, Is.EqualTo("HeavyHold"));
                var at = flight.transform.position;
                yield return Hold(.10f, Key.W, Key.LeftShift);
                Assert.That(Vector3.Distance(at, flight.transform.position), Is.LessThan(.01f));
                Press();
                if (end == "hit")
                {
                    yield return WaitFor(() => defense.HitsTaken == 1, 1f);
                    Assert.That(defense.HitsTaken, Is.EqualTo(1));
                }
                else if (end == "block")
                    InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left).WithButton(MouseButton.Right));
                else if (end == "dodge") Press(Key.Space);
                else InputSystem.QueueStateEvent(mouse, new MouseState());
                yield return WaitFor(() => targeting.ChargeProgress == 0, .25f);
                Assert.That(targeting.ChargeProgress, Is.Zero);
                if (end == "early") Assert.That(targeting.StrikeClip, Is.EqualTo("HeavyMiss"));
                else Assert.That(targeting.StrikeClip, Is.Null);
                Assert.That(flight.Stamina, Is.EqualTo(bar).Within(.001f));
                InputSystem.QueueStateEvent(mouse, new MouseState());
                yield return Hold(.6f);
                Assert.That(partner.GetComponent<PracticeEnemy>().Health, Is.EqualTo(4));
            }
            finally
            {
                Press();
                InputSystem.QueueStateEvent(mouse, new MouseState());
                targeting.Clear();
                Object.DestroyImmediate(partner.gameObject);
                Object.DestroyImmediate(defense);
            }
        }

        [UnityTest, Timeout(30000)]
        public IEnumerator ALostTargetEndsTheCharge()
        {
            yield return StartAt(12f, 0f);
            HitReactions partner = Partner(flight.transform.position + new Vector3(0f, 0f, 1.4f));
            var targeting = flight.GetComponent<TargetLock>();
            try
            {
                yield return Hold(0.1f);
                InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
                targeting.SetCombatInput(false, true, StrikeZone.None);
                yield return WaitFor(() => flightAnimator.Clip == "HeavyHold", 0.5f);
                yield return null; // Allow Animator to evaluate the requested clip.
                AssertPlaying("HeavyHold");
                targeting.Clear();
                yield return Hold(0.4f);
                Assert.That(flightAnimator.Held, Is.Null);
                AssertPlaying("Hover");
            }
            finally
            {
                InputSystem.QueueStateEvent(mouse, new MouseState());
                Object.DestroyImmediate(partner.gameObject);
            }
        }

        /// <summary>A swing seen at a quarter speed still lands its picture when the blow lands.</summary>
        [UnityTest, Timeout(60000)]
        public IEnumerator ThePartnerSwingsInSlowTime()
        {
            yield return StartAt(12f, 0f);
            HitReactions partner = Partner(flight.transform.position + new Vector3(0f, 0f, 1.4f));
            var body = partner.GetComponentInChildren<Animator>();
            var targeting = flight.GetComponent<TargetLock>();
            InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Right)); // only locks
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState());
            yield return null;
            Assert.That(targeting.Current, Is.Not.Null);
            var defense = flight.gameObject.AddComponent<SparringDefense>();
            bool landed = false;
            defense.Resolved += (_, __) => landed = true;
            try
            {
                yield return WaitFor(() => partner.Clip.StartsWith("Attack"), 1f);
                Press(Key.LeftCtrl);
                double start = Time.timeAsDouble;
                while (!landed && Time.timeAsDouble < start + 4)
                {
                    targeting.SetCombatInput(true, false, StrikeZone.None);
                    yield return null;
                }

                Assert.That(landed, Is.True);
                Assert.That(Time.timeAsDouble - start, Is.GreaterThan(2), "0.7 s at a quarter speed");
                Assert.That(body.speed, Is.EqualTo(FlyTime.FocusRate));
                AnimatorStateInfo swing = body.GetCurrentAnimatorStateInfo(0);
                Assert.That(swing.IsName(partner.Clip), Is.True);
                Assert.That(swing.normalizedTime * 1.2f, Is.EqualTo(0.7f).Within(0.05f));
                Capture("SlowTimeContact");
                Press();
                targeting.SetCombatInput(false, false, StrikeZone.None);
                yield return Hold(0.1f);
                Assert.That(body.speed, Is.EqualTo(1f));
            }
            finally
            {
                Press();
                targeting.Clear();
                Object.DestroyImmediate(partner.gameObject);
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
