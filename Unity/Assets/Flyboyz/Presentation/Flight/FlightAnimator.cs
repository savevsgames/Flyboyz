using System.Collections.Generic;
using Flyboyz.Runtime;
using UnityEngine;

namespace Flyboyz.Presentation.Flight
{
    /// <summary>
    /// Turns and tilts Visual along the flight path and plays the clip that matches the movement. In the near-ground
    /// stance he faces the view instead, so he can back away and sidestep. PlayMove puts a strike or other move on top.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FlightAnimator : MonoBehaviour
    {
        [SerializeField] private FlightController flight;
        [SerializeField, Tooltip("Holds the character prefab. Only this turns, never the player root.")]
        private Transform visual;

        [SerializeField, Tooltip("Seconds to close most of a turn.")] private float turnTime = 0.05f;
        [SerializeField, Tooltip("Slower than this horizontally, he keeps facing the same way.")]
        private float minTurnSpeed = 1f;

        [SerializeField, Tooltip("Seconds to close most of a change in tilt.")] private float tiltTime = 0.06f;
        [SerializeField, Range(0f, 1f), Tooltip("How much of the climb or dive angle he tilts. 0 keeps him upright.")]
        private float tiltAmount = 1f;
        [SerializeField, Tooltip("Share of a climb he tilts at normal speed, where his pose already leans head-up.")]
        private float cruiseClimbTilt = 0.6f;
        [SerializeField, Tooltip("The same for a dive, which has to overcome that lean.")]
        private float cruiseDiveTilt = 1.25f;

        [SerializeField] private float fadeSeconds = 0.1f;
        [SerializeField, Min(0f), Tooltip("Units flown before a stop plays the full air brake. 30 is 1.5 s of cruise.")]
        private float fullStopDistance = 30f;

        [SerializeField, Tooltip("Fade into Hover after a shorter flight.")] private float settleSeconds = 0.18f;

        private const float StepFadeSeconds = 0.07f; // into steps and moves, from the character notes
        private const float HoldFadeSeconds = 0.1f;
        private const float FloorTurnSpeed = 0.25f;
        private const float WalkBlendSeconds = 0.05f;
        private const float TurnRateSeconds = 0.12f;

        private readonly FlightClipSelector selector = new FlightClipSelector();
        private readonly Dictionary<string, float> clipLengths = new Dictionary<string, float>();
        private TargetLock targeting;
        private Animator animator;
        private GameObject wingBlur;
        private Transform view;
        private float startYaw, yaw, turnRate, tilt, walkSpeed;
        private string move, held;
        private float moveLeft, moveYaw, heldYaw;

        public bool InStance => selector.InStance;

        /// <summary>The clip playing or fading in.</summary>
        public string Clip => move ?? selector.Clip;

        /// <summary>Level direction he faces.</summary>
        public Vector3 Facing => Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;

        /// <summary>The clip HoldMove keeps, also while a PlayMove runs over it. Null when there is none.</summary>
        public string Held => held;

        /// <summary>True while a clip from PlayMove or HoldMove runs.</summary>
        public bool IsMoving => move != null;

        /// <summary>
        /// Plays one clip once from its start, turning him toward facing, then returns to the clip that fits his
        /// movement. Calling it again cuts into the running move, even with the same clip. Only the picture changes:
        /// travel, hits and damage belong to gameplay. Returns false when he has no such clip.
        /// </summary>
        /// <param name="facing">World direction. Height is ignored, and straight up or down keeps his heading.</param>
        public bool PlayMove(string clip, Vector3 facing)
        {
            if (!isActiveAndEnabled || clip == null || !clipLengths.TryGetValue(clip, out float length))
            {
                return false;
            }

            StartMove(clip, length, MoveHeading(facing), StepFadeSeconds);
            return true;
        }

        /// <summary>
        /// Plays a looping clip until EndMove. PlayMove can run a clip over it, and then he comes back to it. Call it
        /// again with the same clip to turn him: that does not restart it. Returns false when he has no such clip.
        /// </summary>
        /// <param name="facing">World direction, as in PlayMove.</param>
        /// <param name="fade">Seconds to move into the pose.</param>
        public bool HoldMove(string clip, Vector3 facing, float fade = HoldFadeSeconds)
        {
            if (!isActiveAndEnabled || clip == null || !clipLengths.ContainsKey(clip))
            {
                return false;
            }

            heldYaw = MoveHeading(facing);
            if (held != clip)
            {
                held = clip;
                StartMove(clip, float.PositiveInfinity, heldYaw, fade);
            }
            else if (move == clip)
            {
                moveYaw = heldYaw;
            }

            return true;
        }

        /// <summary>Lets go of the clip from HoldMove. A clip from PlayMove still runs to its end.</summary>
        /// <param name="clip">Let go only if this is the held clip. Null lets go of any.</param>
        public void EndMove(string clip = null)
        {
            if (clip != null && held != clip)
            {
                return;
            }

            if (held != null && move == held)
            {
                moveLeft = 0f;
            }

            held = null;
        }

        private float MoveHeading(Vector3 facing)
        {
            facing.y = 0f;
            return facing.sqrMagnitude > 1e-4f ? Heading(facing) : yaw;
        }

        private void StartMove(string clip, float seconds, float heading, float fade)
        {
            move = clip;
            moveLeft = seconds;
            moveYaw = heading;
            animator.speed = 1f;
            animator.CrossFadeInFixedTime(clip, fade, 0, 0f);
            wingBlur.SetActive(false);
        }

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

            foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
            {
                clipLengths[clip.name] = clip.length;
            }

            view = Camera.main != null ? Camera.main.transform : null;
            wingBlur = blur.gameObject;
            startYaw = visual.eulerAngles.y;
            flight.PoseReset += ResetPose;
            ResetPose();
        }

        private void OnDisable()
        {
            flight.PoseReset -= ResetPose;
            if (animator != null)
            {
                animator.speed = 1f;
            }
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
            selector.FullStopDistance = fullStopDistance; // live, so it can be tuned while playing
            string clip = selector.Step(
                new FlightMotion
                {
                    Horizontal = horizontal, Vertical = velocity.y, TurnRate = turnRate,
                    Bearing = Mathf.DeltaAngle(yaw, Heading(velocity)),
                    Grounded = flight.IsGrounded, LowHover = flight.IsLowHover, GroundDistance = flight.GroundDistance
                },
                deltaTime);

            // The selector keeps following the movement under a move, so he returns to the right clip.
            bool returns = false;
            if (move != null)
            {
                moveLeft -= deltaTime;
                if (moveLeft <= 0f && held != null)
                {
                    StartMove(held, float.PositiveInfinity, heldYaw, HoldFadeSeconds);
                }

                if (moveLeft > 0f)
                {
                    walkSpeed = horizontal;
                    Tilt(velocity, horizontal, deltaTime);
                    return;
                }

                move = null;
                returns = true;
            }

            if (clip != before || returns)
            {
                bool steps = clip == FlightClipSelector.WalkTakeOff || clip == FlightClipSelector.WalkLanding;
                bool settles = clip == FlightClipSelector.Hover && !returns && before != FlightClipSelector.BrakeToHover;
                float fade = steps ? StepFadeSeconds : settles ? settleSeconds : fadeSeconds;
                animator.CrossFadeInFixedTime(clip, fade, 0, selector.StartTime);
                wingBlur.SetActive(clip == FlightClipSelector.Boost);
            }

            Tilt(velocity, horizontal, deltaTime);

            // Boots stay put on the floor when the clip runs at the speed he really moves.
            walkSpeed = before == FlightClipSelector.Walk
                ? Mathf.Lerp(walkSpeed, horizontal, 1f - Mathf.Exp(-deltaTime / WalkBlendSeconds))
                : horizontal;
            animator.speed = clip == FlightClipSelector.Walk
                ? Mathf.Clamp(walkSpeed / FlightClipSelector.WalkSpeed, 0.2f, 1.7f)
                : 1f;
        }

        private void Turn(Vector3 velocity, float horizontal, float deltaTime)
        {
            float blend = 1f - Mathf.Exp(-deltaTime / Mathf.Max(turnTime, 1e-3f));
            float step = 0f;
            bool stance = selector.InStance && view != null;
            if (move != null)
            {
                yaw = Mathf.Repeat(yaw + Mathf.DeltaAngle(yaw, moveYaw) * blend, 360f);
            }
            else if (stance || horizontal > (flight.IsGrounded ? FloorTurnSpeed : minTurnSpeed))
            {
                float target = stance ? view.eulerAngles.y : Heading(velocity);
                step = Mathf.DeltaAngle(yaw, target) * blend;
                yaw = Mathf.Repeat(yaw + step, 360f);
            }
            else if (TryGetTarget(out Vector3 toTarget))
            {
                // Hovering or standing still, he keeps his eyes on the locked target. No step, so he does not bank.
                yaw = Mathf.Repeat(yaw + Mathf.DeltaAngle(yaw, Heading(toTarget)) * blend, 360f);
            }

            // Smoothed on its own, so a quick body does not make the banking flicker with uneven mouse movement.
            turnRate = Mathf.Lerp(turnRate, step / deltaTime, 1f - Mathf.Exp(-deltaTime / TurnRateSeconds));
        }

        private bool TryGetTarget(out Vector3 toTarget)
        {
            toTarget = Vector3.zero;
            if (targeting == null)
            {
                targeting = flight.GetComponent<TargetLock>(); // FlightInputDriver adds it at run time.
            }

            if (targeting == null || targeting.Current == null)
            {
                return false;
            }

            toTarget = targeting.Current.Aim.position - flight.transform.position;
            return new Vector2(toTarget.x, toTarget.z).sqrMagnitude > 0.25f; // right above or below has no heading
        }

        private void Tilt(Vector3 velocity, float horizontal, float deltaTime)
        {
            float target = move == null && selector.FollowsPath
                ? Mathf.Atan2(velocity.y, horizontal) * Mathf.Rad2Deg * tiltAmount
                : 0f;
            if (selector.Clip != FlightClipSelector.Boost)
            {
                target *= target > 0f ? cruiseClimbTilt : cruiseDiveTilt;
            }

            tilt = Mathf.Lerp(tilt, target, 1f - Mathf.Exp(-deltaTime / Mathf.Max(tiltTime, 1e-3f)));
            visual.rotation = Quaternion.Euler(-tilt, yaw, 0f);
        }

        private static float Heading(Vector3 velocity) => Mathf.Atan2(velocity.x, velocity.z) * Mathf.Rad2Deg;

        private void ResetPose()
        {
            yaw = startYaw;
            turnRate = tilt = 0f;
            move = held = null;
            visual.rotation = Quaternion.Euler(0f, yaw, 0f);
            selector.Reset();
            animator.speed = 1f;
            animator.Play(selector.Clip, 0, 0f);
            wingBlur.SetActive(false);
        }
    }
}
