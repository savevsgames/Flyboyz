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
            }

            targeting = source;
            if (source != null)
            {
                source.StrikeRequested += Play;
            }
        }

        private void Play(Targetable target, StrikeKind kind, int count)
        {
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
                animator.PlayMove(Variant(targeting.StrikeClip, count), facing);
            }
        }
    }
}
