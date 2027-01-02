using System;
using Flyboyz.Core;
using UnityEngine;

namespace Flyboyz.Runtime
{
    // Opt in on the pilot. Passive training without this component stays unchanged.
    [DisallowMultipleComponent, RequireComponent(typeof(FlightController))]
    public sealed class SparringDefense : MonoBehaviour
    {
        private readonly AttackWindow window = new AttackWindow();
        private readonly GuardWindow guard = new GuardWindow();
        [SerializeField] private bool pressureEnabled = true;
        public bool PressureEnabled => pressureEnabled;
        private Targetable helper;
        private Targetable guarded;
        private double dodgeReady, dodgeUntil;
        public GuardState Guard { get; private set; }
        public event Action<GuardState> GuardChanged;
        public event Action<Vector3> Dodged;
        private FlightController flight;
        private Targetable attacker;
        public int HitsTaken { get; private set; }
        public Targetable Attacker => attacker;
        public double ContactTime => flight.Clock.PlayerDeadline(Time.timeAsDouble, window.Contact);
        public double SecondsToContact => window.Pending ? System.Math.Max(0, ContactTime - Time.timeAsDouble) : 0;
        public float EnemyRate => flight.Clock.EnemyRate;
        public event Action<Targetable, double> AttackCue;
        public event Action<Targetable, AttackOutcome> Resolved;

        private void OnEnable()
        {
            flight = GetComponent<FlightController>();
            flight.PoseReset += ResetBout;
            ResetBout();
        }

        private void OnDisable()
        {
            flight.PoseReset -= ResetBout;
            Suspend();
        }

        private void ResetBout()
        {
            HitsTaken = 0;
            Suspend();
        }

        public void Suspend()
        {
            helper = null;
            var old = attacker;
            attacker = null;
            bool pending = window.Pending;
            window.Reset();
            guard.Reset();
            guarded = null;
            SetGuard(GuardState.None);
            dodgeReady = dodgeUntil = 0;
            if (old != null) old.GetComponent<PracticeEnemy>()?.FinishAttack(false);
            flight.EndEvade();
            if (pending) Resolved?.Invoke(old, AttackOutcome.Interrupted);
        }

        private bool CanAttack(Targetable target)
        {
            if (target == null || !target.isActiveAndEnabled || target.gameObject.scene != gameObject.scene ||
                !target.TryGetComponent<PracticeEnemy>(out var enemy) || !enemy.isActiveAndEnabled ||
                !enemy.TrainsWith(flight) || enemy.IsStaggered || enemy.IsKnockedOut) return false;
            Vector3 aim = target.Aim.position;
            return Vector3.Distance(transform.position, aim) <= 1.25f + target.Radius &&
                !Physics.Linecast(transform.position, aim, 1 << 6, QueryTriggerInteraction.Ignore);
        }

        private Targetable Nearest(Targetable incoming)
        {
            Targetable best = null;
            float nearest = float.PositiveInfinity;
            foreach (var target in Targetable.Active)
            {
                // Do not turn a dash into a guaranteed block on the last approach tick.
                if (!CanAttack(target)) continue;
                if (target == incoming && !target.GetComponent<PracticeEnemy>().BreakingOut) continue;
                float distance = (target.Aim.position - transform.position).sqrMagnitude;
                if (distance >= nearest) continue;
                nearest = distance;
                best = target;
            }
            return best;
        }

        internal void CallPartner(Targetable busy)
        {
            if (helper != null) return;
            float nearest = PartnerPressure.AssistRange;
            foreach (var other in Targetable.Active)
            {
                if (other == busy || other.gameObject.scene != gameObject.scene ||
                    !other.TryGetComponent<PracticeEnemy>(out var partner) || !partner.isActiveAndEnabled ||
                    !partner.TrainsWith(flight) || partner.State != EnemyState.Open || partner.IsStaggered) continue;
                float distance = Vector3.Distance(other.Aim.position, transform.position);
                if (distance >= nearest || Physics.Linecast(other.Aim.position, transform.position,
                    1 << 6, QueryTriggerInteraction.Ignore)) continue;
                helper = other;
                nearest = distance;
            }
        }

        private void CloseIn(Targetable incoming)
        {
            if (helper == null) return;
            var actor = helper;
            helper = null;
            if (!actor.isActiveAndEnabled || actor == incoming ||
                !actor.TryGetComponent<PracticeEnemy>(out var partner) || !partner.isActiveAndEnabled ||
                !partner.TrainsWith(flight) || partner.State != EnemyState.Open || partner.IsStaggered) return;
            Vector3 at = actor.Aim.position;
            Vector3 delta = transform.position - at;
            float gap = delta.magnitude - actor.Radius - 1.1f;
            if (gap <= 0 || delta.magnitude > PartnerPressure.AssistRange) return;
            float step = Mathf.Min(gap, PartnerPressure.CloseSpeed * Time.deltaTime * EnemyRate);
            Vector3 direction = delta.normalized;
            const int world = 1 << 6;
            if (Physics.CheckSphere(at, actor.Radius, world, QueryTriggerInteraction.Ignore) ||
                Physics.SphereCast(at, actor.Radius, direction, out _, step, world, QueryTriggerInteraction.Ignore)) return;
            Vector3 next = at + direction * step;
            foreach (var other in Targetable.Active)
                if (other != actor && other.gameObject.scene == gameObject.scene &&
                    Vector3.Distance(next, other.Aim.position) < actor.Radius + other.Radius) return;
            actor.transform.position += direction * step;
            helper = actor;
        }

        private void SetGuard(GuardState value)
        {
            if (Guard == value) return;
            Guard = value;
            GuardChanged?.Invoke(value);
        }

        public void ReadInput(TargetLock targeting, Vector3 dodge, bool counter, bool held, bool evade)
        {
            if (!isActiveAndEnabled) return;
            double now = Time.timeAsDouble;
            // At a missed frame boundary, sample the previous input at contact.
            // A new press after the deadline cannot undo a hit.
            if (window.Pending && now > ContactTime)
                Resolve(targeting, now, guarded == targeting.Current ? guard.At(ContactTime) : GuardState.None,
                    ContactTime < dodgeUntil);
            if (evade && now >= dodgeReady)
            {
                dodgeReady = now + .45;
                dodgeUntil = now + .20;
                targeting.InterruptStrike();
                flight.BeginEvade(dodge);
                Dodged?.Invoke(dodge.normalized);
            }

            // A guard belongs to the lock that existed on the press, never a newly acquired lock.
            if (counter) guarded = targeting.Current;
            bool guarding = guarded != null && guarded == targeting.Current && now >= dodgeUntil;
            SetGuard(guard.Step(now, guarding, counter, held));
            if (!guarding) guarded = null;

            CloseIn(targeting.ActiveRecipient);
            Resolve(targeting, now, Guard, now < dodgeUntil);
        }

        private void Resolve(TargetLock targeting, double now, GuardState defense, bool dodging)
        {
            var source = window.Pending ? attacker : Nearest(targeting.ActiveRecipient);
            var outcome = window.Step(flight.EnemyTime, CanAttack(source), source == guarded ? defense : GuardState.None, dodging);
            if (outcome == AttackOutcome.None) return;
            if (outcome == AttackOutcome.Warning)
            {
                attacker = source;
                source.GetComponent<PracticeEnemy>().WindUp();
                AttackCue?.Invoke(source, ContactTime);
                return;
            }

            attacker = null;
            bool countered = outcome == AttackOutcome.Countered;
            if (countered) guard.RewardParry();
            if (source != null) source.GetComponent<PracticeEnemy>()?.FinishAttack(true, countered);
            if (outcome == AttackOutcome.Hit) HitsTaken++;
            Resolved?.Invoke(source, outcome);
        }
    }
}
