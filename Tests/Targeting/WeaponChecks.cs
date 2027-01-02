using System;
using System.IO;
using System.Numerics;
using Flyboyz.Core;

internal static partial class Program
{
    private static void WeaponChecks()
    {
        foreach (Weapon slot in Enum.GetValues(typeof(Weapon)))
            Check(WeaponRow.For(slot).Id == slot, "equipment slot " + slot);
        var progress = new CampaignProgress();
        var kit = new WeaponKit(progress);
        Check(kit.Current == Weapon.Unarmed && !kit.Select(Weapon.Staff), "starts empty");
        Check(!kit.Teach(Weapon.Pebble) && !kit.Teach((Weapon)99), "no skipped or invalid lessons");
        string dir = Directory.CreateTempSubdirectory().FullName;
        try
        {
            string path = Path.Combine(dir, "campaign.save");
            ProgressFile.Save(path, progress);
            foreach (var id in new[] { Weapon.Staff, Weapon.Pebble, Weapon.Reel, Weapon.Needle, Weapon.Nunchucks })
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
                Check(strike.TakeContact(1.52 + row.HeavyContact) == "actor", "heavy connects");
            }
        }
        finally { Directory.Delete(dir, true); }

        var combo = new StrikeSequence<string>();
        combo.Start("foe", StrikeKind.Punch, true, 0, count: 2, weapon: Weapon.Needle);
        Check(combo.Clip == "NeedleThrust" && combo.TakeContact(.19) == null && combo.TakeContact(.20) == "foe", "needle thrust");
        combo.Start("foe", StrikeKind.Punch, true, 0, count: 2, weapon: Weapon.Nunchucks);
        Check(combo.Clip == "NunchuckFlurry", "flurry");
        foreach (double mark in new[] { .16, .30, .44 })
            Check(combo.TakeContact(mark - .001) == null && combo.TakeContact(mark) == "foe", "three separate marks");
        Check(combo.TakeContact(1) == null, "no fourth contact");
        combo.Start("foe", StrikeKind.Punch, true, 0, count: 2, weapon: Weapon.Nunchucks);
        Check(combo.TakeContact(1) == "foe" && combo.TakeContact(1) == "foe" && combo.TakeContact(1) == "foe" &&
            combo.TakeContact(1) == null, "late frame drains exactly three");
        Check(WeaponRow.For(Weapon.Reel).LightClip == "ReelFire" && WeaponRow.For(Weapon.Reel).Contact == .22, "reel cue");
        var staff = WeaponRow.For(Weapon.Staff);
        var pebble = WeaponRow.For(Weapon.Pebble);
        Vector3 aim = Vector3.UnitZ * 12;
        Check(staff.Sweeps(default, Vector3.UnitZ, -Vector3.UnitZ * 3, .3f) &&
            !staff.Sweeps(default, Vector3.UnitZ, Vector3.UnitZ * 5, .3f), "staff covers rear, bounded");
        Check(pebble.Sweeps(default, aim, aim + Vector3.UnitX, .3f) &&
            !pebble.Sweeps(default, aim, Vector3.UnitX, .3f) && pebble.Push(false) > 0 &&
            pebble.Push(true) > pebble.Push(false), "pebble area centred on impact");
        foreach (var weight in new[] { ReelWeight.Weak, ReelWeight.Equal, ReelWeight.Heavy })
        {
            var line = new FlyPaperReel();
            Check(line.Loaded && !line.Hook() && line.Snare(weight) && line.Active &&
                !line.Loaded && !line.Snare(weight), "only one tip per spool");
            line.Step(-aim, .1f, out var targetMove, out var tow);
            Check(targetMove == default && tow == default, "initial interruption");
            line.Step(-aim, .4f, out targetMove, out tow);
            if (weight == ReelWeight.Heavy)
                Check(tow.Z > 0 && targetMove.X != 0 && targetMove.Z == 0, "tow and unbalance");
            else
                Check(tow == default && targetMove.Z < 0 && (targetMove.Y < 0) == (weight == ReelWeight.Weak),
                    "drag light down or draw equal in");
            Check(line.Hook() && line.Loaded && !line.Hook(), "hook reloads exactly once");
            line.Step(Vector3.UnitX * 7, .25f, out targetMove, out tow);
            Check(tow == default && targetMove.X > 0, "no pilot travel to hook");
            line.Step(-aim, 0, out targetMove, out tow);
            Check(line.Active && tow == default && targetMove == default, "pause");
            line.Step(-aim, 10, out _, out tow);
            Check(!line.Active && tow == default, "hook expires");
            Check(line.Snare(weight), "retry");
            line.Step(Vector3.UnitZ, 8, out var close, out tow);
            Check(!line.Active && line.Loaded && close.Z == 0 && tow == default, "slack and timeout");
        }
    }
}
