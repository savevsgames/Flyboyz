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
        Dazed,
        KnockedOut
    }

    /// <summary>
    /// Shows what a PracticeEnemy does: its attacks, blocks and parries, and how it takes a hit. All of it runs on the
    /// enemy clock, so it slows down in slow time. Turns it to face the player.
    /// A knocked out one drops to the floor and stays there until the reset. Only the picture moves: health and the
    /// root belong to PracticeEnemy.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PracticeEnemy))]
    public sealed class HitReactions : MonoBehaviour
    {
        private const int World = 1 << 6;
        private const float HitFadeSeconds = 0.05f;
        private const float IdleFadeSeconds = 0.2f;
        private const float GuardFadeSeconds = 0.1f;
        private const float FallAcceleration = 18f;
        private const float DeepestFall = 40f;
        private const float WallGap = 0.6f;
        private const float TravelSpeed = 1.5f; // slower than this he hovers
        private const float SplatSeconds = 0.3f; // into KnockbackImpact, flat with arms and legs out

        [SerializeField, Tooltip("Holds the character. Only this turns and slides, never the root.")]
        private Transform visual;

        [SerializeField, Tooltip("Boots below the root when standing.")] private float soles = 0.7f;
        [SerializeField, Tooltip("How far a launch carries the picture. He drifts back afterwards.")]
        private float slide = 0.8f;

        [SerializeField, Tooltip("How far a knockout carries it sideways while it falls.")]
        private float knockoutSlide = 1.8f;

        [SerializeField, Tooltip("Height of the root above the floor when flat on its back.")]
        private float lyingHeight = 0.4f;

        [SerializeField, Tooltip("Seconds to close most of a turn.")] private float turnTime = 0.15f;
        [SerializeField, Tooltip("Who to face. Left empty, he finds the player.")] private Transform opponent;

        // One clip after another. The last one fades back to the guard.
        private static readonly Dictionary<HitReaction, string[]> Clips = new Dictionary<HitReaction, string[]>
        {
            { HitReaction.Flinch, new[] { "Hurt" } },
            { HitReaction.Launched, new[] { "Knockback", "KnockbackImpact", "Stunned" } },
            { HitReaction.Dazed, new[] { "Stunned" } },
            { HitReaction.KnockedOut, new[] { "Knockback" } }
        };

        // Both land their blow at AttackWindow.Windup, and the swing starts in the frame of the warning.
        private static readonly string[][] Attacks = { new[] { "AttackPunch" }, new[] { "AttackKick" } };
        private static readonly string[] BlockHit = { "BlockHit" };
        private static readonly string[] Parry = { "Parry" };
        private static readonly string[] Parried = { "Parried" };
        private static readonly string[] GuardBroken = { "GuardBroken" };

        private readonly Dictionary<string, float> clipLengths = new Dictionary<string, float>();
        private PracticeEnemy enemy;
        private Targetable target;
        private SparringDefense defense;
        private GameObject wrap;
        private FlightController player;
        private int attacks;
        private Animator animator;
        private string[] playing;
        private int step;
        private float stepLeft;
        private Vector3 offset, offsetGoal;
        private Vector3 travel; // smoothed, in combat seconds like PracticeEnemy.Velocity
        private Vector3 away = Vector3.forward; // level direction of the last blow
        private float fallSpeed;

        /// <summary>The clip playing or fading in.</summary>
        public string Clip { get; private set; }

        /// <summary>True from a knockout until the reset.</summary>
        public bool IsDown { get; private set; }

        /// <summary>True once a knocked out one lies on the floor.</summary>
        public bool HasLanded { get; private set; }

        /// <summary>True until he is back on guard.</summary>
        public bool IsReacting => playing != null;

        /// <summary>The one place that decides what a hit it survives looks like.</summary>
        public static HitReaction Choose(StrikeKind kind) =>
            kind == StrikeKind.Kick ? HitReaction.Launched : HitReaction.Flinch;

        /// <summary>
        /// The clip for flying at a world velocity while facing the opponent. Null when a hover fits: slow, or backing off.
        /// </summary>
        public static string TravelClip(Vector3 velocity, Vector3 facing)
        {
            float speed = velocity.magnitude;
            if (speed < TravelSpeed)
            {
                return null;
            }

            if (Mathf.Abs(velocity.y) > 0.7f * speed)
            {
                return velocity.y > 0f ? "Climb" : "Dive";
            }

            velocity.y = facing.y = 0f;
            float angle = Vector3.SignedAngle(facing, velocity, Vector3.up);
            return Mathf.Abs(angle) <= 50f ? "FlyForward"
                : Mathf.Abs(angle) >= 130f ? null
                : angle > 0f ? "BankRight" : "BankLeft";
        }

        /// <summary>Starts a reaction from its beginning, cutting into the current one.</summary>
        public void React(HitReaction reaction)
        {
            if (!isActiveAndEnabled || IsDown)
            {
                return;
            }

            if (reaction == HitReaction.Launched)
            {
                offsetGoal = Slide(slide);
            }
            else if (reaction == HitReaction.KnockedOut)
            {
                IsDown = true;
                fallSpeed = 0f;
                offsetGoal = Slide(knockoutSlide);
            }

            Begin(Clips[reaction]);
        }

        private void Begin(string[] clips)
        {
            playing = clips;
            step = 0;
            Play(clips[0], HitFadeSeconds);
            stepLeft = clipLengths[clips[0]];
        }

        private void Awake()
        {
            enemy = GetComponent<PracticeEnemy>();
            target = GetComponent<Targetable>();
            animator = visual.GetComponentInChildren<Animator>();
            foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
            {
                clipLengths[clip.name] = clip.length;
            }

            foreach (Transform part in animator.GetComponentsInChildren<Transform>(true))
            {
                if (part.name == "Prop_Snare")
                {
                    wrap = part.gameObject;
                }
            }
        }

        private void OnEnable()
        {
            enemy.Hit += TakeHit;
            enemy.KnockedOut += Drop;
            enemy.ResetPerformed += Restore;
            enemy.StateChanged += Act;
            enemy.StrikeDefended += Defend;
            Restore();
        }

        private void OnDisable()
        {
            enemy.Hit -= TakeHit;
            enemy.KnockedOut -= Drop;
            enemy.ResetPerformed -= Restore;
            enemy.StateChanged -= Act;
            enemy.StrikeDefended -= Defend;
            Listen(null);
        }

        private void Act(EnemyState state)
        {
            if (IsDown)
            {
                return;
            }

            if (state == EnemyState.Attacking)
            {
                offsetGoal = Vector3.zero;
                Begin(Attacks[attacks++ % Attacks.Length]);
            }
            else if (state == EnemyState.Parrying)
            {
                Begin(Parry);
            }
            else if (state == EnemyState.Blocking)
            {
                Rest();
            }

            // Open: a swing follows through, and Resolve shows a parried or interrupted one.
        }

        /// <summary>One of the player's strikes was stopped. In mid-swing he shrugs it off.</summary>
        private void Defend(StrikeKind kind, AttackOutcome outcome)
        {
            if (!IsDown && enemy.State != EnemyState.Attacking)
            {
                Begin(outcome == AttackOutcome.Parried ? Parry
                    : outcome == AttackOutcome.GuardBroken ? GuardBroken : BlockHit);
            }
        }

        private void Resolve(Targetable attacker, AttackOutcome outcome)
        {
            if (IsDown || attacker != target)
            {
                return;
            }

            if (outcome == AttackOutcome.Countered)
            {
                Begin(Parried);
            }
            else if (outcome == AttackOutcome.Interrupted && System.Array.IndexOf(Attacks, playing) >= 0)
            {
                Rest(); // a strike that interrupts him has already started its own reaction, which plays on
            }
        }

        private void Listen(SparringDefense source)
        {
            if (!ReferenceEquals(defense, null))
            {
                defense.Resolved -= Resolve;
            }

            defense = source;
            if (source != null)
            {
                source.Resolved += Resolve;
            }
        }

        private void Rest()
        {
            playing = null;
            offsetGoal = Vector3.zero;
        }

        private void TakeHit(StrikeKind kind, Vector3 direction)
        {
            direction.y = 0f;
            away = direction.sqrMagnitude > 0.01f ? direction.normalized : -Facing();
            // Already blocking again means he broke out of a string of hits, so he is not thrown or dazed.
            React(enemy.State == EnemyState.Blocking ? HitReaction.Flinch : Choose(kind));
        }

        private void Drop() => React(HitReaction.KnockedOut);

        private void Restore()
        {
            playing = null;
            IsDown = HasLanded = false;
            offset = offsetGoal = travel = Vector3.zero;
            visual.position = transform.position;
            visual.rotation = Quaternion.LookRotation(Facing());
            animator.speed = 1f;
            Clip = IdleClip();
            ShowWrap();
            animator.Play(Clip, 0, Random.value); // so a group does not move as one
        }

        private void Update()
        {
            float rate = player != null ? player.Clock.EnemyRate : 1f;
            float deltaTime = Time.deltaTime * rate;
            animator.speed = rate;
            if (defense == null && opponent != null && opponent.TryGetComponent(out SparringDefense found))
            {
                Listen(found); // only on the player in scenes where partners fight back
            }

            if (IsDown)
            {
                Fall(deltaTime);
                return;
            }

            if (playing != null && (stepLeft -= deltaTime) <= 0f)
            {
                if (++step < playing.Length)
                {
                    Play(playing[step], HitFadeSeconds);
                    stepLeft = clipLengths[playing[step]];
                }
                else
                {
                    Rest();
                }
            }

            travel = Vector3.Lerp(travel, enemy.Velocity, Blend(0.1f, deltaTime));
            string moving = TravelClip(travel, Facing());
            // One too heavy to hold down keeps flying and drags the line along, so it is not wrapped.
            bool wrapped = enemy.IsSnared && enemy.ReelWeight != ReelWeight.Heavy && clipLengths.ContainsKey("Snared");
            if (wrapped && System.Array.IndexOf(Attacks, playing) >= 0)
            {
                Rest(); // the paper stops a swing
            }

            string idle = wrapped ? "Snared"
                : enemy.State == EnemyState.Blocking ? "Block"
                : moving != null && clipLengths.ContainsKey(moving) ? moving : IdleClip();
            if (playing == null && Clip != idle)
            {
                Play(idle, idle == "Block" || wrapped ? GuardFadeSeconds : IdleFadeSeconds);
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

        /// <summary>Tumbles to the floor, lands flat on its back with its head away from the blow, and lies still.</summary>
        private void Fall(float deltaTime)
        {
            if (HasLanded)
            {
                stepLeft -= deltaTime;
                if (stepLeft <= 0f)
                {
                    animator.speed = 0f;
                }

                return;
            }

            float height = offset.y;
            offset = Vector3.Lerp(offset, offsetGoal, Blend(0.25f, deltaTime));
            fallSpeed += FallAcceleration * deltaTime;
            offset.y = height - fallSpeed * deltaTime;

            // From the root's height, so a long frame cannot start the ray under the floor.
            Vector3 above = transform.position + new Vector3(offset.x, 0f, offset.z);
            float rest = Physics.Raycast(
                above, Vector3.down, out RaycastHit floor, DeepestFall, World, QueryTriggerInteraction.Ignore)
                ? lyingHeight - floor.distance
                : -DeepestFall;
            Quaternion lying = Quaternion.LookRotation(Vector3.up, away);
            if (offset.y <= rest)
            {
                offset.y = rest;
                HasLanded = true;
                visual.rotation = lying;
                Play("KnockbackImpact", HitFadeSeconds);
                stepLeft = SplatSeconds;
            }
            else
            {
                visual.rotation = Quaternion.Slerp(visual.rotation, lying, Blend(0.25f, deltaTime));
            }

            visual.position = transform.position + offset;
        }

        /// <summary>A level push away from the blow that stops short of a wall.</summary>
        private Vector3 Slide(float distance)
        {
            if (Physics.Raycast(
                transform.position, away, out RaycastHit wall, distance + WallGap, World, QueryTriggerInteraction.Ignore))
            {
                distance = Mathf.Max(0f, wall.distance - WallGap);
            }

            return away * distance;
        }

        private void Play(string clip, float fade)
        {
            Clip = clip;
            ShowWrap();
            animator.CrossFadeInFixedTime(clip, fade, 0, 0f);
        }

        /// <summary>The fly paper fits only the pose with his arms pinned.</summary>
        private void ShowWrap()
        {
            if (wrap != null)
            {
                wrap.SetActive(Clip == "Snared");
            }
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
                player = FindAnyObjectByType<FlightController>();
                opponent = player != null ? player.transform : null;
            }
            else if (player == null)
            {
                opponent.TryGetComponent(out player);
            }

            Vector3 toward = opponent != null ? opponent.position - visual.position : Vector3.zero;
            toward.y = 0f;
            return toward.sqrMagnitude > 0.01f ? toward.normalized : visual.forward;
        }

        private static float Blend(float time, float deltaTime) => 1f - Mathf.Exp(-deltaTime / Mathf.Max(time, 1e-3f));
    }
}
