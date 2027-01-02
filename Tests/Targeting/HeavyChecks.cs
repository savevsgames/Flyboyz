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
        bool Pay() { ++attempts; return stamina.TrySpend(HeavyStrike.Cost, tuning); }
        for (int i = 0; i < 6; ++i)
        {
            button.Sample(i, true, true);
            strike.Queue("body", button.Generation);
            Check(strike.TakeReady(i) == "body", "next strike");
            strike.Start("body", StrikeKind.Punch, true, i);
            Check(strike.Advance(i + .16, button, Pay) == (i < 5), "funded charge");
            Check(!strike.Advance(i + .17, button, Pay) && attempts == i + 1, "one spend per hold");
            button.Sample(i + .20, false, false);
            Check(strike.Advance(i + .52, button, Pay) == (i < 5), "release or stay light");
            Check(strike.Weight == (i < 5 ? StrikeWeight.Heavy : StrikeWeight.Light), "empty fallback");
            Check(strike.TakeContact(i + .9) == "body" && strike.TakeContact(i + .95) == null, "single contact");
        }
        Check(stamina.Value == 0 && !stamina.Available, "heavy empties boost and focus");
        stamina.Step(false, tuning, tuning.Delay);
        Check(stamina.Value == 0, "attack delays regen");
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
