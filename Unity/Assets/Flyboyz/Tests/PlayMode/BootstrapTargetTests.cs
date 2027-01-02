using System.Collections;
using Flyboyz.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Flyboyz.Tests.PlayMode
{
    public sealed partial class BootstrapFlightTests
    {
        [UnityTest]
        public IEnumerator ClickChainsAndTabOnlySwitches()
        {
            TargetLock selection = driver.Targeting;
            var root = new GameObject("Target test");
            try
            {
                Targetable Add(Vector3 offset)
                {
                    var actor = new GameObject("Training creature");
                    actor.transform.SetParent(root.transform);
                    actor.transform.position = Spawn + offset;
                    return actor.AddComponent<Targetable>();
                }

                var centre = Add(new Vector3(0, .9f, 1.4f));
                var right = Add(new Vector3(3, .9f, 4));
                var above = Add(new Vector3(0, 4, 5));
                int changes = 0, requests = 0, hits = 0;
                selection.TargetChanged += _ => changes++;
                selection.StrikeRequested += (target, kind, count) => requests++;
                centre.Hit += _ => hits++;
                right.Hit += _ => hits++;
                yield return null;
                Assert.That(selection.Candidate, Is.SameAs(centre));

                yield return Hold(.05f, Key.Escape);
                yield return Hold(.05f);
                yield return Click();
                Assert.That(requests, Is.Zero, "cursor recapture attacked");
                yield return PressLock();
                Assert.That(requests, Is.Zero, "locking attacked");
                Assert.That(selection.Current, Is.SameAs(centre));
                yield return Click();
                Assert.That(selection.Current, Is.SameAs(centre));
                Assert.That(hits, Is.Zero, "click hit before contact");
                Assert.That(selection.StrikeClip, Is.EqualTo("StrikePunch"));
                Press(Key.D);
                yield return Click();
                Press();
                yield return Hold(.4f);
                Assert.That(selection.Current, Is.SameAs(right));
                Assert.That(selection.StrikeClip, Is.EqualTo("StrikeDashPunch"));
                yield return Hold(.4f);
                Assert.That(requests, Is.EqualTo(2));
                Assert.That(hits, Is.EqualTo(1), "remote melee damage");
                yield return Hold(.05f, Key.Tab);
                Assert.That(selection.Current, Is.SameAs(above));
                Assert.That(requests, Is.EqualTo(2));
                Assert.That(changes, Is.EqualTo(3));

                above.gameObject.SetActive(false);
                yield return null;
                Assert.That(selection.Current, Is.Null);
                Assert.That(changes, Is.EqualTo(4));
                yield return Click();
                flight.RequestSpawn(Spawn);
                yield return new WaitForFixedUpdate();
                Assert.That(selection.Current, Is.Null);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [UnityTest]
        public IEnumerator StrikeRechecksReachAndResetCancelsBuffer()
        {
            Targetable target = Creature(Spawn + Vector3.forward * 1.4f);
            int hits = 0, starts = 0;
            target.Hit += _ => hits++;
            driver.Targeting.StrikeRequested += (_, _, _) => starts++;
            yield return Click();
            target.transform.position = Spawn + Vector3.forward * 6;
            yield return Hold(.4f);
            Assert.That(starts, Is.EqualTo(1));
            Assert.That(hits, Is.Zero);
            target.transform.position = Spawn + Vector3.forward * 1.4f;
            yield return Click();
            yield return Click();
            driver.Targeting.Clear();
            yield return Hold(.65f);
            Assert.That(starts, Is.EqualTo(2));
            Assert.That(hits, Is.Zero);
        }

        [UnityTest]
        public IEnumerator GroundJabSignalsTwoContactsFromOneStart()
        {
            yield return StandOnTheFloor();
            Targetable target = Creature(flight.transform.position + Vector3.forward * 1.4f);
            int hits = 0, starts = 0;
            target.Hit += _ => hits++;
            driver.Targeting.StrikeRequested += (_, _, _) => starts++;
            yield return LockWithTab(target);
            yield return Click();
            yield return Hold(.4f);
            Assert.That(driver.Targeting.StrikeClip, Is.EqualTo("StrikeGroundJab"));
            Assert.That(starts, Is.EqualTo(1));
            Assert.That(hits, Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator WorldCoverBlocksSelectionAndReleasesLock()
        {
            var actor = new GameObject("Covered creature");
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                actor.transform.position = Spawn + Vector3.forward * 6;
                var target = actor.AddComponent<Targetable>();
                wall.layer = 6;
                wall.transform.position = Spawn + Vector3.forward * 3;
                wall.transform.localScale = new Vector3(4, 4, .25f);
                Physics.SyncTransforms();
                yield return PressLock();
                Assert.That(driver.Targeting.Current, Is.Null);
                wall.SetActive(false);
                yield return PressLock();
                Assert.That(driver.Targeting.Current, Is.SameAs(target));
                wall.SetActive(true);
                Physics.SyncTransforms();
                yield return null;
                Assert.That(driver.Targeting.Current, Is.Null);
            }
            finally
            {
                Object.DestroyImmediate(actor);
                Object.DestroyImmediate(wall);
            }
        }
    }
}
