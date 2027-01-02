using System;
using System.Collections.Generic;
using Flyboyz.Core;
using UnityEngine;
using V2 = System.Numerics.Vector2;
using V3 = System.Numerics.Vector3;

namespace Flyboyz.Runtime
{
    public enum ContactCheck { Delivered, Unavailable, OutOfReach, BodyBlocked, ViewBlocked }

    [DisallowMultipleComponent]
    public sealed class TargetLock : MonoBehaviour
    {
        private const int World = 1 << 6;
        private readonly List<TargetSample> samples = new List<TargetSample>();
        private readonly List<Targetable> targets = new List<Targetable>();
        private readonly StrikeChain chain = new StrikeChain();

        private readonly StrikeSequence<Targetable> strikes = new StrikeSequence<Targetable>();
        // A held wind-up must not suppress the opponent's warning or movement.
        internal Targetable ActiveRecipient => strikes.Charging ? null : strikes.ActiveRecipient;
        private readonly StrikeButton button = new StrikeButton();
        private bool strikeDown;
        public StrikeZone AimZone { get; private set; }
        public StrikeWeight Weight => strikes.Weight;

        // Presentation supplies the held action states before ReadInput, never raw keys.
        public void SetCombatInput(bool slowTime, bool strikeHeld, StrikeZone selected)
        {
            strikeDown = strikeHeld;
            if (pilot == null) return;
            pilot.Clock.Set(Time.timeAsDouble, slowTime, Current != null && Current.isActiveAndEnabled, pilot.CanBoost);
            AimZone = StrikeStyle.Aim(pilot.Clock.Active, selected);
        }

        internal Weapon WeaponSlot { get; set; } = Weapon.Unarmed;
        private bool PayHeavy() => pilot != null && pilot.TrySpendStamina(strikes.Equipment.Cost);
        private readonly List<Targetable> sweep = new List<Targetable>();

        private FlyPaperLine reel;
        public FlyPaperLine ActiveLine => WeaponSlot == Weapon.Reel && reel && !reel.Loaded ? reel : null;
        public event Action<Vector3> ReelHooked;
        private void Impact(Targetable contact)
        {
            WeaponRow row = strikes.Equipment;
            if (row.Id == Weapon.Reel)
            {
                if (pilot && (reel == null || reel.Loaded) && pilot.TryGetComponent(out MountainLift lift) && lift.Accepts(contact))
                {
                    reel = FlyPaperLine.Fire(pilot, contact);
                    lift.Attach(reel);
                    return;
                }
                var walker = contact.GetComponentInParent<PracticeWalker>();
                if (walker != null && pilot != null && (reel == null || reel.Loaded))
                {
                    reel = FlyPaperLine.Fire(pilot, contact);
                    walker.Attach(reel);
                    return;
                }
                if (pilot != null && (reel == null || reel.Loaded) &&
                    contact.TryGetComponent<PracticeEnemy>(out var enemy) && enemy.TrainsWith(pilot) &&
                    !enemy.IsSnared && enemy.isActiveAndEnabled && !enemy.IsKnockedOut)
                    reel = FlyPaperLine.Fire(pilot, enemy);
                return;
            }
            Vector3 from = transform.position, focus = contact.Aim.position;
            sweep.Clear();
            if (row.Sweep > 0)
            {
                foreach (var target in Targetable.Active)
                {
                    if (target == contact || target.gameObject.scene != gameObject.scene) continue;
                    if (!target.LessonTarget && (!target.TryGetComponent<PracticeEnemy>(out var other) ||
                        !other.isActiveAndEnabled || !other.TrainsWith(pilot))) continue;
                    var point = target.Aim.position;
                    if (row.Sweeps(new V3(from.x,from.y,from.z), new V3(focus.x,focus.y,focus.z),
                        new V3(point.x,point.y,point.z), target.Radius) && Visible(from, point) &&
                        (row.Id != Weapon.Pebble || Visible(focus, point))) sweep.Add(target);
                }
            }
            contact.ReceiveWeapon(strikes.Kind, from, strikes.Zone, strikes.Weight, row);
            foreach (var target in sweep)
                if (target != null && target.isActiveAndEnabled)
                    target.ReceiveWeapon(strikes.Kind, from, StrikeZone.None, strikes.Weight, row);
        }

        private void AdvanceCharge(double now)
        {
            var actor = strikes.ActiveRecipient;
            if (actor == null || !actor.isActiveAndEnabled)
            {
                if (strikes.Charging) InterruptStrike();
                return;
            }
            bool affordable = pilot != null && pilot.Stamina + 1e-7f >= strikes.Equipment.Cost;
            if (!strikes.Advance(now, button, PayHeavy, affordable)) return;
            if (pilot != null)
            {
                pilot.CancelApproach();
                pilot.HoldForCharge = strikes.Charging;
                if (!strikes.Charging && strikes.ActiveRecipient != null && strikes.Equipment.Id == Weapon.Unarmed) pilot.Approach(actor, strikes.Clip, now, strikes.FirstContact);
            }
            StrikeRequested?.Invoke(actor, strikes.Kind, chain.Count);
        }

        public float ChargeProgress => strikes.ChargeProgress;
        internal void CancelCharge()
        {
            if (strikes.Charging) InterruptStrike();
        }

        public string StrikeClip => strikes.Clip;
        public Targetable Current { get; private set; }
        public Targetable Candidate { get; private set; }
        // What a lock press would take now. Null under a lock, or with nothing to take.
        public Targetable Lockable { get; private set; }
        private bool lockNext; // The queued strike was pressed under a lock, so the lock moves with it.
        public event Action<Targetable> TargetChanged;
        public event Action<Targetable, StrikeKind, int> StrikeRequested;

        private FlightController pilot;
        private void Awake() => pilot = GetComponent<FlightController>();

        private void OnEnable()
        {
            if (pilot != null) pilot.PoseReset += Clear;
        }

        private void OnDisable()
        {
            if (pilot != null) pilot.PoseReset -= Clear;
            Clear();
        }

        public void Clear()
        {
            SetCombatInput(false, false, StrikeZone.None);
            Candidate = Lockable = null;
            InterruptStrike();
            SetCurrent(null);
        }

        internal void InterruptStrike()
        {
            lockNext = false;
            if (pilot != null)
            {
                pilot.HoldForCharge = false;
                pilot.CancelApproach();
            }
            chain.Reset();
            strikes.Reset();
        }

        private void SetCurrent(Targetable target)
        {
            // A destroyed Unity object compares equal to null. Still signal the release.
            if (ReferenceEquals(Current, target)) return;
            if (target == null) SetCombatInput(false, false, StrikeZone.None);
            Current = target;
            TargetChanged?.Invoke(target);
        }

        private static bool Visible(Vector3 from, Vector3 to) =>
            !Physics.Linecast(from, to, World, QueryTriggerInteraction.Ignore);

        // Capture before dispatch. A listener may move or retire the recipient.
        // Delivered includes a block or parry. Counts last for this component's lifetime.
        public int DroppedContacts { get; private set; }
        public (ContactCheck Check, string Clip, float Click, float Start, float Contact) LastContact { get; private set; }
        private float queuedDistance, startedClick, startDistance;

        private ContactCheck CheckContact(Targetable target, Transform view, out float distance)
        {
            distance = float.NaN;
            if (target == null || !target.isActiveAndEnabled || target.gameObject.scene != gameObject.scene ||
                target.transform.IsChildOf(transform)) return ContactCheck.Unavailable;
            Vector3 aim = target.Aim.position;
            distance = Vector3.Distance(transform.position, aim);
            if (!(distance <= target.Radius + strikes.Equipment.Reach)) return ContactCheck.OutOfReach;
            if (!Visible(transform.position, aim)) return ContactCheck.BodyBlocked;
            return Visible(view.position, aim) ? ContactCheck.Delivered : ContactCheck.ViewBlocked;
        }

        // Called once per input frame. Both camera and actor must have a clear line.
        public void ReadInput(Transform view, Vector2 move, bool strike, bool cycle, bool freeAim = false,
            bool groundStance = false, bool lockOn = false)
        {
            if (!isActiveAndEnabled) return;
            double now = Time.timeAsDouble;
            button.Sample(now, strike, strikeDown);
            AdvanceCharge(now);
            // Resolve before scanning. A hit listener may disable a creature or reset the player.
            // Drain both jab contacts if a slow frame crossed both marks.
            Targetable contact;
            while (!ReferenceEquals(contact = strikes.TakeContact(now), null))
            {
                var check = CheckContact(contact, view, out float distance);
                LastContact = (check, strikes.Clip, startedClick, startDistance, distance);
                if (check == ContactCheck.Delivered) Impact(contact);
                else DroppedContacts++;
                AdvanceCharge(now);
                if (!isActiveAndEnabled) return;
            }
            targets.Clear();
            samples.Clear();
            int current = -1;
            Quaternion toView = Quaternion.Inverse(view.rotation);
            foreach (Targetable target in Targetable.Active)
            {
                if (target == null || !target.isActiveAndEnabled || target.transform.IsChildOf(transform) ||
                    target.gameObject.scene != gameObject.scene) continue;
                Vector3 aim = target.Aim.position;
                float distance = Vector3.Distance(transform.position, aim);
                if (distance > TargetSelection.Retain) continue;
                Vector3 local = toView * (aim - view.position);
                var sample = new TargetSample(new V3(local.x, local.y, local.z), distance,
                    Visible(transform.position, aim) && Visible(view.position, aim));
                if (target == Current && TargetSelection.CanKeep(sample)) current = targets.Count;
                targets.Add(target);
                samples.Add(sample);
            }

            // A defeated creature can disappear on contact. Preserve recovery and a queued redirect.
            if (current == -1 && !ReferenceEquals(Current, null))
            {
                if (Current == null || !Current.isActiveAndEnabled) SetCurrent(null);
                else Clear();
            }
            var held = new V2(move.x, move.y);
            int lockable = current < 0 ? TargetSelection.Pick(samples, -1, default, true) : -1;
            if (lockable < 0 && current < 0) lockable = TargetSelection.Nearest(samples);
            Lockable = lockable < 0 ? null : targets[lockable];
            if (lockOn && Lockable != null)
            {
                strikes.CancelQueue();
                lockNext = false;
                SetCurrent(Lockable);
                current = lockable;
            }
            // Under a lock the same button defends. Signal again, so a camera the player turned away looks back.
            else if (lockOn && current >= 0 && freeAim) TargetChanged?.Invoke(Current);
            int click = TargetSelection.Pick(samples, current, held, true, freeAim && !lockOn);
            if (click < 0) click = lockable;
            Candidate = click < 0 ? null : targets[click];
            if (strike && WeaponSlot == Weapon.Reel && reel != null && !reel.Loaded)
            {
                if (reel.Passive) reel.Release();
                else if (reel.TryHook(Candidate, view)) ReelHooked?.Invoke(view.forward);
                strikes.CancelQueue();
                return;
            }
            if (strike && Candidate != null)
            {
                if (!strikes.HasQueued) queuedDistance = samples[click].Distance;
                strikes.Queue(Candidate, button.Generation, Candidate == Current ? AimZone : StrikeZone.None);
                lockNext |= Current != null;
            }
            if (cycle && !strike)
            {
                strikes.CancelQueue();
                lockNext = false;
                int next = TargetSelection.Pick(samples, current, held, false);
                SetCurrent(next < 0 ? null : targets[next]);
                int preview = TargetSelection.Pick(samples, next, held, true);
                Candidate = preview < 0 ? null : targets[preview];
            }

            Targetable recipient = strikes.TakeReady(now);
            if (ReferenceEquals(recipient, null)) return;
            bool moveLock = lockNext;
            lockNext = false;
            if (recipient == null) return;
            int index = targets.IndexOf(recipient);
            if (index < 0 || !TargetSelection.CanKeep(samples[index]) ||
                (recipient != Current && samples[index].Distance > TargetSelection.Acquire)) return;
            // Without a lock the strike still lands, but the camera stays with the player.
            if (moveLock) SetCurrent(recipient);
            if ((moveLock && Current != recipient) || !isActiveAndEnabled || recipient == null || !recipient.isActiveAndEnabled) return;
            StrikeKind kind = chain.Press(now);
            Vector3 delta = recipient.Aim.position - transform.position;
            float elevation = Mathf.Atan2(delta.y, new Vector2(delta.x, delta.z).magnitude) * Mathf.Rad2Deg;
            startedClick = queuedDistance;
            startDistance = delta.magnitude;
            strikes.Start(recipient, kind, InReach(recipient), now, elevation, groundStance, chain.Count, WeaponSlot);
            if (pilot != null && WeaponSlot == Weapon.Unarmed) pilot.Approach(recipient, strikes.Clip, now, strikes.FirstContact);
            StrikeRequested?.Invoke(recipient, kind, chain.Count);
        }

        // Would a strike started here connect? Partners add the assisted approach. Marks only, never a rule.
        public bool CanReach(Targetable target) => InReach(target) ||
            (WeaponSlot == Weapon.Unarmed && target.TryGetComponent<PracticeEnemy>(out var enemy) && enemy.isActiveAndEnabled &&
                Vector3.Distance(transform.position, target.Aim.position) <= StrikeApproach.Range);

        private bool InReach(Targetable target, WeaponRow row = null) =>
            Vector3.Distance(transform.position, target.Aim.position) <= target.Radius + (row ?? WeaponRow.For(WeaponSlot)).Reach;
    }
}
