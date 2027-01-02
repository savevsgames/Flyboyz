using System;
using Flyboyz.Core;

static void Check(bool valid, string name)
{
    if (!valid) throw new Exception(name);
}

var roles = new SquadRoles();
foreach (var who in Enum.GetValues<Veteran>())
{
    Check(SquadFormation.Actor((int)who) == $"actor.veteran_0{(int)who + 1}", "slot");
    Check(!roles.Engage(who), "missing");
    roles.Rally(who);
    Check(roles.State(who) == Duty.Following && roles.Engage(who), "rejoin");
    Check(roles.Act(who, 0, 1, false, -1) == SupportMove.None, "cover");
    Check(roles.Act(who, 0, 20, true, -1) == SupportMove.None, "range");
}
Check(roles.Act(Veteran.Second, 0, 12, true, 0) == SupportMove.Call, "mark");
Check(roles.Intercept(0, 2, true) && !roles.Intercept(1, 2, true), "shield cooldown");
Check(!roles.Intercept(5, 2, false) && !roles.Intercept(5, 4, true), "shield cover and reach");
Check(roles.Act(Veteran.Tiny, 0, 2, true, 0) == SupportMove.Hold, "hold");
Check(roles.Act(Veteran.Jackpot, 0, 8, true, 0) == SupportMove.Trap, "gadget");
Check(roles.Concealed(0) && roles.Act(Veteran.Scout, 0, 1, true, 1) == SupportMove.None, "no frontal attack");
Check(roles.Act(Veteran.Scout, 0, 1, true, -1) == SupportMove.Ambush && !roles.Concealed(.1), "rear strike reveals");
foreach (var who in Enum.GetValues<Veteran>())
    Check(roles.Act(who, .1, 1, true, -1) == SupportMove.None, "recharge");
roles.Leave(Veteran.Tiny);
Check(!roles.Intercept(10, 2, true) && roles.Interceptions == 1, "absent");
roles.Retry();
Check(roles.State(Veteran.Scout) == Duty.Following && roles.State(Veteran.Tiny) == Duty.Away, "preserve roster");
Check(roles.Interceptions == 0 && !roles.Concealed(20), "cleanup");
Console.WriteLine("Four roles, cover, timers, separation and retry passed.");
