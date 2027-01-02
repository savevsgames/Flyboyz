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
        private Targetable guarded;
        private double dodgeReady, dodgeUntil;
        public GuardState Guard { get; private set; }
        public event Action<GuardState> GuardChanged;
        public event Action<Vector3> Dodged;
        private FlightController flight;
        private Targetable attacker;
        public int HitsTaken { get; private set; }
        public Targetable Attacker => attacker;
        public double ContactTime => window.Contact;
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
                if (target == incoming || !CanAttack(target)) continue;
                float distance = (target.Aim.position - transform.position).sqrMagnitude;
                if (distance >= nearest) continue;
                nearest = distance;
                best = target;
            }
            return best;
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
            if (window.Pending && now > window.Contact)
                Resolve(targeting, now, guarded == targeting.Current ? guard.At(window.Contact) : GuardState.None,
                    window.Contact < dodgeUntil);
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

            Resolve(targeting, now, Guard, now < dodgeUntil);
        }

        private void Resolve(TargetLock targeting, double now, GuardState defense, bool dodging)
        {
            var source = window.Pending ? attacker : Nearest(targeting.ActiveRecipient);
            var outcome = window.Step(now, CanAttack(source), source == guarded ? defense : GuardState.None, dodging);
            if (outcome == AttackOutcome.None) return;
            if (outcome == AttackOutcome.Warning)
            {
                attacker = source;
                source.GetComponent<PracticeEnemy>().WindUp();
                AttackCue?.Invoke(source, window.Contact);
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
