#if UNITY_EDITOR
using System.Collections;
using Flyboyz.Presentation.Combat;
using Flyboyz.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Flyboyz.Tests.PlayMode
{
    /// <summary>A sparring partner taking hits. Same fixture and devices as the rest of the class.</summary>
    public sealed partial class BootstrapFlightTests
    {
        private const string PartnerPath =
            "Assets/Flyboyz/Presentation/Characters/SparringPartner/SparringPartner.prefab";

        [UnityTest, Timeout(60000)]
        public IEnumerator ThePartnerFacesHimAndReactsToHits()
        {
            yield return StartAt(12f, 0f);
            HitReactions partner = Partner(flight.transform.position + new Vector3(0f, 0f, 1.3f));
            try
            {
                Vector3 place = partner.transform.position;
                yield return Hold(0.6f);
                Transform body = partner.transform.Find("Visual");
                Assert.That(partner.Clip, Is.EqualTo("Hover"));
                Assert.That(Vector3.Angle(body.forward, Vector3.back), Is.LessThan(5f), "should face the player");

                yield return Click();
                yield return WaitFor(() => partner.Clip == "Hurt", 0.5f);
                Assert.That(partner.Clip, Is.EqualTo("Hurt"));
                yield return Hold(0.15f);
                Capture("PartnerHurt");

                yield return WaitFor(() => !partner.IsReacting, 2f);
                partner.React(HitReaction.Launched);
                yield return Hold(0.3f);
                Assert.That(partner.Clip, Is.EqualTo("Knockback"));
                Assert.That(body.position.z, Is.GreaterThan(place.z + 0.4f), "should be thrown away from the player");
                Capture("PartnerLaunched");
                yield return Hold(0.5f);
                Assert.That(partner.Clip, Is.EqualTo("KnockbackImpact"));
                yield return WaitFor(() => !partner.IsReacting, 4f);
                yield return Hold(2f);
                Assert.That(partner.Clip, Is.EqualTo("Hover"));
                Assert.That(Vector3.Distance(body.position, place), Is.LessThan(0.05f));
                Assert.That(partner.transform.position, Is.EqualTo(place), "the root belongs to gameplay");
            }
            finally
            {
                Object.DestroyImmediate(partner.gameObject);
            }
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator ThePartnerGuardsOnTheFloor()
        {
            yield return StandOnTheFloor();
            HitReactions partner = Partner(new Vector3(0f, 0.715f, 1.5f));
            try
            {
                yield return Hold(0.5f);
                Assert.That(partner.Clip, Is.EqualTo("GroundGuard"));
                Capture("PartnerGuard");
            }
            finally
            {
                Object.DestroyImmediate(partner.gameObject);
            }
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator AKnockoutDropsThePartnerUntilTheReset()
        {
            yield return StartAt(12f, 0f);
            Vector3 start = flight.transform.position;
            HitReactions partner = Partner(start + new Vector3(0f, 0f, 1.3f));
            try
            {
                Transform body = partner.transform.Find("Visual");
                for (int i = 0; i < 3; i++) // punch, punch, kick: four health
                {
                    yield return Click();
                    yield return Hold(0.38f);
                }

                Assert.That(partner.GetComponent<PracticeEnemy>().IsKnockedOut, Is.True);
                Assert.That(partner.IsDown, Is.True);
                Capture("PartnerKnockedOut");
                yield return WaitFor(() => partner.HasLanded, 4f);
                Assert.That(partner.HasLanded, Is.True);
                yield return Hold(0.5f);
                Assert.That(Vector3.Angle(body.forward, Vector3.up), Is.LessThan(1f), "should lie on its back");
                Assert.That(Physics.Raycast(body.position, Vector3.down, out RaycastHit floor, 2f, 1 << 6), Is.True);
                Assert.That(floor.distance, Is.EqualTo(0.4f).Within(0.05f));
                Transform view = Camera.main.transform; // the rig takes it back next frame
                view.position = body.position + new Vector3(1.6f, 1.4f, -1.6f);
                view.LookAt(body.position);
                Capture("PartnerDown");

                flight.RequestSpawn(start);
                yield return new WaitForFixedUpdate();
                yield return Hold(0.3f);
                Assert.That(partner.IsDown, Is.False);
                Assert.That(partner.Clip, Is.EqualTo("Hover"));
                Assert.That(Vector3.Distance(body.position, partner.transform.position), Is.LessThan(0.01f));
            }
            finally
            {
                Object.DestroyImmediate(partner.gameObject);
            }
        }

        private HitReactions Partner(Vector3 position)
        {
            var partner = Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<GameObject>(PartnerPath), position, Quaternion.identity);
            partner.GetComponent<PracticeEnemy>().Configure(flight, position);
            return partner.GetComponent<HitReactions>();
        }

        private static IEnumerator WaitFor(System.Func<bool> done, float limit)
        {
            for (float t = 0f; !done() && t < limit; t += Time.deltaTime)
            {
                yield return null;
            }
        }
    }
}
#endif
