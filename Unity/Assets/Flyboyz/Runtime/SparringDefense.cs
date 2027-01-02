using System;
using System.Collections.Generic;
using V = System.Numerics.Vector3;
using Flyboyz.Core;
using UnityEngine;

namespace Flyboyz.Runtime
{
    // Opt in on the pilot. Passive training without this component stays unchanged.
    [DisallowMultipleComponent, RequireComponent(typeof(FlightController))]
    public sealed class SparringDefense : MonoBehaviour
    {
        [SerializeField] private bool healthEnabled;
        [SerializeField, Min(1)] private float hitCapacity = PilotHealth.BaseHits;
        [SerializeField, Min(0)] private float recoveryDelay = PilotHealth.Delay;
        [SerializeField, Min(0)] private float recoveryRate = PilotHealth.HitsPerSecond;
        private PilotHealth health;
        private Action checkpointRetry;
        private Vector3 spawn;
        public bool HealthEnabled => healthEnabled;
        // Preserve wounds, upgrades and the scene's retry delegate across menu changes.
        public void SetHealthEnabled(bool enabledForPlay) => healthEnabled = enabledForPlay;

        internal void PracticeHealth(bool enabledForRound, Action retry)
        {
            health.Reset();
            checkpointRetry = retry;
            healthEnabled = enabledForRound;
        }

        public bool Defeated => healthEnabled && health != null && health.Defeated;

        public void BindHealth(CampaignProgress progress, Action retry)
        {
            health ??= new PilotHealth(hitCapacity, recoveryDelay, recoveryRate);
            health.Progress = progress;
            if (progress != null) progress.CombatProbe = () => this && InCombat();
            checkpointRetry = retry;
            healthEnabled = PilotPreferences.HealthOr(true);
        }

        internal bool InCombat()
        {
            if (group != null) return true;
            if (TryGetComponent(out MountainLift lift) && lift.isActiveAndEnabled &&
                lift.Mission != null && lift.Mission.Health > 0) return true;
            if (TryGetComponent(out MantisEncounter duel) && duel.isActiveAndEnabled &&
                duel.Fight != null && !duel.Fight.Done) return true;
            foreach (var target in Targetable.Active)
            {
                if (!target || !target.TryGetComponent<PracticeEnemy>(out var enemy) ||
                    !enemy.isActiveAndEnabled || enemy.IsKnockedOut || !enemy.TrainsWith(flight)) continue;
                var a = transform.position;
                var b = target.Aim.position;
                float gap = Vector3.Distance(a,b);
                if (CampaignProgress.Threat(false, enemy.Awareness.Alert, gap,
                    gap <= CampaignProgress.CombatRange && !Physics.Linecast(a,b,1<<6,QueryTriggerInteraction.Ignore)))
                    return true;
            }
            return false;
        }

        internal int ImpactBonus(StrikeKind kind, int bonus) => health.ImpactBonus(kind, bonus);

        private void LateUpdate()
        {
            if (!healthEnabled) return;
            if (!health.Defeated)
            {
                health.Step(Time.deltaTime);
                return;
            }
            // Resolve and all subscribers must finish before an encounter is rebuilt.
            health.Reset();
            if (checkpointRetry != null) checkpointRetry();
            else flight.RequestSpawn(spawn);
        }

        [SerializeField] private bool detectionEnabled;
        public bool DetectionEnabled { get => detectionEnabled; set => detectionEnabled = value; }
        private readonly List<PracticeEnemy> occupants = new List<PracticeEnemy>();
        private PracticeEnemy observer;
        private int warned, alert;
        public bool Noticed => detectionEnabled && alert > 0;

        private bool Engaged(PracticeEnemy enemy) => !detectionEnabled || enemy.Awareness.Alert;

        private void Observe(float dt)
        {
            observer = null;
            warned = alert = 0;
            if (!detectionEnabled) return;
            float scale = health.Progress?.DetectionScale ?? 1;
            foreach (var target in Targetable.Active)
            {
                if (target.gameObject.scene != gameObject.scene ||
                    !target.TryGetComponent<PracticeEnemy>(out var member) || !member.isActiveAndEnabled ||
                    !member.TrainsWith(flight) || (group != null && !group.Contains(member))) continue;
                var awareness = member.Awareness;
                if (ring != null && (!arena.Contains(transform.position) || !arena.Contains(member.transform.position)))
                {
                    awareness.Reset();
                    continue;
                }
                var eye = target.Aim.position;
                bool cover = Physics.Linecast(eye, transform.position, 1 << 6, QueryTriggerInteraction.Ignore);
                awareness.Step(EnemyAwareness.Sense(Point(transform.position - eye), Point(member.transform.forward),
                    flight.Velocity.magnitude, cover, scale, member.Lookout ? EnemyAwareness.LookoutSight : EnemyAwareness.Sight), dt);
                if (awareness.Cue == DetectionCue.None) continue;
                if (awareness.Alert) { alert++; continue; }
                warned++;
                if (observer == null || observer.Awareness.WarningFraction < awareness.WarningFraction)
                    observer = member;
            }
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || OpeningShots.HidesHud) return;
            if (detectionEnabled && (observer != null || alert > 0))
            {
                string hint = observer == null ? "" :
                    $"  {observer.name}  {observer.Awareness.Cue}  {observer.Awareness.WarningFraction:P0}";
                GUI.Box(new Rect((Screen.width - 500) / 2f, Screen.height * .21f, 500, 32),
                    $"Warning  {warned}    Alert  {alert}{hint}");
            }
            if (healthEnabled)
                HudPanel.Health(
                    $"Health   {health.Remaining:0.0} / {health.Maximum:0.0}");
        }

        private readonly AttackWindow window = new AttackWindow();
        private readonly GuardWindow guard = new GuardWindow();
        [SerializeField] private bool pressureEnabled = true;
        public bool PressureEnabled => pressureEnabled;
        [SerializeField, UnityEngine.Range(1, 40)] private float closingSpeed = 16;
        [SerializeField, UnityEngine.Range(1, 30)] private float travelSpeed = 12;
        [SerializeField, UnityEngine.Range(1, 12)] private float orbitSpeed = 5;
        [SerializeField, UnityEngine.Range(4, 10)] private float orbitRadius = 7;
        private readonly List<PracticeEnemy> roster = new List<PracticeEnemy>();
        private SparringRing ring;
        private Bounds arena;
        private PracticeEnemy lead;
        private static V Point(Vector3 p) => new V(p.x, p.y, p.z);
        private static Vector3 WorldPoint(V p) => new Vector3(p.X, p.Y, p.Z);

        private void Start()
        {
            if (ring != null) return;
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                if (root.name != "GeneratedBlockout") continue;
                var floor = root.transform.Find("arena.floor");
                var ceiling = root.transform.Find("arena.ceiling");
                if (floor == null || ceiling == null || !floor.TryGetComponent<Collider>(out var bottom) ||
                    !ceiling.TryGetComponent<Collider>(out var top)) continue;
                Bounds room = bottom.bounds;
                room.SetMinMax(new Vector3(room.min.x, room.max.y, room.min.z),
                    new Vector3(room.max.x, top.bounds.min.y, room.max.z));
                SetArena(room);
                return;
            }
        }

        internal Vector3 ClampThrow(Vector3 from, Vector3 goal) =>
            ring != null && arena.Contains(from) ? WorldPoint(ring.Clamp(Point(goal))) : goal;

        public void SetArena(Bounds room)
        {
            ring = new SparringRing(Point(room.min), Point(room.max));
            arena = room;
            lead = null;
            helper = null;
        }

        private EnemyGroup<PracticeEnemy> group;
        private SparringRing savedRing;
        private Bounds savedArena;

        internal void EnterGroup(EnemyGroup<PracticeEnemy> next, Bounds room)
        {
            if (group != null) throw new InvalidOperationException("Pilot already has an encounter");
            Suspend();
            savedRing = ring;
            savedArena = arena;
            group = next;
            ring = group.Ring;
            arena = room;
            lead = null;
        }

        internal void ExitGroup(EnemyGroup<PracticeEnemy> current)
        {
            if (group != current) return;
            Suspend();
            group = null;
            ring = savedRing;
            arena = savedArena;
            lead = null;
        }

        private void MoveRing(Targetable incoming, float dt)
        {
            roster.Clear();
            occupants.Clear();
            lead = null;
            foreach (var target in Targetable.Active)
            {
                if (target.gameObject.scene != gameObject.scene ||
                    !target.TryGetComponent<PracticeEnemy>(out var member) || !member.isActiveAndEnabled ||
                    !member.TrainsWith(flight)) continue;
                member.Velocity = Vector3.zero;
                if ((group == null || group.Contains(member)) && arena.Contains(member.transform.position))
                {
                    occupants.Add(member);
                    if (Engaged(member) && !(TryGetComponent(out SquadSupport support) && support.Restrained(target))) roster.Add(member);
                }
            }
            if (!pressureEnabled || !arena.Contains(transform.position) || roster.Count == 0) return;
            int count = roster.Count;
            var current = roster[ring.Turn % count];
            ring.Step(dt, count, window.Pending, CanAttack(current.GetComponent<Targetable>()), orbitSpeed);
            group?.Step(roster, flight.EnemyTime);
            int slot = group?.Lead ?? ring.Turn;
            // All hurt means no lead this frame. MoveRing clears the previous lead before selection.
            if (slot >= 0) lead = roster[slot];
            V player = Point(transform.position);
            for (int i = 0; i < count; i++)
            {
                var member = roster[i];
                Targetable target = member.GetComponent<Targetable>();
                Vector3 start = member.transform.position;
                Vector3 facing = transform.position - start;
                facing.y = 0;
                if (facing.sqrMagnitude > .001f && target != incoming)
                    member.transform.rotation = Quaternion.LookRotation(facing);
                if (dt <= 0 || target == incoming || target == attacker || member.IsStaggered || member.BreakingOut)
                    continue;
                V at = Point(start);
                V goal = group == null
                    ? ring.Goal(i, count, player, at, target.Radius + 1.05f, orbitRadius)
                    : group.Goal(roster, i, flight.EnemyTime, player, flight.Heading, at, target.Radius + 1.05f, orbitRadius);
                float limit = (member == lead ? closingSpeed : travelSpeed) * dt;
                V next = ring.Next(at, goal, limit);
                if (!CanMove(member, at, next, player))
                {
                    // Try a short tangent when a retiring fighter blocks the direct approach.
                    V side = V.Cross(V.UnitY, goal - at);
                    if (side.LengthSquared() < .00001f) continue;
                    next = ring.Next(at, V.Clamp(at + V.Normalize(side) * limit,
                        Point(arena.min) + V.One, Point(arena.max) - V.One), limit);
                    if (!CanMove(member, at, next, player)) continue;
                }
                member.transform.position = WorldPoint(next);
                member.Velocity = (member.transform.position - start) / dt;
            }
        }

        private bool CanMove(PracticeEnemy member, V from, V to, V player)
        {
            if (!SparringRing.Clear(from, to, player, SparringRing.PilotSpacing)) return false;
            foreach (var other in occupants)
                if (other != member && !SparringRing.Clear(from, to, Point(other.transform.position),
                    SparringRing.Separation)) return false;
            Vector3 delta = WorldPoint(to - from);
            if (delta.sqrMagnitude < 1e-10f) return true;
            Vector3 root = WorldPoint(from);
            // Adult body including skin and the measured 0.715 U sparring sole.
            Vector3 a = root - Vector3.up * .175f, b = root + Vector3.up * .385f;
            const QueryTriggerInteraction ignore = QueryTriggerInteraction.Ignore;
            return !Physics.CheckCapsule(a, b, .54f, 1 << 6, ignore) &&
                !Physics.CapsuleCast(a, b, .54f, delta.normalized, delta.magnitude, 1 << 6, ignore) &&
                !Physics.CheckCapsule(a + delta, b + delta, .54f, 1 << 6, ignore);
        }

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
            health ??= new PilotHealth(hitCapacity, recoveryDelay, recoveryRate);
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
            ring?.Reset();
            HitsTaken = 0;
            spawn = transform.position;
            health.Reset();
            Suspend();
        }

        public void Suspend()
        {
            helper = null;
            observer = null;
            warned = alert = 0;
            foreach (var member in roster)
                if (member != null) member.Velocity = Vector3.zero;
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
                !enemy.TrainsWith(flight) || !Engaged(enemy) || enemy.IsSnared || enemy.IsStaggered || enemy.IsKnockedOut) return false;
            if (TryGetComponent(out SquadSupport support) && support.Restrained(target)) return false;
            if (group != null && (!group.Contains(enemy) || !arena.Contains(transform.position))) return false;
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
                var member = target.GetComponent<PracticeEnemy>();
                bool rotating = ring != null && (pressureEnabled || group != null);
                if (rotating && (lead == null || !arena.Contains(member.transform.position))) continue;
                if (!PartnerPressure.MayWarn(!rotating || member == lead, target == incoming, group == null && member.BreakingOut)) continue;
                float distance = (target.Aim.position - transform.position).sqrMagnitude;
                if (distance >= nearest) continue;
                nearest = distance;
                best = target;
            }
            return best;
        }

        internal void CallPartner(Targetable busy)
        {
            if (ring != null || helper != null) return;
            float nearest = PartnerPressure.AssistRange;
            foreach (var other in Targetable.Active)
            {
                if (other == busy || other.gameObject.scene != gameObject.scene ||
                    !other.TryGetComponent<PracticeEnemy>(out var partner) || !partner.isActiveAndEnabled ||
                    !partner.TrainsWith(flight) || !Engaged(partner) || partner.State != EnemyState.Open || partner.IsStaggered) continue;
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
            if (TryGetComponent(out SquadSupport support) && support.Restrained(actor)) return;
            if (!actor.isActiveAndEnabled || actor == incoming ||
                !actor.TryGetComponent<PracticeEnemy>(out var partner) || !partner.isActiveAndEnabled ||
                !partner.TrainsWith(flight) || !Engaged(partner) || partner.State != EnemyState.Open || partner.IsStaggered) return;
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
            Observe(Time.deltaTime * EnemyRate);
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
            if (Guard != GuardState.None) targeting.CancelCharge();

            if (ring == null) CloseIn(targeting.ActiveRecipient);
            else MoveRing(targeting.ActiveRecipient, Time.deltaTime * EnemyRate);
            Resolve(targeting, now, Guard, now < dodgeUntil);
        }

        private void Resolve(TargetLock targeting, double now, GuardState defense, bool dodging)
        {
            var source = window.Pending ? attacker : Nearest(targeting.ActiveRecipient);
            double recovery = group?.IsSwarm == true && roster.Count >= FruitSwarm.PressureCount
                ? FruitSwarm.Handoff : AttackWindow.Recovery;
            var outcome = window.Step(flight.EnemyTime, CanAttack(source),
                source == guarded ? defense : GuardState.None, dodging, recovery);
            if (outcome == AttackOutcome.None) return;
            if (outcome == AttackOutcome.Warning)
            {
                attacker = source;
                source.GetComponent<PracticeEnemy>().WindUp();
                AttackCue?.Invoke(source, ContactTime);
                return;
            }

            attacker = null;
            ring?.Pass(roster.Count);
            bool countered = outcome == AttackOutcome.Countered;
            if (countered) guard.RewardParry();
            if (source != null) source.GetComponent<PracticeEnemy>()?.FinishAttack(true, countered);
            if (outcome == AttackOutcome.Hit && TryGetComponent(out SquadSupport support) && support.Absorb(source))
                outcome = AttackOutcome.Blocked;
            if (outcome == AttackOutcome.Hit)
            {
                HitsTaken++;
                targeting.CancelCharge();
            }
            if (healthEnabled) health.Resolve(outcome);
            Resolved?.Invoke(source, outcome);
        }
    }
}
