using Flyboyz.Runtime;
using UnityEngine;

namespace Flyboyz.Presentation.Flight
{
    /// <summary>Turns Visual to face the flight path and plays the clip that matches the speed.</summary>
    [DisallowMultipleComponent]
    public sealed class FlightAnimator : MonoBehaviour
    {
        [SerializeField] private FlightController flight;
        [SerializeField, Tooltip("Holds the character prefab. Only this turns, never the player root.")]
        private Transform visual;

        [SerializeField, Tooltip("Seconds to close most of a turn.")] private float turnTime = 0.1f;
        [SerializeField, Tooltip("Slower than this horizontally, he keeps facing the same way.")]
        private float minTurnSpeed = 1f;

        [SerializeField] private float fadeSeconds = 0.15f;

        private readonly FlightClipSelector selector = new FlightClipSelector();
        private Animator animator;
        private GameObject wingBlur;
        private float startYaw, yaw, turnRate;

        /// <summary>The clip playing or fading in.</summary>
        public string Clip => selector.Clip;

        private void OnEnable()
        {
            // Found by name, so a new character import needs no rewiring.
            animator = visual.GetComponentInChildren<Animator>();
            Transform blur = animator != null ? animator.transform.Find("WingBlur") : null;
            if (blur == null)
            {
                Debug.LogError("Visual needs a character with an Animator and a WingBlur child.", this);
                enabled = false;
                return;
            }

            wingBlur = blur.gameObject;
            startYaw = visual.eulerAngles.y;
            flight.PoseReset += ResetPose;
            ResetPose();
        }

        private void OnDisable()
        {
            flight.PoseReset -= ResetPose;
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            if (deltaTime <= 0f)
            {
                return;
            }

            Vector3 velocity = flight.Velocity;
            float horizontal = new Vector2(velocity.x, velocity.z).magnitude;
            Turn(velocity, horizontal, deltaTime);

            string before = selector.Clip;
            string clip = selector.Step(horizontal, velocity.y, turnRate, deltaTime);
            if (clip != before)
            {
                animator.CrossFadeInFixedTime(clip, fadeSeconds);
                wingBlur.SetActive(clip == FlightClipSelector.Boost);
            }
        }

        private void Turn(Vector3 velocity, float horizontal, float deltaTime)
        {
            float blend = 1f - Mathf.Exp(-deltaTime / Mathf.Max(turnTime, 1e-3f));
            float step = 0f;
            if (horizontal > minTurnSpeed)
            {
                float target = Mathf.Atan2(velocity.x, velocity.z) * Mathf.Rad2Deg;
                step = Mathf.DeltaAngle(yaw, target) * blend;
                yaw = Mathf.Repeat(yaw + step, 360f);
                visual.rotation = Quaternion.Euler(0f, yaw, 0f);
            }

            turnRate = Mathf.Lerp(turnRate, step / deltaTime, blend);
        }

        private void ResetPose()
        {
            yaw = startYaw;
            turnRate = 0f;
            visual.rotation = Quaternion.Euler(0f, yaw, 0f);
            selector.Reset();
            animator.Play(selector.Clip, 0, 0f);
            wingBlur.SetActive(false);
        }
    }
}
