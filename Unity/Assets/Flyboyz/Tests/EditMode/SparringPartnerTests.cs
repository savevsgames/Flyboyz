using System.Linq;
using Flyboyz.Core;
using Flyboyz.Presentation.Characters.Editor;
using Flyboyz.Presentation.Combat;
using Flyboyz.Runtime;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Flyboyz.Tests.EditMode
{
    public sealed class SparringPartnerTests
    {
        private GameObject partner;

        [SetUp]
        public void Spawn()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SparringPartnerImport.PrefabPath);
            Assert.That(prefab, Is.Not.Null, "Run Flyboyz > Import Sparring Partner first");
            partner = Object.Instantiate(prefab);
        }

        [TearDown]
        public void Remove()
        {
            if (partner != null)
            {
                Object.DestroyImmediate(partner);
            }
        }

        [Test]
        public void PrefabIsATargetAimedAtItsChest()
        {
            var target = partner.GetComponent<Targetable>();
            Assert.That(partner.GetComponent<HitReactions>(), Is.Not.Null);
            Assert.That(partner.GetComponent<PracticeEnemy>(), Is.Not.Null);
            Assert.That(partner.transform.localScale, Is.EqualTo(Vector3.one));
            Assert.That(target.Radius, Is.EqualTo(0.3f));
            Assert.That(target.Aim.parent.name, Is.EqualTo("Chest"));
            SparringPartnerImport.LoadClips().First(clip => clip.name == "Hover")
                .SampleAnimation(partner.GetComponentInChildren<Animator>().gameObject, 0f);
            Assert.That(Vector3.Distance(target.Aim.position, new Vector3(0f, 0.12f, 0f)), Is.LessThan(0.01f));
            Assert.That(partner.GetComponentsInChildren<Collider>(true), Is.Empty);
            Assert.That(partner.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials), Has.None.Null);
        }

        [Test]
        public void ItCarriesTheClipsItNeeds()
        {
            string[] clips = SparringPartnerImport.LoadClips().Select(clip => clip.name).ToArray();
            Assert.That(
                new[] { "GroundGuard", "Hover", "Hurt", "Knockback", "KnockbackImpact", "Stunned", "Snared" }, Is.SubsetOf(clips));
            Assert.That(clips, Has.Length.LessThan(KidImport.LoadClips().Length));
        }

        [Test]
        public void TheFlyPaperIsHiddenUntilHeIsCaught()
        {
            Transform wrap = partner.GetComponentsInChildren<Transform>(true).First(part => part.name == "Prop_Snare");
            Assert.That(wrap.gameObject.activeSelf, Is.False);
            Assert.That(wrap.parent.name, Is.EqualTo("Hips"));
        }

        [TestCase(0f, 0f, 1f, null)]
        [TestCase(0f, 0f, 16f, "FlyForward")]
        [TestCase(5f, 0f, 1f, "BankRight")]
        [TestCase(-5f, 0f, 1f, "BankLeft")]
        [TestCase(0f, 0f, -12f, null)]
        [TestCase(1f, 8f, 2f, "Climb")]
        [TestCase(1f, -8f, 2f, "Dive")]
        public void ItFliesTheWayItMoves(float x, float y, float z, string clip)
        {
            Quaternion turn = Quaternion.Euler(0f, 120f, 0f);
            Assert.That(
                HitReactions.TravelClip(turn * new Vector3(x, y, z), turn * Vector3.forward), Is.EqualTo(clip));
            if (clip != null)
            {
                Assert.That(SparringPartnerImport.LoadClips().Select(c => c.name), Has.Member(clip));
            }
        }

        [Test]
        public void KicksThrowHimAndPunchesDoNot()
        {
            Assert.That(HitReactions.Choose(StrikeKind.Punch), Is.EqualTo(HitReaction.Flinch));
            Assert.That(HitReactions.Choose(StrikeKind.Kick), Is.EqualTo(HitReaction.Launched));
        }
    }
}
