using System;
using System.Numerics;
using Flyboyz.Core;

// Paired timing experiment based on Tests/Targeting/PressureChecks.MashLights.
// No Unity assemblies, collision queries, camera selection or scene changes.
foreach (int hz in new[] { 30, 60, 144 })
foreach (double lockDelay in new[] { .15, .40 })
foreach (var mode in new[] { Mode.Plain, Mode.Low, Mode.ChargedLow, Mode.CoverLow, Mode.CoverSwap })
    Run(hz, lockDelay, mode);

static void Run(int hz, double lockDelay, Mode mode)
{
    const float radius = .75f;
    var team = new[] { new Partner(0,6), new Partner(5,4), new Partner(-5,5) };
    var ring = new SparringRing(-Vector3.One * 24, Vector3.One * 24);
    var defense = new AttackWindow();
    var pilot = new PilotHealth();
    var strikes = new StrikeSequence<Partner>();
    var chain = new StrikeChain();
    var button = new StrikeButton();
    var clock = new FlyTime();
    var bar = new FlightStamina();
    var tuning = BoostTuning.Default;
    var dash = default(StrikeApproach);
    Vector3 position = default, origin = default;
    int first = 0, hits = 0, paid = 0, declined = 0, aimed = 0;
    Partner attacker = null;
    double nextClick = 0, release = 0, lockedAt = 0, now = 0, lastEnemy = 0;
    bool charging = mode == Mode.ChargedLow;
    bool Near(Partner p) => Vector3.Distance(position, p.Position) <= radius + 1.25f;
    bool Pay()
    {
        if (!bar.TrySpend(strikes.Equipment.Cost, tuning)) { declined++; return false; }
        paid++;
        if (!bar.Available) clock.Set(now, true, true, false);
        return true;
    }
    void Approach(Partner p)
    {
        origin = position;
        StrikeApproach.TryPlan(p.Position - origin, radius, strikes.Clip, now, strikes.FirstContact, .02f, out dash);
    }

    for (int frame = 0; frame < hz * 30 && first < team.Length && !pilot.Defeated; frame++)
    {
        now = frame / (double)hz;
        if (frame > 0)
        {
            bar.Step(false, tuning, 1f / hz, clock.Active);
            pilot.Step(1d / hz);
        }
        bool locked = now >= lockedAt;
        clock.Set(now, mode != Mode.Plain, locked, bar.Available);
        double enemy = clock.EnemyTime(now);
        float dt = (float)(enemy - lastEnemy);
        lastEnemy = enemy;
        Partner target = team[first];
        if (dash.Contact > 0) position = origin + dash.Offset(now);
        if (dash.Contact <= now) dash = default;
        // Approach the next target at cruise when it is outside dash range.
        if (locked && Vector3.Distance(position, target.Position) > StrikeApproach.Range && dash.Contact == 0)
            position = ring.Next(position, target.Position, 20f / hz);
        bool press = locked && now >= nextClick && Vector3.Distance(position, target.Position) <= StrikeApproach.Range;
        if (press)
        {
            nextClick = now + (charging ? .90 : .18);
            release = now + (charging ? .24 : .06);
        }
        button.Sample(now, press, now < release);
        if (strikes.Advance(now, button, Pay))
        {
            dash = default;
            if (!strikes.Charging) Approach(strikes.ActiveRecipient);
        }
        var contact = strikes.TakeContact(now);
        if (contact == target && Near(target))
        {
            var state = attacker == target ? EnemyState.Attacking :
                AttackWindow.AfterSwing(enemy, target.Resolved, false, target.Broken, target.Guard.Guarding(enemy));
            var result = StrikeStyle.Resolve(state, strikes.Zone, strikes.Weight);
            // Counterfactual only. Remember the last landed zone for one enemy second.
            bool experiment = mode == Mode.CoverLow || mode == Mode.CoverSwap;
            if (experiment && result == AttackOutcome.Hit && strikes.Zone != StrikeZone.None &&
                strikes.Zone == target.Covered && enemy < target.CoverUntil)
                result = AttackOutcome.Blocked;
            if (result == AttackOutcome.GuardBroken)
            {
                target.Guard.Reset();
                target.Broken = enemy + StrikeStyle.BrokenSeconds;
            }
            if (result == AttackOutcome.Hit)
            {
                int bonus = strikes.Zone == StrikeZone.None ? 0 : StrikeStyle.AimBonus;
                if (bonus > 0)
                {
                    aimed++;
                    target.Covered = strikes.Zone;
                    target.CoverUntil = enemy + 1;
                }
                target.Health.Apply(strikes.Kind, enemy, pilot.ImpactBonus(strikes.Kind, bonus));
                target.Resolved = double.NegativeInfinity;
                if (enemy >= target.Broken) target.Guard.Record(enemy);
                if (strikes.Weight == StrikeWeight.Heavy)
                {
                    target.ThrowLeft = strikes.Equipment.Push(true);
                    target.Direction = Vector3.Normalize(target.Position - position);
                    target.Down = enemy + HeavyStrike.DownSeconds;
                    target.Guard.Reset();
                }
                if (target.Health.KnockedOut)
                {
                    first++;
                    lockedAt = nextClick = now + lockDelay;
                    strikes.CancelQueue();
                    press = false;
                    clock.Set(now, false, false, bar.Available);
                    if (first == team.Length) break;
                }
            }
        }
        var selected = mode == Mode.CoverSwap && target.Covered == StrikeZone.Low
            ? StrikeZone.High : StrikeZone.Low;
        if (press) strikes.Queue(target, button.Generation, StrikeStyle.Aim(clock.Active, selected));
        if (strikes.TakeReady(now) == target && !target.Health.KnockedOut)
        {
            strikes.Start(target, chain.Press(now), Near(target), now, count: chain.Count);
            Approach(target);
        }

        int count = team.Length - first;
        bool Eligible(Partner p) => !p.Health.KnockedOut && Near(p) && !p.Stunned(enemy);
        ring.Step(dt, count, defense.Pending, Eligible(team[first + ring.Turn % count]), 5);
        Partner source = attacker;
        for (int i = first; i < team.Length; i++)
        {
            var p = team[i];
            bool incoming = strikes.ActiveRecipient == p;
            bool lead = i == first + ring.Turn;
            if (p.ThrowLeft > 0)
            {
                float distance = HeavyStrike.Travel(p.ThrowLeft, dt);
                p.Position = ring.Clamp(p.Position + p.Direction * distance);
                p.ThrowLeft -= distance;
            }
            else if (!incoming && attacker != p && !p.Stunned(enemy) && !p.Guard.Guarding(enemy))
            {
                var goal = ring.Goal(i - first, count, position, p.Position, radius + 1.05f, 7);
                p.Position = ring.Next(p.Position, goal, (lead ? 16 : 12) * dt);
            }
            if (attacker == null && Eligible(p) && PartnerPressure.MayWarn(lead, incoming, p.Guard.Guarding(enemy))
                && (source == null || Vector3.Distance(position, p.Position) < Vector3.Distance(position, source.Position)))
                source = p;
        }
        var outcome = defense.Step(enemy, source != null && Eligible(source), GuardState.None, false);
        if (outcome == AttackOutcome.Warning)
        {
            attacker = source;
            source.Health.CommitAttack(source.Guard);
        }
        else if (outcome != AttackOutcome.None)
        {
            if (outcome == AttackOutcome.Hit) hits++;
            pilot.Resolve(outcome);
            attacker.Guard.Reset();
            attacker.Resolved = enemy;
            attacker = null;
            ring.Pass(count);
        }
    }

    Console.WriteLine($"{hz,3} Hz  lock {lockDelay:F2}  {mode,-10}  {now,5:F2}s  KO {first}  hits {hits}  aimed {aimed}  paid {paid}  declined {declined}  remaining {bar.Value:P0}  defeated {pilot.Defeated}");
    if ((first != 3 && !pilot.Defeated) || (!charging && paid != 0) || (charging && paid == 0))
        throw new Exception("Incomplete trial or incorrect heavy billing");
}

enum Mode { Plain, Low, ChargedLow, CoverLow, CoverSwap }
sealed class Partner
{
    public Vector3 Position, Direction;
    public float ThrowLeft;
    public StrikeZone Covered;
    public double CoverUntil;
    public double Down, Broken, Resolved = double.NegativeInfinity;
    public readonly PracticeHealth Health = new PracticeHealth();
    public readonly PartnerPressure Guard = new PartnerPressure();
    public Partner(float x, float z) => Position = new Vector3(x, 0, z);
    public bool Stunned(double time) => ThrowLeft > 0 || time < Down || time < Broken ||
        (!Guard.Guarding(time) && Health.IsStaggered(time));
}
