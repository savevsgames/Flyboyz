using Flyboyz.Runtime;
using UnityEngine;

namespace Flyboyz.Presentation.Combat
{
    /// <summary>
    /// The build-up of a heavy attack: how far it is, for the speed lines that SpeedEffectDriver draws around him, and a
    /// tremble that grows with it. StrikeAnimator adds it. Only the picture changes.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-10)] // moves the chest before WeaponAnimator follows the hand
    [RequireComponent(typeof(StrikeAnimator))]
    public sealed class ChargeEffect : MonoBehaviour
    {
        private const float FlashSeconds = 0.3f;
        private const float TrembleDegrees = 2.2f;
        private const float TrembleSpeed = 95f; // about 15 shakes per second

        private StrikeAnimator strikes;
        private Transform chest;
        private float readyFor;
        private TargetLock targeting;

        /// <summary>From 0 to 1, where a release lands the blow. 0 when he is not charging.</summary>
        public float Progress { get; private set; }

        /// <summary>1 when the charge becomes ready, fading out after that.</summary>
        public float Flash { get; private set; }

        /// <summary>From him to the target, which is where the lines point.</summary>
        public Vector3 Direction { get; private set; } = Vector3.forward;

        private void Awake() => strikes = GetComponent<StrikeAnimator>();

        private void OnDisable() => Clear();

        private void Clear() => Progress = Flash = readyFor = 0f;

        private void Update()
        {
            if (targeting == null && !TryGetComponent(out targeting))
            {
                return;
            }

            if (!strikes.IsCharging || strikes.Target == null)
            {
                Clear();
                return;
            }

            Progress = targeting.ChargeProgress;
            Vector3 way = strikes.Target.Aim.position - transform.position;
            Direction = way.sqrMagnitude > 1e-4f ? way.normalized : Direction;
            if (Progress >= 1f)
            {
                Flash = Mathf.Clamp01(1f - readyFor / FlashSeconds);
                readyFor += Time.deltaTime;
            }
        }

        private void LateUpdate()
        {
            if (Progress <= 0f || (chest == null && !FindChest()))
            {
                return;
            }

            // The animator sets the chest again every frame, so this never adds up.
            float size = TrembleDegrees * Progress * Progress;
            chest.localRotation *= Quaternion.Euler(
                Mathf.Sin(Time.time * TrembleSpeed) * size, 0f, Mathf.Sin(Time.time * TrembleSpeed * 1.37f) * size);
        }

        private bool FindChest()
        {
            var character = GetComponentInChildren<Animator>();
            if (character != null)
            {
                foreach (Transform part in character.GetComponentsInChildren<Transform>())
                {
                    if (part.name == "Chest")
                    {
                        chest = part;
                    }
                }
            }

            return chest != null;
        }
    }
}
