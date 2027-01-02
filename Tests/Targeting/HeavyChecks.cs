using System;
using System.Numerics;
using Flyboyz.Core;

internal static partial class Program
{
    private static void HeavyChecks()
    {
        var stamina = new FlightStamina();
        var tuning = BoostTuning.Default;
        var button = new StrikeButton();
        var strike = new StrikeSequence<string>();
        int attempts = 0;
        bool Pay() { ++attempts; return stamina.TrySpend(HeavyStrike.Cost, tuning, HeavyStrike.RefillDelay); }
        for (int i = 0; i < 4; ++i)
        {
            double start = i * 2;
            button.Sample(start, true, true);
            strike.Queue("body", button.Generation);
            Check(strike.TakeReady(start) == "body", "next strike");
            strike.Start("body", StrikeKind.Punch, true, start);
            bool funded = stamina.Value + 1e-7 >= HeavyStrike.Cost;
            Check(strike.Advance(start + .16, button, Pay, funded) == (i < 3), "funded charge");
            Check(!strike.Advance(start + .75, button, Pay) && attempts == i, "no charge debit");
            button.Sample(start + 1, false, false);
            Check(strike.Advance(start + 1, button, Pay) == (i < 3), "release or stay light");
            Check(strike.Weight == (i < 3 ? StrikeWeight.Heavy : StrikeWeight.Light), "empty fallback");
            Check(strike.TakeContact(start + 1.21) == "body" && strike.TakeContact(start + 1.25) == null, "single contact");
        }
        Check(stamina.Value == 0 && !stamina.Available, "heavy empties boost and focus");
        stamina.Step(false, tuning, 1.5f);
        Check(stamina.Value == 0, "attack delays regen");
        stamina.Step(false, tuning, .3f);
        Check(Math.Abs(stamina.Value - .1f) < .00001, "normal refill rate resumes");
        stamina.Reset();
        Check(stamina.TrySpend(HeavyStrike.Cost, tuning, HeavyStrike.RefillDelay), "charge");
        stamina.Step(true, tuning, .2f);
        float mixed = stamina.Value;
        stamina.Step(false, tuning, 1.3f);
        Check(Math.Abs(stamina.Value - mixed) < .00001, "boost cannot shorten the charge delay");
        var fists = WeaponRow.For(Weapon.Unarmed);
        var body = new PracticeHealth();
        body.Reset();
        Check(body.Apply(StrikeKind.Punch, 0, fists.DamageBonus(StrikeKind.Punch,true)) && body.KnockedOut, "one full heavy punch");
        Check(attempts == 3, "only funded releases paid");
        body.Reset(2);
        Check(body.Apply(StrikeKind.Kick, 0, fists.DamageBonus(StrikeKind.Kick,true)) && body.KnockedOut, "lightweight");
        foreach (float x in new[] { -2.49f, 2.49f, 2.51f })
            Check(HeavyStrike.Crosses(default, Vector3.UnitZ * 5, new Vector3(x,0,2), .3f,true) == (Math.Abs(x)<2.5f), "broad knockdown");
        stamina.Reset();
        stamina.Step(true, tuning, 1, true);
        float charged = stamina.Value;
        Check(stamina.TrySpend(HeavyStrike.Cost, tuning) && Math.Abs(charged - stamina.Value - HeavyStrike.Cost) < 1e-6,
            "boost, focus and heavy share the bar");
        foreach (int hz in new[] { 1, 30, 60, 144 })
        {
            float at = 0;
            bool before = false, behind = false;
            for (int i = 0; i < hz; i++)
            {
                float step = HeavyStrike.Travel(HeavyStrike.Distance - at, 1f / hz, 5 - at);
                var start = Vector3.UnitZ * at;
                at += step;
                before |= HeavyStrike.Crosses(start, Vector3.UnitZ * at, Vector3.UnitZ * 3, .35f);
                behind |= HeavyStrike.Crosses(start, Vector3.UnitZ * at, Vector3.UnitZ * 7, .35f);
            }
            Check(before && !behind && Math.Abs(at - (5 - HeavyStrike.Skin)) < .0001f, "wall-clipped sweep");
        }
    }
}
