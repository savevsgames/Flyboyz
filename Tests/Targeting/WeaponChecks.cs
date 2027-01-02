using System;
using System.IO;
using System.Numerics;
using Flyboyz.Core;

internal static partial class Program
{
    private static void WeaponChecks()
    {
        var progress = new CampaignProgress();
        var kit = new WeaponKit(progress);
        Check(kit.Current == Weapon.Unarmed && !kit.Select(Weapon.Staff), "starts empty");
        Check(!kit.Teach(Weapon.Pebble) && !kit.Teach((Weapon)99), "no skipped or invalid lessons");
        string dir = Directory.CreateTempSubdirectory().FullName;
        try
        {
            string path = Path.Combine(dir, "campaign.save");
            ProgressFile.Save(path, progress);
            foreach (var id in new[] { Weapon.Staff, Weapon.Pebble, Weapon.Grapple })
            {
                Check(kit.Teach(id) && !kit.Teach(id), "lesson is idempotent");
                ProgressFile.Save(path, progress);
                progress = ProgressFile.Load(path);
                kit = new WeaponKit(progress);
                Check(kit.Select(id) && kit.Current == id && !kit.Select(id + 1) && kit.Current == id, "reload unlocks");
                var row = WeaponRow.For(id);
                var strike = new StrikeSequence<string>();
                var button = new StrikeButton();
                button.Sample(1, true, true);
                strike.Queue("actor", button.Generation);
                Check(strike.TakeReady(1) == "actor", "select actor");
                strike.Start("actor", StrikeKind.Punch, true, 1, weapon: id);
                Check(strike.FirstContact == 1 + row.Contact && strike.Clip == row.LightClip, "weapon timing");
                Check(kit.Select(Weapon.Unarmed) && strike.Equipment.Id == id, "switch cannot change current impact");
                var stamina = new FlightStamina();
                Check(strike.Advance(1.16, button, () => stamina.TrySpend(strike.Equipment.Cost, BoostTuning.Default)),
                    "pay for heavy");
                button.Sample(1.20, false, false);
                Check(strike.Advance(1.52, button) && strike.Clip == row.HeavyClip &&
                    Math.Abs(stamina.Value - (1 - row.Cost)) < .0001, "row heavy");
                Check(strike.TakeContact(1.52 + row.Contact) == "actor", "heavy connects");
            }
        }
        finally { Directory.Delete(dir, true); }

        var staff = WeaponRow.For(Weapon.Staff);
        var pebble = WeaponRow.For(Weapon.Pebble);
        Vector3 aim = Vector3.UnitZ * 12;
        Check(staff.Sweeps(default, Vector3.UnitZ, -Vector3.UnitZ * 3, .3f) &&
            !staff.Sweeps(default, Vector3.UnitZ, Vector3.UnitZ * 5, .3f), "staff covers rear, bounded");
        Check(pebble.Sweeps(default, aim, aim + Vector3.UnitX, .3f) &&
            !pebble.Sweeps(default, aim, Vector3.UnitX, .3f) && pebble.Push(false) > 0 &&
            pebble.Push(true) > pebble.Push(false), "pebble area centred on impact");
        Check(StrikeApproach.TryGrapple(aim, 1, out var plan) && plan.Offset(1) == Vector3.Zero &&
            Math.Abs(plan.Offset(plan.Contact).Z - 10.15f) < .001f, "grapple stops short");
        Check(!StrikeApproach.TryGrapple(aim * 2, 1, out _) && !StrikeApproach.TryGrapple(default, 1, out _),
            "anchor outside reach");
        Check(WeaponRow.For(Weapon.Grapple).Pull(1) == 0 && WeaponRow.For(Weapon.Grapple).Pull(10) < 10,
            "pull keeps space");
    }
}
