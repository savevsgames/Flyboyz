using System;
using System.Numerics;

namespace Flyboyz.Core
{
    public enum Weapon { Unarmed = 1, Staff, Pebble, Reel, Needle, Nunchucks }

    public sealed class WeaponRow
    {
        public readonly Weapon Id;
        public readonly string Lesson, LightClip, HeavyClip;
        public readonly float Reach, Sweep, Throw, Cost;
        public readonly double HoldSeconds;
        public readonly string MissClip;
        public readonly double Contact, Recovery, HeavyContact, AlternateContact, Second, Third;
        public readonly string AlternateClip;
        public readonly int Bonus;
        private WeaponRow(Weapon id, string lesson, float reach, double contact, double recovery,
            int bonus, float sweep, float distance, float cost, string lightClip, string heavyClip, double holdSeconds, string missClip,
            double heavyContact = 0, string alternate = null, double alternateContact = 0, double second = 0, double third = 0)
        {
            Id = id;
            Lesson = lesson;
            Reach = reach;
            Contact = contact;
            Recovery = recovery;
            Bonus = bonus;
            Sweep = sweep;
            Throw = distance;
            Cost = cost;
            LightClip = lightClip;
            HeavyClip = heavyClip;
            HoldSeconds = holdSeconds;
            MissClip = missClip;
            HeavyContact = heavyContact > 0 ? heavyContact : contact;
            AlternateClip = alternate;
            AlternateContact = alternateContact;
            Second = second;
            Third = third;
        }

        // Unarmed inherits the existing chain and stance table. Each weapon clip lands
        // at its row's Contact, so change the two together.
        private static readonly WeaponRow[] Rows =
        {
            new WeaponRow(Weapon.Unarmed, null, 1.25f, 0, 0, 0, 0, HeavyStrike.Distance, HeavyStrike.Cost, null, null, 1, "HeavyMiss"),
            new WeaponRow(Weapon.Staff, "event.jackpot.staff", 3.8f, .24, .20, 0, 3.8f, 6, .25f, "StaffSweep", "StaffSlam", 1.2, "StaffMiss"),
            new WeaponRow(Weapon.Pebble, "event.jackpot.pebble", 16, .32, .18, 1, 3.75f, 8, .30f, "PebbleThrow", "PebbleSlam", 1.5, "PebbleMiss"),
            new WeaponRow(Weapon.Reel, "event.jackpot.reel", 18, .22, .28, 0, 0, 0, .18f, "ReelFire", "ReelFire", 0, null),
            new WeaponRow(Weapon.Needle, "event.jackpot.needle", 2.4f, .18, .15, 0, 0, 5, .22f,
                "NeedleSlash", "NeedleCleave", 1, "NeedleMiss", .20, "NeedleThrust", .20),
            new WeaponRow(Weapon.Nunchucks, "event.jackpot.nunchucks", 3.2f, .16, .13, 1, 3.2f, 5, .24f,
                "NunchuckWhip", "NunchuckSmash", 1.2, "NunchuckMiss", .20, "NunchuckFlurry", .16, .30, .44)
        };

        public static WeaponRow For(Weapon id) => Rows[(int)id - 1];
        public bool Sweeps(Vector3 pilot, Vector3 focus, Vector3 other, float radius)
        {
            Vector3 offset = other - (Id == Weapon.Pebble ? focus : pilot);
            if (Sweep <= 0 || offset.LengthSquared() > (Sweep + radius) * (Sweep + radius)) return false;
            if (Id != Weapon.Nunchucks) return true;

            // A 90-degree cone around the actual strike, including dives. Only
            // the staff protects the whole ring when a flanker gets behind us.
            Vector3 aim = focus - pilot;
            float along = Vector3.Dot(aim, offset);
            return along > 0 && 2 * along * along >= aim.LengthSquared() * offset.LengthSquared();
        }
        public int DamageBonus(StrikeKind kind, bool heavy) => Bonus +
            (heavy && Id == Weapon.Unarmed ? HeavyStrike.Bonus - (kind == StrikeKind.Kick ? 1 : 0) : 0);
        public float Push(bool heavy) => heavy ? Throw : Id == Weapon.Pebble ? 3 : 0;
    }

    public sealed class WeaponKit
    {
        private readonly CampaignProgress progress;
        public Weapon Current { get; private set; } = Weapon.Unarmed;
        public WeaponKit(CampaignProgress progress) => this.progress = progress ?? throw new ArgumentNullException(nameof(progress));

        public bool Learned(Weapon id) => id == Weapon.Unarmed ||
            (id >= Weapon.Staff && id <= Weapon.Nunchucks && progress.HasSeen(WeaponRow.For(id).Lesson));

        // Each story beat supplies its exact lesson. Replays cannot unlock later gear.
        public bool Teach(Weapon id) => id >= Weapon.Staff && id <= Weapon.Nunchucks &&
            Learned(id - 1) && progress.MarkOnce(WeaponRow.For(id).Lesson);

        public bool Select(Weapon id)
        {
            if (!Learned(id)) return false;
            Current = id;
            return true;
        }
    }
}
