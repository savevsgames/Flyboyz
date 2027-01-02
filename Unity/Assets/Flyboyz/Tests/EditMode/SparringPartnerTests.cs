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
                new[] { "GroundGuard", "Hover", "Hurt", "Knockback", "KnockbackImpact", "Stunned" }, Is.SubsetOf(clips));
            Assert.That(clips, Has.Length.LessThan(KidImport.LoadClips().Length));
        }

        [Test]
        public void KicksThrowHimAndPunchesDoNot()
        {
            Assert.That(HitReactions.Choose(StrikeKind.Punch), Is.EqualTo(HitReaction.Flinch));
            Assert.That(HitReactions.Choose(StrikeKind.Kick), Is.EqualTo(HitReaction.Launched));
        }
    }
}
