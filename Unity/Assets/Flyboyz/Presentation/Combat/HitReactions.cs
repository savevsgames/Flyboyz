using System.Collections.Generic;
using Flyboyz.Core;
using Flyboyz.Runtime;
using UnityEngine;

namespace Flyboyz.Presentation.Combat
{
    public enum HitReaction
    {
        Flinch,
        Launched,
        Dazed
    }

    /// <summary>
    /// Shows how an opponent takes a hit, and turns it to face the player. Only the picture changes: health, knockouts
    /// and real travel belong to gameplay, which can call React for a state of its own.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Targetable))]
    public sealed class HitReactions : MonoBehaviour
    {
        private const int World = 1 << 6;
        private const float HitFadeSeconds = 0.05f;
        private const float IdleFadeSeconds = 0.2f;

        [SerializeField, Tooltip("Holds the character. Only this turns and slides, never the root.")]
        private Transform visual;

        [SerializeField, Tooltip("Boots below the root when standing.")] private float soles = 0.7f;
        [SerializeField, Tooltip("How far a launch carries the picture. He drifts back afterwards.")]
        private float slide = 0.8f;

        [SerializeField, Tooltip("Seconds to close most of a turn.")] private float turnTime = 0.15f;
        [SerializeField, Tooltip("Who to face. Left empty, he finds the player.")] private Transform opponent;

        // One clip after another. The last one fades back to the guard.
        private static readonly Dictionary<HitReaction, string[]> Clips = new Dictionary<HitReaction, string[]>
        {
            { HitReaction.Flinch, new[] { "Hurt" } },
            { HitReaction.Launched, new[] { "Knockback", "KnockbackImpact", "Stunned" } },
            { HitReaction.Dazed, new[] { "Stunned" } }
        };

        private readonly Dictionary<string, float> clipLengths = new Dictionary<string, float>();
        private Targetable target;
        private Animator animator;
        private string[] playing;
        private int step;
        private float stepLeft;
        private Vector3 offset, offsetGoal;

        /// <summary>The clip playing or fading in.</summary>
        public string Clip { get; private set; }

        /// <summary>True until he is back on guard.</summary>
        public bool IsReacting => playing != null;

        /// <summary>The one place that decides what a hit looks like.</summary>
        public static HitReaction Choose(StrikeKind kind) =>
            kind == StrikeKind.Kick ? HitReaction.Launched : HitReaction.Flinch;

        /// <summary>Starts a reaction from its beginning, cutting into the current one.</summary>
        public void React(HitReaction reaction)
        {
            if (!isActiveAndEnabled)
            {
                return;
            }

            playing = Clips[reaction];
            step = 0;
            if (reaction == HitReaction.Launched)
            {
                offsetGoal = -Facing() * slide;
            }

            Play(playing[0], HitFadeSeconds);
            stepLeft = clipLengths[playing[0]];
        }

        private void Awake()
        {
            target = GetComponent<Targetable>();
            animator = visual.GetComponentInChildren<Animator>();
            foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
            {
                clipLengths[clip.name] = clip.length;
            }
        }

        private void OnEnable()
        {
            target.Hit += TakeHit;
            playing = null;
            offset = offsetGoal = Vector3.zero;
            visual.localPosition = Vector3.zero;
            Clip = IdleClip();
            animator.Play(Clip, 0, Random.value); // so a group does not move as one
        }

        private void OnDisable() => target.Hit -= TakeHit;

        private void TakeHit(StrikeKind kind) => React(Choose(kind));

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            if (playing != null && (stepLeft -= deltaTime) <= 0f)
            {
                if (++step < playing.Length)
                {
                    Play(playing[step], HitFadeSeconds);
                    stepLeft = clipLengths[playing[step]];
                }
                else
                {
                    playing = null;
                    offsetGoal = Vector3.zero;
                }
            }

            if (playing == null && Clip != IdleClip())
            {
                Play(IdleClip(), IdleFadeSeconds);
            }

            // Quick to be thrown, slow to come back.
            offset = Vector3.Lerp(offset, offsetGoal, Blend(playing != null ? 0.12f : 0.4f, deltaTime));
            visual.position = transform.position + offset;
            if (Clip != "Knockback" && Clip != "KnockbackImpact")
            {
                visual.rotation = Quaternion.Slerp(
                    visual.rotation, Quaternion.LookRotation(Facing()), Blend(turnTime, deltaTime));
            }
        }

        private void Play(string clip, float fade)
        {
            Clip = clip;
            animator.CrossFadeInFixedTime(clip, fade, 0, 0f);
        }

        private string IdleClip() =>
            Physics.Raycast(transform.position, Vector3.down, soles + 0.1f, World, QueryTriggerInteraction.Ignore)
                ? "GroundGuard"
                : "Hover";

        /// <summary>Level direction to the opponent, or where he already looks when there is none or it is overhead.</summary>
        private Vector3 Facing()
        {
            if (opponent == null)
            {
                var player = FindAnyObjectByType<FlightController>();
                opponent = player != null ? player.transform : null;
            }

            Vector3 toward = opponent != null ? opponent.position - visual.position : Vector3.zero;
            toward.y = 0f;
            return toward.sqrMagnitude > 0.01f ? toward.normalized : visual.forward;
        }

        private static float Blend(float time, float deltaTime) => 1f - Mathf.Exp(-deltaTime / Mathf.Max(time, 1e-3f));
    }
}
