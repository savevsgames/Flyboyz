using System.Collections;
using Flyboyz.Presentation.Flight;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Flyboyz.Tests.PlayMode
{
    /// <summary>Strikes and other moves over the movement clips. Same fixture and devices as the rest of the class.</summary>
    public sealed partial class BootstrapFlightTests
    {
        private const string Move = "StrikeFlyingKick"; // 0.78 s

        [UnityTest, Timeout(60000)]
        public IEnumerator AMoveTurnsHimAndReturnsToTheMovementClip()
        {
            yield return StartAt(12f, 0f);
            yield return Hold(0.5f, Key.W);
            Assert.That(flightAnimator.PlayMove(Move, Vector3.right), Is.True);
            yield return Hold(0.5f, Key.W);
            AssertPlaying(Move);
            AssertFacing(90f);
            Assert.That(flight.Velocity.z, Is.EqualTo(20f).Within(0.05f), "a move must not change his flight");
            Capture("MoveKick");

            yield return Hold(0.8f, Key.W);
            Assert.That(flightAnimator.IsMoving, Is.False);
            AssertPlaying(FlightClipSelector.FlyForward);
            AssertFacing(0f);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator TheSameMoveRestartsAndARespawnCancelsIt()
        {
            yield return StartAt(12f, 0f);
            flightAnimator.PlayMove(Move, Vector3.forward);
            yield return Hold(0.5f);
            flightAnimator.PlayMove(Move, Vector3.forward);
            yield return Hold(0.5f);
            AssertPlaying(Move);
            AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
            Assert.That(state.normalizedTime * state.length, Is.EqualTo(0.5f).Within(0.06f), "should start over");

            flight.RequestSpawn(Spawn);
            yield return Hold(0.1f);
            AssertPlaying(FlightClipSelector.Hover);
            Assert.That(flightAnimator.PlayMove("NoSuchClip", Vector3.forward), Is.False);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator HoveringHeTurnsToTheLockedTarget()
        {
            yield return StartAt(12f, 0f);
            yield return LockWithTab(Creature(flight.transform.position + new Vector3(8f, 3f, -8f)));
            yield return Hold(0.3f);
            AssertFacing(135f);
            AssertPlaying(FlightClipSelector.Hover);
            Capture("LockFacing");
        }
    }
}
