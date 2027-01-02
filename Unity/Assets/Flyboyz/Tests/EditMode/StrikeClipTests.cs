using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Flyboyz.Core;
using Flyboyz.Presentation.Combat;
using NUnit.Framework;
using UnityEngine;

namespace Flyboyz.Tests.EditMode
{
    public sealed class StrikeClipTests
    {
        [TestCase(StrikeKind.Punch, 1, true, 0f, false, "StrikePunch")]
        [TestCase(StrikeKind.Punch, 2, true, 0f, false, "StrikePunchLeft")]
        [TestCase(StrikeKind.Kick, 3, true, 0f, false, "StrikeSide")]
        [TestCase(StrikeKind.Punch, 4, true, 0f, false, "StrikePunch")]
        [TestCase(StrikeKind.Punch, 2, false, 0f, false, "StrikeDashPunch")]
        [TestCase(StrikeKind.Kick, 3, false, 0f, false, "StrikeFlyingKick")]
        [TestCase(StrikeKind.Punch, 2, true, 70f, false, "StrikeUppercut")]
        [TestCase(StrikeKind.Kick, 3, true, 70f, false, "StrikeFlipKick")]
        [TestCase(StrikeKind.Punch, 2, true, -70f, false, "StrikeHammer")]
        [TestCase(StrikeKind.Kick, 3, true, -70f, false, "StrikeDiveStomp")]
        [TestCase(StrikeKind.Punch, 2, true, 0f, true, "StrikeGroundJab")]
        [TestCase(StrikeKind.Kick, 3, true, 0f, true, "StrikeGroundKick")]
        public void TheClipLandsWhenGameplayTimesTheHit(
            StrikeKind kind, int count, bool near, float elevation, bool groundStance, string clip)
        {
            var sequence = new StrikeSequence<string>();
            sequence.Start("target", kind, near, 0, elevation, groundStance);
            Assert.That(StrikeAnimator.Variant(sequence.Clip, count), Is.EqualTo(clip));

            foreach (double contact in Contacts(clip))
            {
                Assert.That(sequence.TakeContact(contact - 0.001), Is.Null, "hit before the blow lands");
                Assert.That(sequence.TakeContact(contact + 0.001), Is.EqualTo("target"), "hit after the blow lands");
            }

            Assert.That(sequence.TakeContact(9), Is.Null, "more hits than blows");
        }

        /// <summary>The times agreed on issue 18, which the heavy and aimed strike rules are built on.</summary>
        [TestCase("HeavyPunch", 0.20)]
        [TestCase("HeavyKick", 0.28)]
        [TestCase("StrikeHookLeft", 0.22)]
        [TestCase("StrikeHookRight", 0.22)]
        [TestCase("StrikeHighPunch", 0.18)]
        [TestCase("StrikeLowPunch", 0.18)]
        [TestCase("StrikeLowKick", 0.20)]
        public void HeavyAndAimedStrikesKeepTheAgreedContact(string clip, double contact)
        {
            Assert.That(Contacts(clip), Is.EqualTo(new[] { contact }).Within(1e-4));
        }

        [Test]
        public void EveryStyleRowLandsWithItsClip(
            [Values(StrikeZone.None, StrikeZone.High, StrikeZone.Middle, StrikeZone.Low)] StrikeZone zone,
            [Values] StrikeWeight weight, [Values(1, 2, 3)] int count)
        {
            StrikeRow row = StrikeStyle.Select(zone, weight, count);
            Assert.That(Contacts(row.Clip), Is.EqualTo(new[] { row.Contact }).Within(1e-4), row.Clip);
        }

        [Test]
        public void EveryWeaponAttackLandsWithItsRow(
            [Values(Weapon.Staff, Weapon.Pebble, Weapon.Reel, Weapon.Needle, Weapon.Nunchucks)] Weapon weapon)
        {
            WeaponRow row = WeaponRow.For(weapon);
            Assert.That(Contacts(row.LightClip), Is.EqualTo(new[] { row.Contact }).Within(1e-4), row.LightClip);
            Assert.That(Contacts(row.HeavyClip), Is.EqualTo(new[] { row.HeavyContact }).Within(1e-4), row.HeavyClip);
            if (row.AlternateClip != null)
            {
                double[] blows = new[] { row.AlternateContact, row.Second, row.Third }.Where(time => time > 0).ToArray();
                Assert.That(Contacts(row.AlternateClip), Is.EqualTo(blows).Within(1e-4), row.AlternateClip);
            }
        }

        private static double[] Contacts(string clip)
        {
            string json = File.ReadAllText(
                Path.Combine(Application.dataPath, "..", "..", "Art", "Characters", "export", "Kid.json"));
            string moves = json.Substring(json.IndexOf("\"moves\"", StringComparison.Ordinal));
            Match times = Regex.Match(
                moves, "\"" + clip + "\":\\s*\\{.*?\"contact_times\":\\s*\\[([^\\]]*)\\]", RegexOptions.Singleline);
            Assert.That(times.Success, Is.True, clip);
            return times.Groups[1].Value.Split(',')
                .Select(time => double.Parse(time, CultureInfo.InvariantCulture)).ToArray();
        }
    }
}
