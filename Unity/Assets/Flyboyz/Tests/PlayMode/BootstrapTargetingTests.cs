using System.Collections;
using System.Collections.Generic;
using Flyboyz.Presentation.Combat;
using Flyboyz.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Flyboyz.Tests.PlayMode
{
    /// <summary>The camera, marker and steering while TargetLock holds a target, through the real controls.</summary>
    public sealed partial class BootstrapFlightTests
    {
        private readonly List<GameObject> creatures = new List<GameObject>();

        [TearDown]
        public void RemoveCreatures()
        {
            creatures.ForEach(Object.DestroyImmediate);
            creatures.Clear();
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator APartnersWingsThinOutInFirstPerson()
        {
            yield return StartAt(12f, 0f);
            HitReactions partner = Partner(flight.transform.position + new Vector3(0f, 0f, 1.3f));
            try
            {
                Renderer wings = null;
                foreach (Renderer part in partner.GetComponentsInChildren<Renderer>(true))
                {
                    wings = part.name == "Wings" ? part : wings;
                }

                Assert.That(wings, Is.Not.Null);
                int membrane = System.Array.FindIndex(wings.sharedMaterials, m => m.renderQueue >= 3000);
                var block = new MaterialPropertyBlock();
                yield return PressLock();
                yield return Hold(0.5f);
                wings.GetPropertyBlock(block, membrane);
                Assert.That(block.isEmpty, Is.True, "normal from behind him");
                yield return Scroll(14);
                yield return null;
                Capture("FirstPersonWings");
                wings.GetPropertyBlock(block, membrane);
                Assert.That(block.GetColor("_BaseColor").a,
                    Is.LessThan(wings.sharedMaterials[membrane].GetColor("_BaseColor").a * 0.5f));
                yield return Scroll(-10);
                yield return null;
                wings.GetPropertyBlock(block, membrane);
                Assert.That(block.isEmpty, Is.True, "normal again after zooming out");
            }
            finally
            {
                Object.DestroyImmediate(partner.gameObject);
            }
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator ForwardReachesALockedTargetAnywhere([Values(0, 1, 2, 3)] int place)
        {
            var offsets = new[]
            {
                new Vector3(2f, 0f, 12f), new Vector3(-3f, 8f, 8f), new Vector3(-8f, -6f, 6f), new Vector3(8f, 3f, -8f)
            };
            yield return StartAt(12f, 0f);
            Targetable creature = Creature(flight.transform.position + offsets[place]);
            yield return LockWithTab(creature);
            Capture("Lock" + place);

            float nearest = float.MaxValue;
            Press(Key.W);
            for (float t = 0f; t < 3f && nearest > 1f; t += Time.deltaTime)
            {
                yield return null;
                nearest = Mathf.Min(nearest, Vector3.Distance(flight.transform.position, creature.Aim.position));
            }

            Capture("LockReached" + place);
            Debug.Log($"Locked target {place}: nearest {nearest:0.00}");
            Assert.That(nearest, Is.LessThan(1.6f));
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator SidewaysCirclesALockedTarget()
        {
            yield return StartAt(12f, 0f);
            Targetable creature = Creature(flight.transform.position + new Vector3(0f, 0f, 4f));
            Targetable other = Creature(flight.transform.position + new Vector3(6f, 3f, 9f));
            yield return LockWithTab(creature);

            // The pointer shows where a click would go while a direction is held.
            Press(Key.D);
            yield return null;
            yield return null;
            Assert.That(driver.Targeting.Candidate, Is.SameAs(other));
            Capture("LockCandidate");
            yield return Hold(2f, Key.D);
            Vector3 line = creature.Aim.position - flight.transform.position;
            float off = Vector3.Angle(rig.PlanarForward, new Vector3(line.x, 0f, line.z));
            Debug.Log($"Circling: {line.magnitude:0.00} away after 2 s, view {off:0.0} degrees off");
            Assert.That(driver.Targeting.Current, Is.SameAs(creature), "a direction alone must not switch");
            Assert.That(line.magnitude, Is.InRange(3f, 7f));
            Assert.That(off, Is.LessThan(8f));
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator RightClickLocksAndTheMouseTakesTheViewBack()
        {
            yield return StartAt(12f, 0f);
            Targetable creature = Creature(flight.transform.position + new Vector3(1f, 0f, 9f));
            yield return Hold(0.2f);
            yield return PressLock();
            yield return Hold(0.5f);
            Assert.That(driver.Targeting.Current, Is.SameAs(creature));
            Assert.That(rig.TrackTarget, Is.SameAs(creature.Aim));
            Capture("ClickLock");

            yield return Turn(5f);
            Assert.That(rig.TrackTarget, Is.SameAs(creature.Aim), "a nudge must not drop the target");

            yield return Turn(20f);
            Assert.That(rig.TrackTarget, Is.Null, "the mouse must move the view again");
            Assert.That(driver.Targeting.Current, Is.SameAs(creature), "still locked while in view");

            yield return Click();
            yield return null;
            Assert.That(rig.TrackTarget, Is.SameAs(creature.Aim), "attacking turns back to it");

            yield return Hold(0.5f);
            yield return Turn(20f);
            yield return PressLock();
            yield return null;
            Assert.That(rig.TrackTarget, Is.SameAs(creature.Aim), "right click turns back to it");
            yield return Hold(0.4f);
            yield return Turn(90f);
            Assert.That(driver.Targeting.Current, Is.Null, "looking away lets go");
            float yaw = rig.transform.eulerAngles.y;
            yield return Hold(0.3f);
            Assert.That(Mathf.DeltaAngle(yaw, rig.transform.eulerAngles.y), Is.EqualTo(0f).Within(0.1f));
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator ReticleShowsWhatCanBeLockedAndEscapeLetsGo()
        {
            yield return StartAt(12f, 0f);
            rig.GetComponent<Camera>().aspect = 16f / 9f;
            yield return Hold(0.2f);
            Assert.That(driver.Targeting.Lockable, Is.Null);
            Capture("ReticleIdle");

            Targetable creature = Creature(flight.transform.position + new Vector3(1f, 0f, 9f));
            yield return Hold(0.3f);
            Assert.That(driver.Targeting.Lockable, Is.SameAs(creature));
            Capture("ReticleReady");

            yield return PressLock();
            yield return Hold(0.5f);
            Assert.That(driver.Targeting.Current, Is.SameAs(creature));
            Assert.That(driver.Targeting.Lockable, Is.Null, "already locked");
            Capture("ReticleLocked");

            yield return PressLock();
            Assert.That(driver.Targeting.Current, Is.SameAs(creature), "the lock button defends while locked");

            yield return Hold(0.05f, Key.Escape);
            Assert.That(driver.Targeting.Current, Is.Null);
            Assert.That(rig.TrackTarget, Is.Null);
            Assert.That(driver.Paused, Is.False);
            yield return Hold(0.05f);
            yield return Hold(0.05f, Key.Escape);
            Assert.That(driver.Paused, Is.True, "with no lock, Escape pauses");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator StrikingWithoutALockLeavesTheCameraFree()
        {
            yield return StartAt(12f, 0f);
            Targetable near = Creature(flight.transform.position + new Vector3(0.6f, 0f, 1.2f));
            int hits = 0;
            near.Hit += _ => hits++;
            yield return null;
            float yaw = rig.transform.eulerAngles.y;
            yield return Click();
            yield return Hold(0.4f);
            Assert.That(hits, Is.EqualTo(1));
            Assert.That(driver.Targeting.Current, Is.Null);
            Assert.That(rig.TrackTarget, Is.Null);
            Assert.That(Mathf.DeltaAngle(yaw, rig.transform.eulerAngles.y), Is.EqualTo(0f).Within(0.1f));

            // A click that is still waiting must not take a lock made after it.
            Targetable far = Creature(flight.transform.position + new Vector3(0f, 0f, 12f));
            yield return Click();
            yield return Click();
            near.enabled = false;
            yield return PressLock();
            Assert.That(driver.Targeting.Current, Is.SameAs(far));
            yield return Hold(0.5f);
            Assert.That(driver.Targeting.Current, Is.SameAs(far));
        }

        private IEnumerator LockWithTab(Targetable creature)
        {
            // Pictures are 16:9, and the marker is laid out before they are taken.
            rig.GetComponent<Camera>().aspect = 16f / 9f;
            yield return null;
            yield return Hold(0.05f, Key.Tab);
            Assert.That(driver.Targeting.Current, Is.SameAs(creature));
            yield return Hold(0.5f);
        }

        private IEnumerator Turn(float degrees)
        {
            InputSystem.QueueStateEvent(mouse, new MouseState { delta = new Vector2(degrees * 10f, 0f) });
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState());
            yield return null;
            yield return null;
        }

        private Targetable Creature(Vector3 position)
        {
            GameObject creature = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            creatures.Add(creature);
            Object.DestroyImmediate(creature.GetComponent<Collider>());
            creature.GetComponent<Renderer>().sharedMaterial =
                UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline.defaultMaterial;
            creature.transform.position = position;
            return creature.AddComponent<Targetable>();
        }
    }
}
