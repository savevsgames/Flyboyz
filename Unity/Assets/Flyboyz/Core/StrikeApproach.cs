using System;
using System.Numerics;

namespace Flyboyz.Core
{
    // A committed line to a stationary target, never a pursuit or a teleport.
    public readonly struct StrikeApproach
    {
        public const float Range = 10.15f;
        private readonly Vector3 travel;
        private readonly double start, finish;
        public readonly double Contact;

        private StrikeApproach(Vector3 travel, double start, double finish, double contact)
        {
            this.travel = travel;
            this.start = start;
            this.finish = finish;
            Contact = contact;
        }

        public static bool TryPlan(Vector3 delta, float radius, string clip, double now,
            double contact, float tick, out StrikeApproach plan)
        {
            plan = default;
            double windup;
            bool floor = false;
            switch (clip)
            {
                case "HeavyPunch": windup = .04; break;
                case "HeavyKick": windup = .12; break;
                case "StrikeDashPunch":
                case "StrikeFlyingKick":
                case "StrikeDiveStomp": windup = .10; break;
                case "StrikeUppercut":
                case "StrikeFlipKick": windup = .12; break;
                case "StrikeHammer": windup = .06; break;
                case "StrikeGroundJab": windup = 0; floor = true; break;
                case "StrikeGroundKick": windup = .04; floor = true; break;
                default: return false;
            }
            float distance = delta.Length();
            if (!(distance > radius + 1.25f && distance <= Range && radius > 0 && tick > 0)) return false;
            // Finish one physics tick early so Update can resolve on the first frame at contact.
            double end = contact - tick;
            if (clip == "StrikeHammer") end = Math.Min(end, now + .40);
            double duration = end - now - windup;
            if (!(duration > 0)) return false;
            if (floor)
            {
                if (Math.Abs(delta.Y) > radius) return false;
                delta.Y = 0;
                distance = delta.Length();
            }
            float amount = distance - radius - .55f;
            if (amount <= 0 || (floor && amount > duration * 24)) return false;
            plan = new StrikeApproach(delta * (amount / distance), now + windup, end, contact);
            return true;
        }

        public static bool TryGrapple(Vector3 delta, double now, out StrikeApproach plan)
        {
            plan = default;
            float length = delta.Length();
            if (!(length > 1.85f && length <= WeaponRow.For(Weapon.Grapple).Reach)) return false;
            var travel = delta * ((length - 1.85f) / length);
            double end = now + Math.Max(.12, travel.Length() / 24);
            plan = new StrikeApproach(travel, now, end, end);
            return true;
        }

        public Vector3 Offset(double time)
        {
            float t = (float)Math.Clamp((time - start) / (finish - start), 0, 1);
            return travel * (t * t * (3 - 2 * t));
        }
    }
}
