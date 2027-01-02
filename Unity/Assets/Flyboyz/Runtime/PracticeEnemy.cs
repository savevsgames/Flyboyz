using System;
using Flyboyz.Core;
using UnityEngine;

namespace Flyboyz.Runtime
{
    [DisallowMultipleComponent, RequireComponent(typeof(Targetable))]
    public sealed class PracticeEnemy : MonoBehaviour
    {
        [SerializeField] private bool lookout;
        public bool Lookout { get => lookout; set => lookout = value; }
        public EnemyAwareness Awareness { get; } = new EnemyAwareness();
        internal int StartingHealth { get; set; } = PracticeHealth.Maximum;
        private readonly PracticeHealth state = new PracticeHealth();
        private readonly PartnerPressure pressure = new PartnerPressure();
        private Targetable target;
        private FlightController player;
        private PlayRecordListener record;
        private Vector3 spawn;
        private Quaternion facing;

        internal bool TrainsWith(FlightController pilot) => player == pilot;
        public Vector3 Velocity { get; internal set; }
        public int Health => state.Remaining;
        private double Now => player != null ? player.EnemyTime : Time.timeAsDouble;
        private double brokenUntil = double.NegativeInfinity;
        [SerializeField, Min(0)] private float coverSeconds = ZoneCover.Seconds;
        private readonly ZoneCover cover = new ZoneCover();
        public StrikeZone CoveredZone => IsKnockedOut ? StrikeZone.None : cover.At(Now) & ~GuardedZones;
        public StrikeZone GuardedZones => StrikeStyle.Guarded(State);
        internal bool BreakingOut => pressure.Guarding(Now);
        private double downUntil = double.NegativeInfinity;
        private EnemyThrow thrown;
        public bool IsLightweight { get; set; }
        [SerializeField] private ReelWeight reelWeight = ReelWeight.Equal;
        public ReelWeight ReelWeight { get => IsLightweight ? ReelWeight.Weak : reelWeight; set => reelWeight = value; }
        public bool IsSnared { get; internal set; }
        internal void Snare(float seconds)
        {
            IsSnared = true;
            thrown = null;
            Velocity = Vector3.zero;
            pressure.Reset();
            FinishAttack(false);
            downUntil = Math.Max(downUntil, Now + seconds);
            Awareness.Struck();
            Staggered?.Invoke();
        }
        private bool hideWhenLanded;
        public bool IsThrown => thrown != null;
        private bool Down => IsThrown || Now < downUntil || (IsSnared && ReelWeight != ReelWeight.Heavy);
        public bool IsStaggered => Down || Now < brokenUntil || (!BreakingOut && state.IsStaggered(Now));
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
            resolvedAt = recover ? Now : double.NegativeInfinity;
            Change(EnemyState.Open);
        }

        private void Update()
        {
            if (Down) { Change(EnemyState.Open); return; }
            if (State != EnemyState.Attacking && !IsKnockedOut)
                Change(AttackWindow.AfterSwing(Now, resolvedAt, countered, brokenUntil, BreakingOut));
        }

        internal bool Defends(StrikeKind kind, StrikeZone zone, StrikeWeight weight)
        {
            var outcome = cover.Contact(State, zone, weight, Now, coverSeconds);
            if (outcome == AttackOutcome.GuardBroken)
            {
                pressure.Reset();
                FinishAttack(false);
                brokenUntil = Now + StrikeStyle.BrokenSeconds;
            }
            if (outcome == AttackOutcome.Hit) return false;
            StrikeDefended?.Invoke(kind, outcome);
            return true;
        }

        public void KnockDown()
        {
            if (IsKnockedOut || !isActiveAndEnabled) return;
            pressure.Reset();
            FinishAttack(false);
            downUntil = Now + HeavyStrike.DownSeconds;
            Staggered?.Invoke();
        }

        public void Launch(Vector3 direction, float distance)
        {
            if (player == null || direction.sqrMagnitude < 1e-8f || !(distance > 0)) return;
            KnockDown();
            thrown = new EnemyThrow(player, this, direction.normalized, distance,
                target != null && target.LastWeight == StrikeWeight.Heavy);
        }

        // Only encounter-owned bodies retire. Training leaves its partner on the floor.
        public void HideWhenLanded()
        {
            if (!IsKnockedOut) return;
            if (IsThrown) hideWhenLanded = true;
            else gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (thrown == null || thrown.Step()) return;
            thrown = null;
            if (hideWhenLanded) gameObject.SetActive(false);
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
            record = StoryPlayer.Active?.GetComponent<PlayRecordListener>();
            if (record)
            {
                Hit += RecordHit;
                KnockedOut += RecordWin;
            }
            target.Impact += OnImpact;
            player.PoseReset += Restore;
            Restore();
        }

        private void RecordHit(StrikeKind kind, Vector3 direction)
        {
            if (record) record.EnemyHit(player, target.LastWeapon);
        }
        private void RecordWin()
        {
            if (record) record.EnemyDown(player);
        }

        private void Unbind()
        {
            Hit -= RecordHit;
            KnockedOut -= RecordWin;
            record = null;
            if (target != null) target.Impact -= OnImpact;
            if (player != null) player.PoseReset -= Restore;
        }

        private void OnDestroy() => Unbind();

        private void Restore()
        {
            thrown = null;
            IsSnared = false;
            hideWhenLanded = false;
            downUntil = double.NegativeInfinity;
            Velocity = Vector3.zero;
            Awareness.Reset();
            state.Reset(StartingHealth);
            cover.Reset();
            brokenUntil = double.NegativeInfinity;
            pressure.Reset();
            FinishAttack(false);
            transform.SetPositionAndRotation(spawn, facing);
            target.enabled = true;
            ResetPerformed?.Invoke();
        }

        private void OnImpact(StrikeKind kind, Vector3 direction, int bonus, float throwDistance)
        {
            if (!isActiveAndEnabled || state.KnockedOut) return;
            if (player != null && player.TryGetComponent<SparringDefense>(out var pilotDefense) &&
                pilotDefense.isActiveAndEnabled)
            {
                bonus = pilotDefense.ImpactBonus(kind, bonus);
                if (pilotDefense.DetectionEnabled) Awareness.Struck();
            }
            if (!state.Apply(kind, Now, bonus)) return;
            FinishAttack(false);
            if (state.KnockedOut) target.enabled = false;
            else if (Now >= brokenUntil && player != null && player.TryGetComponent<SparringDefense>(out var bout) &&
                bout.isActiveAndEnabled && bout.PressureEnabled && pressure.Record(Now))
            {
                Change(EnemyState.Blocking);
                bout.CallPartner(target);
            }
            Hit?.Invoke(kind, direction);
            // Register the flight before KO listeners decide whether to retire this body.
            if (throwDistance > 0) Launch(direction, throwDistance);
            if (state.KnockedOut) KnockedOut?.Invoke();
            else if (!IsThrown && !BreakingOut) Staggered?.Invoke();
        }
    }
}
