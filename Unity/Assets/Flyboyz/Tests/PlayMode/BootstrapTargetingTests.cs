using System.Collections;
using Flyboyz.Presentation.Targeting;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Flyboyz.Tests.PlayMode
{
    /// <summary>Flying with a locked target, set directly because Combat does not choose targets yet.</summary>
    public sealed partial class BootstrapFlightTests
    {
        [UnityTest, Timeout(60000)]
        public IEnumerator ForwardReachesALockedTargetAnywhere([Values(0, 1, 2, 3)] int place)
        {
            var offsets = new[]
            {
                new Vector3(2f, 0f, 12f), new Vector3(-3f, 8f, 8f), new Vector3(-8f, -6f, 6f), new Vector3(8f, 3f, -8f)
            };
            yield return StartAt(12f, 0f);
            Transform creature = Creature(flight.transform.position + offsets[place]);
            TargetMarker marker = Lock(creature);
            yield return Hold(0.3f);
            Capture("Lock" + place);

            float nearest = float.MaxValue;
            Press(Key.W);
            for (float t = 0f; t < 3f && nearest > 1f; t += Time.deltaTime)
            {
                yield return null;
                nearest = Mathf.Min(nearest, Vector3.Distance(flight.transform.position, creature.position));
            }

            Capture("LockReached" + place);
            Debug.Log($"Locked target {place}: nearest {nearest:0.00}");
            Assert.That(nearest, Is.LessThan(1.6f));
            Object.DestroyImmediate(marker);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator SidewaysCirclesALockedTarget()
        {
            yield return StartAt(12f, 0f);
            Transform creature = Creature(flight.transform.position + new Vector3(0f, 0f, 4f));
            TargetMarker marker = Lock(creature);
            marker.SetCandidate(Creature(flight.transform.position + new Vector3(6f, 3f, 9f)));
            yield return Hold(0.5f);
            Capture("LockCandidate");
            yield return Hold(1f, Key.D);
            Capture("LockCircle");
            yield return Hold(1f, Key.D);
            Vector3 line = creature.position - flight.transform.position;
            float off = Vector3.Angle(rig.PlanarForward, new Vector3(line.x, 0f, line.z));
            Debug.Log($"Circling: {line.magnitude:0.00} away after 2 s, view {off:0.0} degrees off");
            Assert.That(line.magnitude, Is.InRange(3f, 7f));
            Assert.That(off, Is.LessThan(8f));
            Object.DestroyImmediate(marker);
        }

        private TargetMarker Lock(Transform creature)
        {
            // Pictures are 16:9, and the marker is laid out before they are taken.
            rig.GetComponent<Camera>().aspect = 16f / 9f;
            TargetMarker marker = rig.gameObject.AddComponent<TargetMarker>();
            marker.SetLocked(creature);
            rig.TrackTarget = creature;
            return marker;
        }

        private static Transform Creature(Vector3 position)
        {
            GameObject creature = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(creature.GetComponent<Collider>());
            creature.GetComponent<Renderer>().sharedMaterial =
                UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline.defaultMaterial;
            creature.transform.position = position;
            return creature.transform;
        }
    }
}
