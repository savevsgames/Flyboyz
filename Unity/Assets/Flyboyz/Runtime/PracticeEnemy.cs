using System;
using Flyboyz.Core;
using UnityEngine;

namespace Flyboyz.Runtime
{
    [DisallowMultipleComponent, RequireComponent(typeof(Targetable))]
    public sealed class PracticeEnemy : MonoBehaviour
    {
        private readonly PracticeHealth state = new PracticeHealth();
        private readonly PartnerPressure pressure = new PartnerPressure();
        private Targetable target;
        private FlightController player;
        private Vector3 spawn;
        private Quaternion facing;

        internal bool TrainsWith(FlightController pilot) => player == pilot;
        public Vector3 Velocity { get; internal set; }
        public int Health => state.Remaining;
        internal bool BreakingOut => pressure.Guarding(Time.timeAsDouble);
        public bool IsStaggered => !BreakingOut && state.IsStaggered(Time.timeAsDouble);
        public bool IsKnockedOut => state.KnockedOut;

        public EnemyState State { get; private set; }
        public event Action<EnemyState> StateChanged;
        public event Action<StrikeKind, AttackOutcome> StrikeDefended;
        public event Action<StrikeKind, Vector3> Hit;
        private bool countered;
        private double resolvedAt = double.NegativeInfinity;

        private void Change(EnemyState next)
        {
            if (State == next) return;
            State = next;
            StateChanged?.Invoke(next);
        }

        internal void WindUp()
        {
            state.CommitAttack(pressure);
            Change(EnemyState.Attacking);
        }

        internal void FinishAttack(bool recover, bool parried = false)
        {
            if (recover) pressure.Reset();
            countered = parried;
            resolvedAt = recover ? Time.timeAsDouble : double.NegativeInfinity;
            Change(EnemyState.Open);
        }

        private void Update()
        {
            if (State != EnemyState.Attacking && !IsKnockedOut)
                Change(BreakingOut ? EnemyState.Blocking : AttackWindow.RecoveryState(Time.timeAsDouble - resolvedAt, countered));
        }

        internal bool Defends(StrikeKind kind)
        {
            var outcome = AttackWindow.Defend(State);
            if (outcome == AttackOutcome.Hit) return false;
            StrikeDefended?.Invoke(kind, outcome);
            return true;
        }

        public event Action Staggered;
        public event Action KnockedOut;
        public event Action ResetPerformed;

        public void Configure(FlightController pilot, Vector3 worldPosition)
        {
            if (pilot == null) throw new ArgumentNullException(nameof(pilot));
            Unbind();
            target = GetComponent<Targetable>();
            player = pilot;
            spawn = worldPosition;
            facing = transform.rotation;
            target.Impact += OnImpact;
            player.PoseReset += Restore;
            Restore();
        }

        private void Unbind()
        {
            if (target != null) target.Impact -= OnImpact;
            if (player != null) player.PoseReset -= Restore;
        }

        private void OnDestroy() => Unbind();

        private void Restore()
        {
            Velocity = Vector3.zero;
            state.Reset();
            pressure.Reset();
            FinishAttack(false);
            transform.SetPositionAndRotation(spawn, facing);
            target.enabled = true;
            ResetPerformed?.Invoke();
        }

        private void OnImpact(StrikeKind kind, Vector3 direction)
        {
            if (!isActiveAndEnabled || !state.Apply(kind, Time.timeAsDouble)) return;
            FinishAttack(false);
            if (state.KnockedOut) target.enabled = false;
            else if (player != null && player.TryGetComponent<SparringDefense>(out var bout) &&
                bout.isActiveAndEnabled && bout.PressureEnabled && pressure.Record(Time.timeAsDouble))
            {
                Change(EnemyState.Blocking);
                bout.CallPartner(target);
            }
            Hit?.Invoke(kind, direction);
            if (state.KnockedOut) KnockedOut?.Invoke();
            else if (!BreakingOut) Staggered?.Invoke();
        }
    }
}
