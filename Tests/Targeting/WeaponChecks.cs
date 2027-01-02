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
                if (id == Weapon.Reel)
                {
                    Check(!strike.Advance(1.16, button) && strike.TakeContact(1.22) == "actor" && !strike.Charging, "reel fires directly");
                    continue;
                }
                bool Pay() => stamina.TrySpend(strike.Equipment.Cost, BoostTuning.Default);
                Check(strike.Advance(1.16, button, Pay) && stamina.Value == 1, "start without spending");
                double release = 1 + row.HoldSeconds;
                button.Sample(release, false, false);
                Check(strike.Advance(release, button, Pay) && strike.Clip == row.HeavyClip &&
                    Math.Abs(stamina.Value - (1 - row.Cost)) < .0001, "row heavy");
                Check(strike.TakeContact(release + row.HeavyContact) == "actor", "heavy connects");
            }
        }
        finally { Directory.Delete(dir, true); }

        foreach (var (weapon, count, seconds, miss) in new[] {
            (Weapon.Unarmed,1,1d,"HeavyMiss"), (Weapon.Unarmed,3,1d,"HeavyKickMiss"),
            (Weapon.Staff,1,1.2,"StaffMiss"), (Weapon.Needle,1,1d,"NeedleMiss"),
            (Weapon.Nunchucks,2,1.2,"NunchuckMiss"), (Weapon.Pebble,1,1.5,"PebbleMiss") })
        {
            foreach (int hz in new[] { 30,60,144 })
            foreach (int scenario in new[] { 0,1,2,3 })
            {
                var s = new StrikeSequence<string>();
                var press = new StrikeButton();
                int payments = 0;
                bool Pay() { payments++; return scenario != 3; }
                press.Sample(0,true,true);
                s.Queue("one",press.Generation);
                s.TakeReady(0);
                s.Start("one",count == 3 ? StrikeKind.Kick : StrikeKind.Punch,true,0,count:count,weapon:weapon);
                double end = scenario == 0 ? seconds - .001 : seconds;
                float last = 0;
                for (int frame = 1; frame < end * hz; frame++)
                {
                    double now = (double)frame / hz;
                    s.Advance(now,press,Pay);
                    Check(s.ChargeProgress >= last && s.ChargeProgress <= 1 && s.TakeContact(now) == null &&
                        payments == 0, "monotonic charge with no spend or contact");
                    if (now >= .16) Check(s.Clip == "HeavyHold" && Math.Abs(s.ChargeProgress - now / seconds) < .00001, "player clock");
                    last = s.ChargeProgress;
                }
                if (scenario == 2) s.Reset();
                press.Sample(end,false,false);
                bool announced = s.Advance(end + .05,press,Pay);
                Check(!s.Charging && s.ChargeProgress == 0, "meter clears");
                if (scenario == 2) Check(!announced && s.Clip == null && payments == 0, "interrupted");
                else if (scenario == 1) Check(announced && payments == 1 && s.TakeContact(4) == "one", "exact release");
                else Check(announced && s.Clip == miss && payments == (scenario == 3 ? 1 : 0), "miss clip");
                Check(s.TakeContact(5) == null, "no phantom hit");
            }
        }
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
        var sticks = WeaponRow.For(Weapon.Nunchucks);
        foreach (var row in new[] { pebble, sticks })
        {
            var moth = new PracticeHealth();
            var pressure = new PartnerPressure();
            double gap = row.Contact + row.Recovery;
            Check(gap <= .5, "a light follow-up fits within a warning");
            for (int i = 0; i < 2; i++)
            {
                Check(moth.Apply(StrikeKind.Punch, i * gap, row.DamageBonus(StrikeKind.Punch, false)) &&
                    moth.Remaining == 2 - i * 2, "two ordinary hits to drop a moth");
                Check(moth.KnockedOut || !pressure.Record(i * gap), "no breakout before KO");
            }
        }
        Check(pebble.Sweeps(default, aim, aim + Vector3.UnitX * 4, .75f) &&
            !pebble.Sweeps(default, aim, aim + Vector3.UnitX * 4.6f, .75f), "wider pebble burst still bounded");
        // F3's twelve flies orbit at 3.84 U with .75 U target radius.
        const float orbit = 3.84f;
        int caught = 0;
        for (int i = 0; i < 12; i++)
        {
            float angle = i * MathF.PI / 6;
            var at = new Vector3(MathF.Sin(angle), 0, MathF.Cos(angle)) * orbit;
            if (sticks.Sweeps(default, Vector3.UnitZ * orbit, at, .75f)) caught++;
        }
        Check(sticks.Reach + .75f >= orbit && caught == 3, "whip reaches the nearest trio in a full swarm");
        Check(sticks.Sweeps(default, -Vector3.UnitY, new Vector3(1,-2,0), .75f) &&
            !sticks.Sweeps(default, -Vector3.UnitY, Vector3.UnitY, .75f) &&
            !sticks.Sweeps(default, -Vector3.UnitY, -Vector3.UnitY * 4, .75f) &&
            !sticks.Sweeps(default, default, Vector3.UnitZ, .75f), "dive cone excludes rear and out-of-reach targets");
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
