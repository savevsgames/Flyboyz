using System.IO;
using System.Linq;
using Flyboyz.Core;
using Flyboyz.Presentation.Characters.Editor;
using Flyboyz.Presentation.Combat;
using NUnit.Framework;
using UnityEngine;

namespace Flyboyz.Tests.EditMode
{
    public sealed class DefenseAnimatorTests
    {
        [TestCase(0f, "EvadeForward")]
        [TestCase(45f, "EvadeForward")]
        [TestCase(-45f, "EvadeForward")]
        [TestCase(90f, "EvadeRoll")]
        [TestCase(-90f, "EvadeRollLeft")]
        [TestCase(135f, "EvadeBackflip")]
        [TestCase(180f, "EvadeBackflip")]
        public void TheDodgeMatchesTheDirectionFromHisFacing(float turn, string clip)
        {
            Vector3 facing = Quaternion.Euler(0f, 30f, 0f) * Vector3.forward;
            Assert.That(
                DefenseAnimator.DodgeClip(Quaternion.Euler(0f, turn, 0f) * facing, facing), Is.EqualTo(clip));
        }

        [TestCase("Kid")]
        [TestCase("SparringPartner")]
        public void AttacksLandWhenTheWarningEnds(string character)
        {
            string json = File.ReadAllText(
                Path.Combine(Application.dataPath, $"../../Art/Characters/export/{character}.json"));
            Moves moves = JsonUtility.FromJson<Export>(json).moves;
            Assert.That(moves.AttackPunch.contact_times, Is.EqualTo(new[] { (float)AttackWindow.Windup }).Within(1e-4f));
            Assert.That(moves.AttackKick.contact_times, Is.EqualTo(new[] { (float)AttackWindow.Windup }).Within(1e-4f));
        }

        [Test]
        public void ThePartnerCarriesItsFightingClips()
        {
            Assert.That(
                new[] { "AttackPunch", "AttackKick", "Block", "BlockHit", "Parry", "Parried", "GuardBroken" },
                Is.SubsetOf(SparringPartnerImport.LoadClips().Select(clip => clip.name)));
        }

        [System.Serializable]
        private sealed class Export
        {
            public Moves moves = null;
        }

        [System.Serializable]
        private sealed class Moves
        {
            public Move AttackPunch = null;
            public Move AttackKick = null;
        }

        [System.Serializable]
        private sealed class Move
        {
            public float[] contact_times = null;
        }
    }
}
