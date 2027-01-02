using Flyboyz.Core;
using Flyboyz.Presentation.Flight;
using Flyboyz.Runtime;
using UnityEngine;

namespace Flyboyz.Presentation.Combat
{
    /// <summary>
    /// Plays the clip for each strike TargetLock starts, facing the target. Only the picture changes: which strike,
    /// its timing, travel, hits and damage belong to gameplay.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(FlightAnimator), typeof(FlightInputDriver))]
    public sealed class StrikeAnimator : MonoBehaviour
    {
        private FlightAnimator animator;
        private FlightInputDriver driver;
        private TargetLock targeting;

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

        private void OnDisable() => Listen(null);

        private void Update()
        {
            // The driver finds its TargetLock when it is enabled, which can be after this component.
            if (driver.Targeting != targeting)
            {
                Listen(driver.Targeting);
            }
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
            if (target != null)
            {
                animator.PlayMove(Variant(targeting.StrikeClip, count), target.Aim.position - transform.position);
            }
        }
    }
}
