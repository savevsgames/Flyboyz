using System;
using Flyboyz.Core;

static void Check(bool ok, string message)
{
    if (!ok) throw new Exception(message);
}

var ledger = new CampaignProgress();
var pilot = new PilotHealth { Progress = ledger };
var attack = new AttackWindow();
foreach (AttackOutcome outcome in Enum.GetValues<AttackOutcome>())
    if (outcome != AttackOutcome.Hit) pilot.Resolve(outcome);
Check(pilot.Remaining == 4, "guard, parry or dodge cost health");

for (int i = 0; i < 4; i++)
{
    pilot.Resolve(attack.Step(i * 2, true, GuardState.None, false));
    pilot.Resolve(attack.Step(i * 2 + .71, true, GuardState.None, false));
    pilot.Step(2);
    Check(pilot.Defeated == (i == 3), "wrong knockout on repeated warnings");
}
pilot.Step(100);
Check(pilot.Remaining == 0, "KO cannot heal before retry");
pilot.Reset();
Check(pilot.Remaining == 4 && !pilot.Defeated, "retry");
pilot.Resolve(AttackOutcome.Hit);
pilot.Step(3);
pilot.Resolve(AttackOutcome.Hit);
pilot.Step(0);
pilot.Step(4);
Check(pilot.Remaining == 2, "subsequent hit must restart delay");
pilot.Step(1);
Check(pilot.Remaining == 2.5f, "partial recovery");
pilot.Step(20);
Check(pilot.Remaining == 4, "recovery cap");
foreach (var dt in new[] { .01, .02, .1, 5 })
{
    pilot.Reset();
    pilot.Resolve(AttackOutcome.Hit);
    for (int i = 0; i < Math.Round(5 / dt); i++) pilot.Step(dt);
    Check(Math.Abs(pilot.Remaining - 3.5f) < .0001f, "recovery depends on frame size");
}

Check(ledger.Advance(5, RescueCheckpoint.Regrouped), "earn points");
for (int i = 0; i < 3; i++)
{
    if (i > 0) Check(ledger.Spend(Talent.Strength), "strength purchase");
    pilot.Reset();
    int bonus = 0;
    for (int hit = 0; hit < 10; hit++)
    {
        bonus += pilot.ImpactBonus(StrikeKind.Kick, 1) - 1;
        bonus += pilot.ImpactBonus(StrikeKind.Punch, 0);
    }
    Check(bonus == 4 * i, "strength must include kick, punch and aimed bonus");
}
pilot.Reset();
pilot.Resolve(AttackOutcome.Hit);
Check(ledger.Spend(Talent.Toughness) && Math.Abs(pilot.Remaining - 3.4f) < .001f, "live toughness");
for (int i = 0; i < 3; i++) pilot.Resolve(AttackOutcome.Hit);
Check(!pilot.Defeated, "toughness gave no extra hit");
pilot.Resolve(AttackOutcome.Hit);
Check(pilot.Defeated, "toughness immunity");
var custom = new PilotHealth(2, 0, 0);
custom.Resolve(AttackOutcome.Hit);
custom.Step(99);
Check(custom.Remaining == 1, "disabled recovery");
Console.WriteLine("Pilot damage, attack outcomes, retry, recovery, strength and toughness passed.");
