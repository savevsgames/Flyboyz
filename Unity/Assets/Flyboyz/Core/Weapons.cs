using System;
using System.Numerics;

namespace Flyboyz.Core
{
    public enum Weapon { Unarmed = 1, Staff, Pebble, Reel }

    public sealed class WeaponRow
    {
        public readonly Weapon Id;
        public readonly string Lesson, LightClip, HeavyClip;
        public readonly float Reach, Sweep, Throw, Cost;
        public readonly double Contact, Recovery;
        public readonly int Bonus;
        private WeaponRow(Weapon id, string lesson, float reach, double contact, double recovery,
            int bonus, float sweep, float distance, float cost, string lightClip, string heavyClip)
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
        }

        // Unarmed inherits the existing chain and stance table. Weapon clips are
        // temporary project clips until the equipment-specific exports arrive.
        private static readonly WeaponRow[] Rows =
        {
            new WeaponRow(Weapon.Unarmed, null, 1.25f, 0, 0, 0, 0, HeavyStrike.Distance, HeavyStrike.Cost, null, null),
            new WeaponRow(Weapon.Staff, "event.jackpot.staff", 3.8f, .24, .20, 0, 3.8f, 6, .25f, "StrikeSpinKick", "HeavyKick"),
            new WeaponRow(Weapon.Pebble, "event.jackpot.pebble", 16, .32, .55, 0, 1.25f, 8, .30f, "ThrowAhead", "HeavyPunch"),
            new WeaponRow(Weapon.Reel, "event.jackpot.reel", 18, .22, .28, 0, 0, 0, .18f, "GrabReach", "HeavyPunch")
        };

        public static WeaponRow For(Weapon id) => Rows[(int)id - 1];
        public bool Sweeps(Vector3 pilot, Vector3 focus, Vector3 other, float radius) =>
            Sweep > 0 && Vector3.Distance(Id == Weapon.Staff ? pilot : focus, other) <= Sweep + radius;
        public int DamageBonus(StrikeKind kind, bool heavy) => Bonus +
            (heavy && Id == Weapon.Unarmed ? HeavyStrike.Bonus - (kind == StrikeKind.Kick ? 1 : 0) : 0);
        public float Push(bool heavy) => heavy ? Throw : Id == Weapon.Pebble ? Throw * .5f : 0;
    }

    public sealed class WeaponKit
    {
        private readonly CampaignProgress progress;
        public Weapon Current { get; private set; } = Weapon.Unarmed;
        public WeaponKit(CampaignProgress progress) => this.progress = progress ?? throw new ArgumentNullException(nameof(progress));

        public bool Learned(Weapon id) => id == Weapon.Unarmed ||
            (id >= Weapon.Staff && id <= Weapon.Reel && progress.HasSeen(WeaponRow.For(id).Lesson));

        // Each story beat supplies its exact lesson. Replays cannot unlock later gear.
        public bool Teach(Weapon id) => id >= Weapon.Staff && id <= Weapon.Reel &&
            Learned(id - 1) && progress.MarkOnce(WeaponRow.For(id).Lesson);

        public bool Select(Weapon id)
        {
            if (!Learned(id)) return false;
            Current = id;
            return true;
        }
    }
}
