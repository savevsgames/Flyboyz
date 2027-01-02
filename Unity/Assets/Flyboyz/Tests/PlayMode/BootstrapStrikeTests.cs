using System.Collections;
using Flyboyz.Runtime;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Flyboyz.Tests.PlayMode
{
    /// <summary>Left click to strike clips. Same fixture and devices as the rest of the class.</summary>
    public sealed partial class BootstrapFlightTests
    {
        [UnityTest, Timeout(60000)]
        public IEnumerator ClicksChainPunchPunchKickTowardTheTarget()
        {
            yield return StartAt(12f, 0f);
            Targetable creature = Creature(flight.transform.position + new Vector3(0.6f, 0f, 1.2f));
            yield return null;
            yield return Click();
            yield return Hold(0.1f);
            Assert.That(flightAnimator.Clip, Is.EqualTo("StrikePunch"));
            yield return Click(); // Early, so it waits for the first blow.
            Assert.That(flightAnimator.Clip, Is.EqualTo("StrikePunch"));
            yield return Hold(0.25f);
            Assert.That(flightAnimator.Clip, Is.EqualTo("StrikePunchLeft"));
            yield return Hold(0.25f);
            yield return Click();
            yield return Hold(0.15f);
            Assert.That(flightAnimator.Clip, Is.EqualTo("StrikeSide"));
            AssertFacing(Mathf.Atan2(0.6f, 1.2f) * Mathf.Rad2Deg);
            Capture("StrikeChain");
            yield return Hold(1f);
            Assert.That(flightAnimator.IsMoving, Is.False);
        }

        /// <summary>Saves a picture of each move at its key moment, to look at.</summary>
        [UnityTest, Timeout(60000)]
        public IEnumerator NewMovesPlay(
            [Values("StrikePunchLeft", "StrikeLaunchKick", "GrabReach", "ThrowAhead", "ThrowBack", "ThrowLeft",
                "ThrowRight", "Grabbed", "EvadeRollLeft", "EvadeBackflip", "EvadeForward", "Block", "BlockHit",
                "Parry", "Parried", "AttackPunch", "AttackKick", "HeavyHold",
                "HeavyPunch", "HeavyKick", "GuardBroken", "StrikeHookLeft", "StrikeHookRight", "StrikeHighPunch",
                "StrikeLowPunch", "StrikeLowKick",
                "NeedleGuard", "NeedleSlash", "NeedleThrust", "NeedleCharge", "NeedleCleave",
                "NunchuckGuard", "NunchuckWhip", "NunchuckFlurry", "NunchuckCharge", "NunchuckSmash",
                "StaffGuard", "StaffSweep", "StaffJab", "StaffCharge", "StaffSlam",
                "PebbleGuard", "PebbleThrow", "PebbleCharge", "PebbleSlam", "ReelGuard",
                "ReelFire", "ReelPull", "ReelTow", "ReelPayOut", "ReelHook",
                "HeavyHoldKick", "HeavyMiss", "HeavyKickMiss", "NeedleMiss", "NunchuckMiss", "StaffMiss", "PebbleMiss")]
            string clip)
        {
            yield return StartAt(12f, 0f);
            Assert.That(flightAnimator.PlayMove(clip, new Vector3(1f, 0f, 1f)), Is.True);
            yield return Hold(0.25f);
            AssertPlaying(clip);
            Capture("Move" + clip);
        }
    }
}
