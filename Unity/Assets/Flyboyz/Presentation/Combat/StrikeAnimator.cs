using Flyboyz.Core;
using Flyboyz.Presentation.Flight;
using Flyboyz.Runtime;
using UnityEngine;

namespace Flyboyz.Presentation.Combat
{
    /// <summary>
    /// Plays the clip for each strike TargetLock starts, facing the target, and holds the charge of a heavy one. Only
    /// the picture changes: which strike, its timing, travel, hits and damage belong to gameplay.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(FlightAnimator), typeof(FlightInputDriver))]
    public sealed class StrikeAnimator : MonoBehaviour
    {
        private const string Charge = "HeavyHold";

        private FlightAnimator animator;
        private FlightInputDriver driver;
        private TargetLock targeting;
        private Targetable charging;
        private string loop;

        private void StopLine()
        {
            if (loop != null) animator.EndMove(loop);
            loop = null;
        }

        private void ShowLine()
        {
            var line = targeting ? targeting.ActiveLine : null;
            if (!line || !line.Snared || (animator.Held != null && animator.Held != loop))
            {
                StopLine();
                return;
            }
            if (loop == null && animator.IsMoving) return;
            Vector3 facing = line.Snared.Aim.position - transform.position;
            string next = line.PilotLoop;
            if (animator.HoldMove(next, facing)) loop = next;
            else if (animator.HoldMove("GrabHold", facing)) loop = "GrabHold";
        }

        private void Hook(Vector3 facing)
        {
            StopLine();
            if (!animator.PlayMove("ReelHook", facing)) animator.PlayMove("GrabReach", facing);
        }

        private static string Fallback(string clip) => clip switch
        {
            "ReelFire" => "GrabReach",
            "NeedleCleave" or "NunchuckSmash" => "HeavyPunch",
            "NeedleThrust" => "StrikePunchLeft",
            "NeedleSlash" or "NunchuckWhip" or "NunchuckFlurry" => "StrikePunch",
            _ => null
        };

        /// <summary>
        /// The same strike with the other arm for the second punch of a chain. A clip swapped in here must land its
        /// blow at the same time, because gameplay has already timed the hit.
        /// </summary>
        public static string Variant(string clip, int count) =>
            clip == "StrikePunch" && count % 3 == 2 ? "StrikePunchLeft" : clip;

        private void Awake()
        {
            animator = GetComponent<FlightAnimator>();
            driver = GetComponent<FlightInputDriver>();
        }

        private void OnDisable()
        {
            StopLine();
            Listen(null);
            StopCharge();
        }

        private void Update()
        {
            // The driver finds its TargetLock when it is enabled, which can be after this component.
            if (driver.Targeting != targeting)
            {
                Listen(driver.Targeting);
            }

            if (ReferenceEquals(charging, null))
            {
                ShowLine();
                return;
            }

            // A dodge or a lost target ends a charge without an event. Being hit does not end it.
            if (targeting == null || targeting.StrikeClip != Charge || charging == null)
            {
                StopCharge();
            }
            else if (animator.Held == null || animator.Held == Charge) // a raised guard shows over the charge
            {
                animator.HoldMove(Charge, charging.Aim.position - transform.position);
            }
        }

        private void StopCharge()
        {
            charging = null;
            animator.EndMove(Charge);
        }

        private void Listen(TargetLock source)
        {
            if (!ReferenceEquals(targeting, null))
            {
                targeting.StrikeRequested -= Play;
                targeting.ReelHooked -= Hook;
            }

            targeting = source;
            if (source != null)
            {
                source.StrikeRequested += Play;
                source.ReelHooked += Hook;
            }
        }

        private void Play(Targetable target, StrikeKind kind, int count)
        {
            StopLine();
            StopCharge(); // the release, or a new strike
            if (target == null)
            {
                return;
            }

            Vector3 facing = target.Aim.position - transform.position;
            if (targeting.StrikeClip == Charge)
            {
                charging = target;
                animator.HoldMove(Charge, facing);
            }
            else
            {
                string clip = Variant(targeting.StrikeClip, count);
                if (!animator.PlayMove(clip, facing)) animator.PlayMove(Fallback(clip), facing);
            }
        }
    }
}
