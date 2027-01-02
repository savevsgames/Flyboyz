using System;
using Flyboyz.Core;
using Flyboyz.Runtime;
using UnityEngine;

namespace Flyboyz.Presentation.Combat
{
    /// <summary>
    /// Plays Evil Mantis's clips from the beats of MantisDuel. Only the picture changes: the fight owns its timing, reach
    /// and hits. His blades reach 4 or 9 units in the rules, so he darts at the player as a swing lands and springs back.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(50)] // after the fight has moved on, so the blow shows in the frame it counts
    public sealed class MantisAnimator : MonoBehaviour, IMantisBody
    {
        private const float FadeSeconds = 0.06f;      // beats follow on from each other's last pose
        private const float LoopFadeSeconds = 0.2f;
        private const float SpringSeconds = 0.09f;
        private const float BladeReach = 1.9f;        // from his chest to the hook, from EvilMantis.json
        private const float KickReach = 1.05f;
        private const float KickShare = 0.35f;        // of the counter, until his leg is back

        [SerializeField, Tooltip("Holds the character. Only this darts forward, never the target.")]
        private Transform visual;
        [SerializeField] private Renderer rightEye;

        private MantisEncounter encounter;
        private Animator animator;
        private MantisBeat beat;
        private MantisPhase phase;
        private float dart;

        public Renderer RightEye => rightEye;

        /// <summary>The clip playing or fading in.</summary>
        public string Clip { get; private set; }

        public void Show(MantisEncounter source) => encounter = source;

        /// <summary>The clip for a beat. Each lasts as long as its beat, except the loops.</summary>
        public static string ClipFor(MantisBeat beat, MantisPhase phase)
        {
            switch (beat)
            {
                case MantisBeat.Windup: return phase == MantisPhase.Reach ? "LongSwing" : "Swing";
                case MantisBeat.Opening:
                    return phase == MantisPhase.Reach ? "SecondSwing" : phase == MantisPhase.Redirect ? "Redirected" : "Exposed";
                case MantisBeat.Counter: return "Counter";
                case MantisBeat.Rest: return "Recover";
                case MantisBeat.Moving: return phase == MantisPhase.Retreat || phase == MantisPhase.Won ? "Flee" : "FallBack";
                default: return "Hover";
            }
        }

        private void Awake() => animator = GetComponentInChildren<Animator>();

        private void OnEnable()
        {
            Clip = null; // the animator starts over when he comes back for a retry
            dart = 0f;
            visual.localPosition = Vector3.zero;
        }

        private void Update()
        {
            if (encounter == null || encounter.Fight == null)
            {
                return;
            }

            MantisDuel fight = encounter.Fight;
            string wanted = ClipFor(fight.Beat, fight.Phase);
            if (wanted != Clip || fight.Beat != beat || fight.Phase != phase)
            {
                bool loops = wanted == "Hover" || wanted == "FallBack";
                if (!loops || wanted != Clip)
                {
                    float start = loops ? 0f : fight.Progress * (float)Length(fight);
                    animator.CrossFadeInFixedTime(wanted, loops ? LoopFadeSeconds : FadeSeconds, 0, start);
                }

                Clip = wanted;
                beat = fight.Beat;
                phase = fight.Phase;
            }

            animator.speed = encounter.Rate; // Fly Time slows him as it slows the fight
            float goal = Dart(fight, encounter.Distance);
            dart = goal >= dart ? goal : Mathf.Lerp(goal, dart, Mathf.Exp(-Time.deltaTime * encounter.Rate / SpringSeconds));
            visual.localPosition = Vector3.forward * dart; // the fight turns him to face the player
        }

        private static double Length(MantisDuel fight) => fight.Progress < 1f ? fight.Left / (1f - fight.Progress) : 0d;

        /// <summary>How far he leaps so that the blow ends at the player, or at the end of its reach.</summary>
        private static float Dart(MantisDuel fight, float distance)
        {
            bool swing = fight.Beat == MantisBeat.Windup;
            bool second = fight.Beat == MantisBeat.Opening && fight.Phase == MantisPhase.Reach;
            if (swing || second)
            {
                float reach = fight.Phase == MantisPhase.Reach ? MantisDuel.LongArm : MantisDuel.Inside;
                return Mathf.Max(0f, Mathf.Min(distance, reach) - BladeReach) * Mathf.Pow(fight.Progress, 6f);
            }

            return fight.Beat == MantisBeat.Counter && fight.Progress < KickShare
                ? Mathf.Clamp(distance - KickReach, 0f, MantisDuel.LongArm) : 0f;
        }
    }
}
