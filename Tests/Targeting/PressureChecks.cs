using System;
using System.Numerics;
using Flyboyz.Core;

internal static partial class Program
{
    private static void PressureChecks()
    {
        const double brokenAt = 4, interruptedAt = 4.02;
        double until = brokenAt + StrikeStyle.BrokenSeconds;
        foreach (double now in new[] { 4.02, 4.63, 4.80, 4.899999 })
            Check(AttackWindow.AfterSwing(now, interruptedAt, false, until, true) == EnemyState.Open &&
                  AttackWindow.AfterSwing(now, interruptedAt, false, until, false) == EnemyState.Open,
                  "interruption cannot prematurely restore a broken guard");
        Check(AttackWindow.AfterSwing(until, interruptedAt, false, until, false) == EnemyState.Blocking &&
              AttackWindow.AfterSwing(until, interruptedAt, true, until, false) == EnemyState.Open,
              "resume the original recovery clock at the exact break deadline");
        Check(!PartnerPressure.MayWarn(true, true, false), "opening dash");
        Check(!PartnerPressure.MayWarn(false, false, false), "orbit waits");
        Check(PartnerPressure.MayWarn(false, true, true), "breakout overrides rotation and queued light");
        // During a warning the guard covers high and middle. A heavy breaks it,
        // and the low opening still accepts a damaging, staggering hit.
        Check(StrikeStyle.Guarded(EnemyState.Attacking) == (StrikeZone.High | StrikeZone.Middle), "warning mask");
        foreach (var zone in new[] { StrikeZone.None, StrikeZone.High, StrikeZone.Middle, StrikeZone.Low })
        foreach (var weight in new[] { StrikeWeight.Light, StrikeWeight.Heavy })
        {
            var window = new AttackWindow();
            var target = new PracticeHealth();
            window.Step(0, true, GuardState.None, false);
            var answer = StrikeStyle.Resolve(EnemyState.Attacking, zone, weight);
            Check(answer == (zone == StrikeZone.Low ? AttackOutcome.Hit :
                weight == StrikeWeight.Heavy ? AttackOutcome.GuardBroken : AttackOutcome.Blocked), "warning defense");
            if (answer == AttackOutcome.Hit) target.Apply(StrikeKind.Punch, .1, StrikeStyle.AimBonus);
            bool eligible = answer != AttackOutcome.GuardBroken && !target.IsStaggered(.1);
            var outcome = window.Step(.1, eligible, GuardState.None, false);
            Check(answer == AttackOutcome.Blocked ? window.Pending : outcome == AttackOutcome.Interrupted,
                "heavy or open hit interrupts, plain light does not");
        }
        foreach (int hz in new[] { 30, 60, 144 })
        foreach (float radius in new[] { .30f, .75f })
        foreach (double cadence in new[] { .11, .18, .25 })
            MashLights(hz, radius, cadence);
    }

    // No guard input. Keep clicking the same fighter until KO, then immediately
    // retarget. Include the real queue, dash pin, ring speeds and shared cooldown.
    private static void MashLights(int hz, float radius, double cadence)
    {
        var ring = new SparringRing(-Vector3.One * 24, Vector3.One * 24);
        var window = new AttackWindow();
        var strikes = new StrikeSequence<PracticeHealth>();
        var chain = new StrikeChain();
        var health = new[] { new PracticeHealth(), new PracticeHealth(), new PracticeHealth() };
        var guards = new[] { new PartnerPressure(), new PartnerPressure(), new PartnerPressure() };
        var positions = new[] { new Vector3(0, 0, 6), new Vector3(5, 0, 4), new Vector3(-5, 0, 5) };
        Vector3 player = default, origin = default;
        var dash = default(StrikeApproach);
        int first = 0, attacker = -1, hits = 0;
        double nextClick = 0;
        float dt = 1f / hz;
        bool Near(int i) => Vector3.Distance(player, positions[i]) <= radius + 1.25f;
        for (int tick = 0; tick < hz * 20; ++tick)
        {
            double now = tick / (double)hz;
            if (dash.Contact > 0) player = origin + dash.Offset(now);
            var contact = strikes.TakeContact(now);
            if (contact == health[first] && Near(first))
            {
                var state = attacker == first ? EnemyState.Attacking :
                    guards[first].Guarding(now) ? EnemyState.Blocking : EnemyState.Open;
                if (StrikeStyle.Resolve(state, StrikeZone.None, StrikeWeight.Light) == AttackOutcome.Hit && contact.Apply(strikes.Kind, now))
                {
                    if (!contact.KnockedOut) guards[first].Record(now);
                    else if (++first == 3) break;
                }
            }
            if (now >= nextClick)
            {
                strikes.Queue(health[first]);
                nextClick += cadence;
            }
            if (strikes.TakeReady(now) == health[first])
            {
                strikes.Start(health[first], chain.Press(now), Near(first), now);
                origin = player;
                StrikeApproach.TryPlan(positions[first] - player, radius, strikes.Clip, now,
                    strikes.FirstContact, .02f, out dash);
            }

            int count = 3 - first;
            ring.Step(dt, count, window.Pending, Near(first + ring.Turn % count), 5);
            int source = attacker;
            bool Eligible(int i) => Near(i) && (guards[i].Guarding(now) || !health[i].IsStaggered(now));
            for (int i = first; i < 3; ++i)
            {
                bool incoming = strikes.ActiveRecipient == health[i];
                bool lead = i == first + ring.Turn;
                if (!incoming && attacker != i && !guards[i].Guarding(now) && !health[i].IsStaggered(now))
                {
                    var goal = ring.Goal(i - first, count, player, positions[i], radius + 1.05f, 7);
                    positions[i] = ring.Next(positions[i], goal, (lead ? 16 : 12) * dt);
                }
                if (attacker < 0 && Eligible(i) && PartnerPressure.MayWarn(lead, incoming, guards[i].Guarding(now))
                    && (source < 0 || Vector3.DistanceSquared(positions[i], player) <
                        Vector3.DistanceSquared(positions[source], player))) source = i;
            }

            var outcome = window.Step(now, source >= 0 && Eligible(source), GuardState.None, false);
            if (outcome == AttackOutcome.Warning)
            {
                attacker = source;
                health[source].CommitAttack(guards[source]);
            }
            else if (outcome != AttackOutcome.None)
            {
                if (outcome == AttackOutcome.Hit) hits++;
                attacker = -1;
                ring.Pass(count);
            }
        }
        Check(first == 3 && hits >= 3, $"light spam {hz} Hz, radius {radius}, {cadence}s: {first} KO, {hits} hits");
    }
}
