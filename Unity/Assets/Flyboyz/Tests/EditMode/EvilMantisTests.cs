using System.Linq;
using Flyboyz.Core;
using Flyboyz.Presentation.Characters.Editor;
using Flyboyz.Presentation.Combat;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Flyboyz.Tests.EditMode
{
    public sealed class EvilMantisTests
    {
        [Test]
        public void ThePrefabIsOnlyALook()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(EvilMantisImport.PrefabPath);
            Assert.That(prefab, Is.Not.Null, "Run Flyboyz > Import Evil Mantis first");
            Assert.That(Resources.Load<GameObject>("EvilMantis"), Is.EqualTo(prefab));
            Assert.That(prefab.GetComponent<MantisAnimator>().RightEye.name, Is.EqualTo("Eye_R"));
            Assert.That(prefab.GetComponentsInChildren<Collider>(true), Is.Empty);
            Assert.That(prefab.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials), Has.None.Null);
            GameObject mantis = Object.Instantiate(prefab);
            Renderer[] parts = mantis.GetComponentsInChildren<Renderer>(true);
            float right = parts.First(part => part.name == "Eye_R").bounds.center.x;
            float left = parts.First(part => part.name == "Eye_L").bounds.center.x;
            Object.DestroyImmediate(mantis);
            Assert.That(right, Is.GreaterThan(left), "the fight darkens the eye on his own right");
        }

        [TestCase(MantisBeat.Windup, MantisPhase.Patience, MantisDuel.Swing)]
        [TestCase(MantisBeat.Windup, MantisPhase.Reach, MantisDuel.Swing)]
        [TestCase(MantisBeat.Windup, MantisPhase.Redirect, MantisDuel.Swing)]
        [TestCase(MantisBeat.Opening, MantisPhase.Patience, 1.15)]
        [TestCase(MantisBeat.Opening, MantisPhase.Reach, MantisDuel.Gap)]
        [TestCase(MantisBeat.Opening, MantisPhase.Redirect, MantisDuel.Finish)]
        [TestCase(MantisBeat.Counter, MantisPhase.Patience, .85)]
        [TestCase(MantisBeat.Rest, MantisPhase.Redirect, .7)]
        [TestCase(MantisBeat.Moving, MantisPhase.Retreat, 1.25)]
        public void AClipLastsAsLongAsItsBeat(MantisBeat beat, MantisPhase phase, double seconds)
        {
            AnimationClip clip = EvilMantisImport.LoadClips().Single(c => c.name == MantisAnimator.ClipFor(beat, phase));
            Assert.That(clip.length, Is.EqualTo((float)seconds).Within(1f / 60f));
            Assert.That(clip.isLooping, Is.False);
        }

        [TestCase("Hover")]
        [TestCase("FallBack")]
        [TestCase("Stand")]
        public void Loops(string name) => Assert.That(EvilMantisImport.LoadClips().Single(c => c.name == name).isLooping, Is.True);
    }
}
