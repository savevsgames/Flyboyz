using Flyboyz.Core;
using Flyboyz.Presentation.Flight;
using Flyboyz.Runtime;
using UnityEngine;

namespace Flyboyz.Presentation.Combat
{
    /// <summary>
    /// Shows the kid's parry, block and dodge, and the blows that get through. Only the picture changes: SparringDefense
    /// owns the rules. It sits on PlayerRoot only where partners fight back, and without it this does nothing.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(FlightAnimator), typeof(FlightInputDriver))]
    public sealed class DefenseAnimator : MonoBehaviour
    {
        private FlightAnimator animator;
        private FlightInputDriver driver;
        private SparringDefense defense;
        private TargetLock targeting;
        private PracticeEnemy struck;

        /// <summary>The dodge nearest to a direction, seen from where he faces. Exactly between two, he flips.</summary>
        public static string DodgeClip(Vector3 direction, Vector3 facing)
        {
            direction.y = facing.y = 0f;
            float angle = Vector3.SignedAngle(facing, direction, Vector3.up);
            return Mathf.Abs(angle) <= 45.01f ? "EvadeForward"
                : Mathf.Abs(angle) >= 134.99f ? "EvadeBackflip"
                : angle > 0f ? "EvadeRoll" : "EvadeRollLeft";
        }

        private void Awake()
        {
            animator = GetComponent<FlightAnimator>();
            driver = GetComponent<FlightInputDriver>();
        }

        private void OnDisable()
        {
            Listen(null);
            Follow(null);
            Watch(null);
            animator.EndMove("Block");
        }

        private void Update()
        {
            if (defense == null && TryGetComponent(out SparringDefense found))
            {
                Listen(found);
            }

            // The driver finds its TargetLock when it is enabled, which can be after this component.
            if (driver.Targeting != targeting)
            {
                Follow(driver.Targeting);
            }

            if (defense != null && defense.Guard == GuardState.Block)
            {
                animator.HoldMove("Block", ToOpponent());
            }
        }

        private void Listen(SparringDefense source)
        {
            if (!ReferenceEquals(defense, null))
            {
                defense.GuardChanged -= Guard;
                defense.Dodged -= Dodge;
                defense.Resolved -= Resolve;
            }

            defense = source;
            if (source != null)
            {
                source.GuardChanged += Guard;
                source.Dodged += Dodge;
                source.Resolved += Resolve;
            }
        }

        private void Follow(TargetLock source)
        {
            if (!ReferenceEquals(targeting, null))
            {
                targeting.StrikeRequested -= Strike;
            }

            targeting = source;
            if (source != null)
            {
                source.StrikeRequested += Strike;
            }
        }

        private void Watch(PracticeEnemy enemy)
        {
            if (!ReferenceEquals(struck, null))
            {
                struck.StrikeDefended -= Defended;
            }

            struck = enemy;
            if (enemy != null)
            {
                enemy.StrikeDefended += Defended;
            }
        }

        private void Guard(GuardState state)
        {
            if (state == GuardState.Parry)
            {
                animator.PlayMove("Parry", ToOpponent());
            }
            else if (state == GuardState.Block)
            {
                animator.HoldMove("Block", ToOpponent());
            }
            else
            {
                animator.EndMove("Block"); // a tapped parry still finishes, and so does a charge
            }
        }

        private void Dodge(Vector3 direction)
        {
            Vector3 facing = ToOpponent();
            animator.PlayMove(DodgeClip(direction, facing), facing);
        }

        private void Resolve(Targetable attacker, AttackOutcome outcome)
        {
            if (attacker == null)
            {
                return;
            }

            Vector3 facing = attacker.Aim.position - transform.position;
            if (outcome == AttackOutcome.Hit)
            {
                animator.PlayMove("Hurt", facing);
            }
            else if (outcome == AttackOutcome.Blocked)
            {
                animator.PlayMove("BlockHit", facing);
            }
        }

        private void Strike(Targetable target, StrikeKind kind, int count) =>
            Watch(target != null ? target.GetComponent<PracticeEnemy>() : null);

        /// <summary>A strike that is blocked or breaks the guard follows through. A parried one throws his arm wide.</summary>
        private void Defended(StrikeKind kind, AttackOutcome outcome)
        {
            if (outcome == AttackOutcome.Parried)
            {
                animator.PlayMove("Parried", struck.transform.position - transform.position);
            }
        }

        private Vector3 ToOpponent()
        {
            Targetable locked = targeting != null ? targeting.Current : null;
            Vector3 toward = locked != null ? locked.Aim.position - transform.position : Vector3.zero;
            toward.y = 0f;
            return toward.sqrMagnitude > 0.01f ? toward : animator.Facing;
        }
    }
}
