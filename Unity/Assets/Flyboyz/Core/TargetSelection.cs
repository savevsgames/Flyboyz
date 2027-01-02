using System;
using System.Collections.Generic;
using System.Numerics;

namespace Flyboyz.Core
{
    public readonly struct TargetSample
    {
        public readonly Vector3 View; // Camera-local position, +Z forward
        public readonly float Distance; // Player to aim point
        public readonly bool Clear;

        public TargetSample(Vector3 view, float distance, bool clear)
        {
            View = view;
            Distance = distance;
            Clear = clear;
        }
    }

    public static class TargetSelection
    {
        public const float Acquire = 24, Retain = 30, Nearby = 5;
        private const float ConeCos = .9063078f; // 25 degrees
        private const float DirectionCos = .7071067f; // 45 degrees either side

        private static bool Eligible(TargetSample s, float range) =>
            s.Clear && s.Distance >= 0 && s.Distance <= range && s.View.LengthSquared() > 1e-8f;

        public static bool CanKeep(TargetSample s) => Eligible(s, Retain);

        private static Vector2 Screen(Vector3 v) => new Vector2(v.X, v.Y) / v.Z;

        // Indices refer to the caller's stable registration order for this frame.
        // click=false means Tab. A directional miss never redirects a strike.
        public static int Pick(IReadOnlyList<TargetSample> samples, int current, Vector2 move, bool click, bool freeAim = false)
        {
            if (current < 0 || current >= samples.Count || !CanKeep(samples[current])) current = -1;
            bool directional = current >= 0 && move.LengthSquared() > .04f;
            if (directional) move = Vector2.Normalize(move);
            if (click && current >= 0 && !directional)
            {
                if (!freeAim) return current;
                int aimed = Pick(samples, -1, default, true);
                return aimed >= 0 ? aimed : current;
            }

            Vector2 origin = current >= 0 && samples[current].View.Z > .001f
                ? Screen(samples[current].View) : Vector2.Zero;
            int best = -1, first = -1, next = -1;
            float score = float.NegativeInfinity;
            for (int i = 0; i < samples.Count; i++)
            {
                TargetSample s = samples[i];
                if (i == current || !Eligible(s, Acquire)) continue;
                if (!click && !directional)
                {
                    if (first < 0 || Earlier(samples, i, first)) first = i;
                    if ((current < 0 || Earlier(samples, current, i)) &&
                        (next < 0 || Earlier(samples, i, next))) next = i;
                    continue;
                }

                if (s.View.Z <= .001f) continue;
                float alignment;
                if (directional)
                {
                    Vector2 delta = Screen(s.View) - origin;
                    if (delta.LengthSquared() < .0001f) continue;
                    alignment = Vector2.Dot(Vector2.Normalize(delta), move);
                    if (alignment < DirectionCos) continue;
                }
                else
                {
                    alignment = s.View.Z / s.View.Length();
                    if (alignment < ConeCos) continue;
                }
                if (alignment > score || (alignment == score && best >= 0 && Earlier(samples, i, best)))
                {
                    best = i;
                    score = alignment;
                }
            }
            if (!click && !directional) return next >= 0 ? next : first >= 0 ? first : current;
            return best >= 0 ? best : current;
        }

        // Forgives a loose aim up close: the nearest creature within 45 degrees of the view, or -1.
        public static int Nearest(IReadOnlyList<TargetSample> samples)
        {
            int best = -1;
            for (int i = 0; i < samples.Count; i++)
            {
                TargetSample s = samples[i];
                if (Eligible(s, Nearby) && s.View.Z >= s.View.Length() * DirectionCos &&
                    (best < 0 || Earlier(samples, i, best))) best = i;
            }
            return best;
        }

        private static bool Earlier(IReadOnlyList<TargetSample> samples, int a, int b) =>
            samples[a].Distance < samples[b].Distance ||
            (samples[a].Distance == samples[b].Distance && a < b);
    }

    public enum StrikeKind { Punch, Kick }

    public sealed class StrikeChain
    {
        public const float Window = .8f;
        public int Count { get; private set; }
        private double last;

        public void Reset() => Count = 0;

        public StrikeKind Press(double seconds)
        {
            if (seconds < last || seconds - last > Window) Reset();
            last = seconds;
            Count++;
            return Count % 3 == 0 ? StrikeKind.Kick : StrikeKind.Punch;
        }
    }

    // One slot keeps the first early click and its intended creature across camera motion.
    public sealed class StrikeSequence<T> where T : class
    {
        public const double Recovery = .13;
        private T active, queued;
        public bool HasQueued => queued != null;
        // Remains the original recipient through the last contact, even after Tab.
        public T ActiveRecipient => active;
        private double contact, second, third, ready;
        public double FirstContact { get; private set; }
        public string Clip { get; private set; }
        public StrikeKind Kind { get; private set; }

        public WeaponRow Equipment { get; private set; } = WeaponRow.For(Weapon.Unarmed);
        private int queuedPress, currentPress, chainStep;
        private StrikeZone queuedZone;
        private bool waitingForTap;
        public float ChargeProgress { get; private set; }
        public StrikeZone Zone { get; private set; }
        public StrikeWeight Weight { get; private set; }
        public bool Charging { get; private set; }

        public void Queue(T target, int press = 0, StrikeZone zone = StrikeZone.None)
        {
            if (queued != null) return;
            queued = target;
            queuedPress = press;
            queuedZone = zone;
        }

        // Count from the original button edge, even if a queued attack starts later.
        // Defer the first floor jab while a held press can still become a charge.
        public bool Advance(double now, StrikeButton button, Func<bool> payHeavy = null, bool affordable = true)
        {
            waitingForTap = false;
            if (active == null || Equipment.HoldSeconds <= 0) return false;
            if (!Charging)
            {
                if (Weight != StrikeWeight.Light) return false;
                if (!button.Heavy(currentPress, now))
                {
                    waitingForTap = button.Held(currentPress);
                    return false;
                }
                if (!affordable)
                {
                    currentPress = 0;
                    return false;
                }
                Charging = true;
                Weight = StrikeWeight.Heavy;
                Clip = "HeavyHold";
                contact = ready = double.PositiveInfinity;
                second = third = 0;
            }
            double held = button.Duration(currentPress, now);
            if (button.Held(currentPress))
            {
                bool started = ChargeProgress == 0;
                ChargeProgress = (float)Math.Min(1, held / Equipment.HoldSeconds);
                return started;
            }

            Charging = false;
            ChargeProgress = 0;
            StrikeRow row = StrikeStyle.Select(Zone, Weight, chainStep);
            bool armed = Equipment.Id != Weapon.Unarmed;
            if (held + 1e-9 < Equipment.HoldSeconds || (payHeavy != null && !payHeavy()))
            {
                Clip = !armed && row.Clip == "HeavyKick" ? "HeavyKickMiss" : Equipment.MissClip;
                active = null;
                FirstContact = contact = double.PositiveInfinity;
                ready = now + StrikeButton.MissSeconds;
                return true;
            }
            Clip = armed ? Equipment.HeavyClip : row.Clip;
            FirstContact = contact = now + (armed ? Equipment.HeavyContact : row.Contact);
            ready = contact + (armed ? Equipment.Recovery : Recovery);
            return true;
        }
        public void CancelQueue() => queued = null;

        public void Reset()
        {
            active = queued = null;
            Clip = null;
            Charging = waitingForTap = false;
            ChargeProgress = 0;
            currentPress = queuedPress = 0;
            queuedZone = Zone = StrikeZone.None;
            ready = 0;
        }

        public T TakeContact(double now)
        {
            if (active == null || waitingForTap || now < contact) return null;
            T target = active;
            if (second > 0)
            {
                contact = second;
                second = third;
                third = 0;
                if (Equipment.Id == Weapon.Nunchucks) currentPress = 0; // a landed flurry cannot turn into a charge
            }
            else active = null;
            return target;
        }

        public T TakeReady(double now)
        {
            if (active != null || now < ready) return null;
            T target = queued;
            queued = null;
            currentPress = queuedPress;
            Zone = queuedZone;
            return target;
        }

        public void Start(T target, StrikeKind kind, bool near, double now,
            float elevation = 0, bool groundStance = false, int count = 1, Weapon weapon = Weapon.Unarmed)
        {
            Equipment = WeaponRow.For(weapon);
            chainStep = count;
            waitingForTap = false;
            ChargeProgress = 0;
            Charging = false;
            Weight = StrikeWeight.Light;
            Kind = kind;
            active = target;
            third = 0;
            if (weapon != Weapon.Unarmed)
            {
                bool alternate = Equipment.AlternateClip != null && count % 3 == 2;
                Clip = alternate ? Equipment.AlternateClip : Equipment.LightClip;
                FirstContact = contact = now + (alternate ? Equipment.AlternateContact : Equipment.Contact);
                second = alternate && Equipment.Second > 0 ? now + Equipment.Second : 0;
                third = alternate && Equipment.Third > 0 ? now + Equipment.Third : 0;
                ready = Math.Max(contact, Math.Max(second, third)) + Equipment.Recovery;
                return;
            }
            bool punch = kind == StrikeKind.Punch;
            double delay;
            // The floor takes priority over steep angles. A jab is one command with two contacts.
            if (groundStance)
                (Clip, delay) = punch ? ("StrikeGroundJab", .09) : ("StrikeGroundKick", .24);
            else if (elevation > 50)
                (Clip, delay) = punch ? ("StrikeUppercut", .38) : ("StrikeFlipKick", .34);
            else if (elevation < -50)
                (Clip, delay) = punch ? ("StrikeHammer", .42) : ("StrikeDiveStomp", .40);
            else if (near && Zone != StrikeZone.None)
            {
                var row = StrikeStyle.Select(Zone, Weight, count);
                (Clip, delay) = (row.Clip, row.Contact);
            }
            else if (near)
                (Clip, delay) = punch ? ("StrikePunch", .18) : ("StrikeSide", .20);
            else
                (Clip, delay) = punch ? ("StrikeDashPunch", .34) : ("StrikeFlyingKick", .36);
            FirstContact = contact = now + delay;
            second = groundStance && punch ? now + .25 : 0;
            ready = Math.Max(contact, second) + Recovery;
        }
    }
}
