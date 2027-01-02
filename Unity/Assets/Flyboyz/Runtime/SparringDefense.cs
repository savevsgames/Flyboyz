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

        private Targetable Nearest()
        {
            Targetable best = null;
            float nearest = float.PositiveInfinity;
            foreach (var target in Targetable.Active)
            {
                if (!CanAttack(target)) continue;
                float distance = (target.Aim.position - transform.position).sqrMagnitude;
                if (distance >= nearest) continue;
                nearest = distance;
                best = target;
            }
            return best;
        }

        public void ReadInput(TargetLock targeting, Vector3 dodge, bool counter, bool evade)
        {
            if (!isActiveAndEnabled) return;
            var source = window.Pending ? attacker : Nearest();
            var outcome = window.Step(Time.timeAsDouble, CanAttack(source), counter, evade);
            if (outcome == AttackOutcome.None) return;
            if (outcome == AttackOutcome.Warning)
            {
                attacker = source;
                AttackCue?.Invoke(source, window.Contact);
                return;
            }

            attacker = null;
            if (outcome == AttackOutcome.Hit) HitsTaken++;
            if (outcome == AttackOutcome.Countered || outcome == AttackOutcome.Evaded)
            {
                targeting.InterruptStrike();
                if (outcome == AttackOutcome.Countered)
                    source.Receive(StrikeKind.Punch, transform.position);
                else
                    flight.BeginEvade(dodge);
            }
            Resolved?.Invoke(source, outcome);
        }
    }
}
