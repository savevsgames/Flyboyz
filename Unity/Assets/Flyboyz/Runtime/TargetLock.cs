using System;
using System.Collections.Generic;
using Flyboyz.Core;
using UnityEngine;
using V2 = System.Numerics.Vector2;
using V3 = System.Numerics.Vector3;

namespace Flyboyz.Runtime
{
    [DisallowMultipleComponent]
    public sealed class TargetLock : MonoBehaviour
    {
        private const int World = 1 << 6;
        private readonly List<TargetSample> samples = new List<TargetSample>();
        private readonly List<Targetable> targets = new List<Targetable>();
        private readonly StrikeChain chain = new StrikeChain();

        private readonly StrikeSequence<Targetable> strikes = new StrikeSequence<Targetable>();
        internal Targetable ActiveRecipient => strikes.ActiveRecipient;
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

        private bool PayHeavy() => pilot != null && pilot.TrySpendStamina(HeavyStrike.Cost);

        private void AdvanceCharge(double now)
        {
            var actor = strikes.ActiveRecipient;
            if (actor == null || !actor.isActiveAndEnabled)
            {
                if (strikes.Charging) InterruptStrike();
                return;
            }
            if (!strikes.Advance(now, button, PayHeavy)) return;
            if (pilot != null)
            {
                pilot.CancelApproach();
                if (!strikes.Charging) pilot.Approach(actor, strikes.Clip, now, strikes.FirstContact);
            }
            StrikeRequested?.Invoke(actor, strikes.Kind, chain.Count);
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

        private void OnDisable() => Clear();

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
            if (pilot != null) pilot.CancelApproach();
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
                if (contact != null && contact.isActiveAndEnabled && contact.gameObject.scene == gameObject.scene &&
                    !contact.transform.IsChildOf(transform) && InReach(contact) &&
                    Visible(transform.position, contact.Aim.position) && Visible(view.position, contact.Aim.position))
                    contact.Receive(strikes.Kind, transform.position, strikes.Zone, strikes.Weight);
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
            if (strike && Candidate != null)
            {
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
            strikes.Start(recipient, kind, InReach(recipient), now, elevation, groundStance, chain.Count);
            if (pilot != null) pilot.Approach(recipient, strikes.Clip, now, strikes.FirstContact);
            StrikeRequested?.Invoke(recipient, kind, chain.Count);
        }

        // Would a strike started here connect? Partners add the assisted approach. Marks only, never a rule.
        public bool CanReach(Targetable target) => InReach(target) ||
            (target.TryGetComponent<PracticeEnemy>(out var enemy) && enemy.isActiveAndEnabled &&
                Vector3.Distance(transform.position, target.Aim.position) <= StrikeApproach.Range);

        private bool InReach(Targetable target) =>
            Vector3.Distance(transform.position, target.Aim.position) <= target.Radius + 1.25f;
    }
}
