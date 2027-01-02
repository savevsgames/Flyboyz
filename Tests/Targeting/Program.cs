using System;
using System.Numerics;
using Flyboyz.Core;

internal static partial class Program
{
    private static int checks;

    private static void Check(bool ok, string reason)
    {
        if (!ok) throw new Exception(reason);
        checks++;
    }

    private static TargetSample At(float x, float y, float z, float distance, bool clear = true) =>
        new TargetSample(new Vector3(x, y, z), distance, clear);

    private static void SpacingChecks()
    {
        const float spacing = SparringRing.PilotSpacing;
        var graze = new Vector3(1.15f, 0, .45f);
        var boost = Vector3.UnitZ * 40 * .02f;
        float fraction = SparringRing.PilotFraction(default, boost, graze);
        var contact = boost * fraction;
        var tangent = SparringRing.Slide(contact, boost - contact, graze);
        Check(fraction > 0 && fraction < 1 && tangent.Length() > .95f * (boost - contact).Length(),
            "boost lost tangent");
        Check((contact + tangent).Z > .95f * boost.Z && SparringRing.Clear(contact, contact + tangent, graze, spacing),
            "boost graze clipped partner or stalled");
        Check(SparringRing.Slide(default, boost, Vector3.UnitZ).Length() < .0001f, "head-on leaked");
        Check(SparringRing.Yields(false, true, false) && SparringRing.Yields(false, false, true) &&
            !SparringRing.Yields(false, false, false), "wrong breakthrough state");
        foreach (bool lightweight in new[] { false, true })
        {
            var ring = new Vector3[12];
            var dodge = Vector3.UnitZ * SparringRing.EvadeDuration * SparringRing.EvadeSpeed(0, false);
            float closest = 1;
            for (int i = 0; i < ring.Length; i++)
            {
                float a = (i + .5f) * MathF.PI / 6;
                ring[i] = new Vector3(MathF.Sin(a), 0, MathF.Cos(a)) * 3.84f;
                closest = Math.Min(closest, SparringRing.PilotFraction(default, dodge, ring[i]));
            }
            Check(closest < 1, "standing dodge missed the ring");
            bool push = SparringRing.Yields(lightweight, false, false);
            var finish = push ? Vector3.UnitZ * SparringRing.EvadeDuration * SparringRing.EvadeSpeed(0, true)
                : dodge * closest;
            Check((finish.Z > 3.84f) == lightweight, "wrong dodge exit");
            foreach (var actor in ring)
                Check(Vector3.Distance(finish, actor) >= spacing, "dodge ended inside ring member");
        }
        var forward = Vector3.UnitZ;
        var far = forward * 8;
        var near = forward * 3;
        Check(SparringRing.PilotFraction(default, forward * 10, near) < .2f, "tunnelled through partner");
        Check(SparringRing.PilotFraction(default, forward, near) == 1, "clipped clear travel");
        Check(SparringRing.PilotFraction(default, -forward, forward) == 1 &&
              SparringRing.PilotFraction(default, Vector3.UnitX, forward) == 1 &&
              SparringRing.PilotFraction(default, forward, forward) == 0, "overlap exit");
        Check(SparringRing.PilotFraction(default, forward, default) == 1, "coincident roots stuck");
        foreach (int hz in new[] { 10, 30, 50, 144 })
        foreach (bool obstructed in new[] { false, true })
        {
            Check(StrikeApproach.TryPlan(far, .75f, "StrikeDashPunch", 0, .35, 1f / hz,
                out var dash), "spacing dash fixture");
            Vector3 at = default;
            for (int tick = 1; tick <= hz; ++tick)
            {
                Vector3 move = dash.Offset((double)tick / hz) - at;
                float safe = SparringRing.PilotFraction(at, move, far);
                if (obstructed) safe = Math.Min(safe, SparringRing.PilotFraction(at, move, near));
                at += move * safe;
            }
            Check(obstructed ? Math.Abs(at.Z - (3 - spacing)) < .001f :
                Math.Abs(at.Z - 6.7f) < .001f, "nearest contact and intended reach");
        }
        var diagonal = Vector3.Normalize(new Vector3(1, 2, 3));
        var partner = diagonal * 3 + Vector3.Normalize(new Vector3(2, -1, 0)) * .9f;
        var step = diagonal * 8;
        var stop = step * SparringRing.PilotFraction(default, step, partner);
        Check(Math.Abs(Vector3.Distance(stop, partner) - spacing) < .001f, "oblique first contact");
        for (int i = 0; i < 300; i++) stop += step * SparringRing.PilotFraction(stop, step, partner);
        Check(Vector3.Distance(stop, partner) >= spacing - .0001f && stop.Length() < 3, "rapid approach creep");
    }

    private static void RingChecks()
    {
        Vector3 low = new Vector3(-26, -11, 0), high = new Vector3(26, 11, 32);
        var ring = new SparringRing(low, high);
        var clock = new FlyTime();
        clock.Set(0, true, true, true);
        var center = new Vector3(0, 0, 16);
        var start = center + Vector3.UnitZ * 10;
        var close = ring.Goal(0, 3, center, start, 1.35f, 7);
        var slow = ring.Next(start, close, 16 * .25f * clock.EnemyRate);
        Check(Math.Abs(Vector3.Distance(start, slow) - 1) < .0001f, "focused pursuit");
        ring.Step(.25f * clock.EnemyRate, 3, false, false, 5);
        Vector3 slowedOrbit = ring.Goal(1, 3, center, start, 1.35f, 7);
        ring.Reset();
        ring.Step(.0625f, 3, false, false, 5);
        Check(Vector3.Distance(slowedOrbit, ring.Goal(1, 3, center, start, 1.35f, 7)) < .0001f, "focused orbit");
        Check(!SparringRing.Clear(-Vector3.UnitX * 3, Vector3.UnitX * 3, default, 1), "no partner tunnelling");
        Check(SparringRing.Clear(Vector3.UnitX, Vector3.UnitX * 2, default, 1.85f), "can separate");
        foreach (float radius in new[] { .30f, .75f })
        foreach (int hz in new[] { 30, 60, 144 })
        foreach (var player in new[] { new Vector3(0, 0, 1), new Vector3(0, 0, 16), new Vector3(24, 8, 30) })
        {
            ring.Reset();
            var window = new AttackWindow();
            float dt = 1f / hz;
            var roots = new[] { new Vector3(-3.5f,-1,13), new Vector3(0,2,18), new Vector3(3.5f,0,13) };
            int attacks = 0;
            for (int tick = 0; tick < hz * 10 && attacks < 3; tick++)
            {
                bool Ready() => Vector3.Distance(roots[ring.Turn], player) <= radius + 1.25f;
                ring.Step(dt, roots.Length, window.Pending, Ready(), 5);
                for (int i = 0; i < roots.Length; i++)
                {
                    if (window.Pending && i == ring.Turn) continue;
                    Vector3 at = roots[i], goal = ring.Goal(i, roots.Length, player, at, radius + 1.05f, 7);
                    float limit = (i == ring.Turn ? 16 : 12) * dt;
                    Vector3 next = ring.Next(at, goal, limit);
                    bool Clear(Vector3 point)
                    {
                        if (!SparringRing.Clear(at, point, player, 1.18f)) return false;
                        for (int j = 0; j < roots.Length; j++)
                            if (i != j && !SparringRing.Clear(at, point, roots[j], SparringRing.Separation)) return false;
                        return true;
                    }
                    if (!Clear(next))
                    {
                        Vector3 side = Vector3.Cross(Vector3.UnitY, goal - at);
                        if (side.LengthSquared() < .00001f) continue;
                        next = ring.Next(at, Vector3.Clamp(at + Vector3.Normalize(side) * limit,
                            low + Vector3.One, high - Vector3.One), limit);
                        if (!Clear(next)) continue;
                    }
                    Check(next.X >= -25.36f && next.X <= 25.36f && next.Z >= .64f && next.Z <= 31.36f &&
                        Math.Abs(next.Y) <= 10.08f && Vector3.Distance(at, next) <= limit + .00001f, "bounded pursuit");
                    roots[i] = next;
                }
                var outcome = window.Step(tick * (double)dt, Ready(), GuardState.None, false);
                if (outcome == AttackOutcome.Warning)
                    Check(ring.Turn == attacks && Math.Abs(window.Contact - tick * (double)dt - .70) < 1e-6,
                        $"rotation {hz} {player} expected {attacks} got {ring.Turn}");
                if (outcome == AttackOutcome.Hit)
                {
                    attacks++;
                    ring.Pass(roots.Length);
                }
            }
            Check(attacks == 3, $"idle player at {player} received {attacks} attacks at {hz}");
        }
    }

    private static void Main()
    {
        var button = new StrikeButton();
        button.Sample(0, true, true);
        Check(!button.Heavy(1, .149) && button.Heavy(1, .15), "charge threshold");
        button.Sample(.2, false, false);
        Check(button.Heavy(1, .3) && !button.Held(1), "release still charged");
        button.Sample(.3, true, false);
        button.Sample(.35, true, true);
        Check(!button.Heavy(2, .7) && button.Heavy(3, .7), "independent clicks");
        foreach (var zone in new[] { StrikeZone.None, StrikeZone.High, StrikeZone.Middle, StrikeZone.Low })
        foreach (var weight in new[] { StrikeWeight.Light, StrikeWeight.Heavy })
        {
            Check(StrikeStyle.Aim(false, zone) == StrikeZone.None && StrikeStyle.Aim(true, zone) == zone, "aim scope");
            for (int count = 1; count <= 6; count++)
            {
                var row = StrikeStyle.Select(zone, weight, count);
                Check(row.Contact > .15 && row.Clip.Length > 0 &&
                    row.Kind == (count % 3 == 0 ? StrikeKind.Kick : StrikeKind.Punch), "strike data");
            }
            Check(StrikeStyle.Resolve(EnemyState.Parrying, zone, weight) == AttackOutcome.Parried, "parry wins");
            Check(StrikeStyle.Resolve(EnemyState.Blocking, zone, weight) ==
                (zone == StrikeZone.Low ? AttackOutcome.Hit : weight == StrikeWeight.Heavy ?
                    AttackOutcome.GuardBroken : AttackOutcome.Blocked), "guard by zone");
        }
        foreach (bool floor in new[] { false, true })
        {
            var presses = new StrikeButton();
            var attack = new StrikeSequence<string>();
            presses.Sample(0, true, true);
            attack.Queue("one", presses.Generation, StrikeZone.Low);
            attack.Queue("two", 2, StrikeZone.High);
            Check(attack.TakeReady(0) == "one" && attack.Zone == StrikeZone.Low, "queued aim");
            attack.Start("one", StrikeKind.Punch, true, 0, 0, floor);
            if (floor)
            {
                Check(!attack.Advance(.26, presses) && attack.TakeContact(.26) == "one", "owed jab on late frame");
            }
            double start = floor ? .26 : .15;
            Check(attack.Advance(start, presses) && attack.Clip == "HeavyHold", "hold transition");
            presses.Sample(start + .01, false, false);
            Check(!attack.Advance(start + .34, presses) && attack.TakeContact(start + .34) == null, "no light leak");
            Check(attack.Advance(start + .36, presses) && attack.Clip == "HeavyPunch", "charged release");
            Check(attack.TakeContact(start + .55) == null && attack.TakeContact(start + .57) == "one" &&
                attack.TakeContact(start + 1) == null, "one heavy contact");
        }
        foreach (var clip in new[] { "HeavyPunch", "HeavyKick" })
        {
            bool punch = clip == "HeavyPunch";
            double windup = punch ? .04 : .12;
            double at = punch ? .20 : .28;
            Check(StrikeApproach.TryPlan(Vector3.UnitZ * 6, .75f, clip, 0, at, .02f, out var travel) &&
                travel.Offset(windup) == Vector3.Zero && travel.Offset(windup + .01).Z > 0 &&
                Math.Abs(travel.Offset(at).Z - 4.7f) < .001f, "exported heavy travel");
        }
        var aimedPartner = new PracticeHealth();
        Check(aimedPartner.Apply(StrikeKind.Punch, 0, StrikeStyle.AimBonus) &&
            aimedPartner.Remaining == 2, "aim bonus once");
        var samples = new[] { At(0, 0, 10, 6), At(2, 0, 7, 3), At(0, 3, 9, 5) };
        SpacingChecks();
        RingChecks();
        PressureChecks();
        HeavyChecks();
        WeaponChecks();
        var right = Vector2.UnitX;
        var up = Vector2.UnitY;
        int Pick(int current, Vector2 held = default, bool click = true) =>
            TargetSelection.Pick(samples, current, held, click);

        Check(Pick(-1) == 0, "centre beats nearer");
        Check(Pick(-1, right) == 0, "first strike aims at reticle even while moving");
        Check(Pick(0, right) == 1 && Pick(0, up) == 2, "directional chain");
        Check(Pick(0, -right) == 0 && Pick(0, -up) == 0, "circle without dropping lock");
        Check(Pick(0, right * .1f) == 0, "dead zone");
        Check(Pick(0, right, false) == 1 && Pick(0, -right, false) == 0, "directional Tab");
        Check(Pick(-1, default, false) == 1 && Pick(1, default, false) == 2 &&
            Pick(2, default, false) == 0 && Pick(0, default, false) == 1, "nearest-first wrap");
        samples[1] = At(2, 0, 7, 3, false);
        Check(Pick(0, right) == 0 && Pick(0, default, false) == 2, "wall blocks switch");
        samples[0] = At(0, 0, 10, 6, false);
        Check(Pick(0) == 2, "invalid lock cannot keep covered target");
        samples[2] = At(0, 0, -10, 6);
        Check(Pick(-1) == -1 && Pick(-1, default, false) == 2, "Tab can acquire behind camera");
        samples[2] = At(5, 0, 10, 7);
        Check(Pick(-1) == -1, "outside 25 degrees");
        samples[2] = At(0, 0, 12, 24);
        Check(Pick(-1) == 2, "inclusive acquisition");
        samples[2] = At(0, 0, 12, 30);
        Check(Pick(-1) == -1 && Pick(2) == 2, "retain without acquiring");
        samples[2] = At(0, 0, 12, 30.01f);
        Check(Pick(2) == -1, "out of reach");
        samples[0] = samples[1] = At(0, 0, 5, 5);
        Check(Pick(-1) == 0 && Pick(0, default, false) == 1, "stable tie");
        Check(Pick(0, up) == 0, "overlapping projection");
        samples[0] = At(2, 0, 5, 5);
        samples[1] = At(3, 0, 10, 6);
        Check(Pick(0, -right) == 1, "perspective rather than world X");
        Check(TargetSelection.Pick(samples, 0, default, true, true) == 1, "free aim picks centre");
        Check(Pick(0) == 0, "tracked click stays locked");
        samples[1] = At(0, 0, -1, 3);
        Check(TargetSelection.Pick(samples, 0, default, true, true) == 0, "free aim fallback");
        int Nearest() => TargetSelection.Nearest(samples);
        samples[0] = At(4, 0, 5, 4);
        samples[1] = At(-4, 0, 5, 3);
        samples[2] = At(0, 0, 12, 12);
        Check(Nearest() == 1 && Pick(-1) == 2, "nearest ignores the reticle, the reticle ignores the nearest");
        samples[1] = At(-4, 0, 5, 3, false);
        Check(Nearest() == 0, "nearest needs sight");
        samples[0] = At(6, 0, 5, 4);
        Check(Nearest() == -1, "nearest stays within 45 degrees and 5 units");

        var sequence = new StrikeSequence<string>();
        using var export = System.Text.Json.JsonDocument.Parse(System.IO.File.ReadAllText(
            System.IO.Path.Combine(AppContext.BaseDirectory, "../../../../../Art/Characters/export/Kid.json")));
        foreach (var kind in new[] { StrikeKind.Punch, StrikeKind.Kick })
        foreach (bool near in new[] { true, false })
        {
            sequence.Reset();
            sequence.Start("a", kind, near, 1);
            double when = 1 + export.RootElement.GetProperty("moves").GetProperty(sequence.Clip)
                .GetProperty("contact_times")[0].GetDouble();
            sequence.Queue("b");
            sequence.Queue("c");
            Check(sequence.ActiveRecipient == "a", "queue does not shield another partner");
            Check(sequence.TakeContact(when - .001) == null && sequence.TakeReady(when) == null, "no interruption");
            Check(sequence.TakeContact(when) == "a" && sequence.Kind == kind, "export contact");
            Check(sequence.ActiveRecipient == null, "release recipient at final contact");
            Check(sequence.TakeContact(when + .1) == null && sequence.TakeReady(when + .129) == null, "recover");
            Check(sequence.TakeReady(when + .13) == "b" && sequence.TakeReady(2) == null, "one buffered click");
        }
        foreach (var (angle, floor, punch, kick) in new[]
        {
            (51, false, "StrikeUppercut", "StrikeFlipKick"),
            (-51, false, "StrikeHammer", "StrikeDiveStomp"),
            (50, false, "StrikePunch", "StrikeSide"),
            (-50, false, "StrikePunch", "StrikeSide"),
            (90, true, "StrikeGroundJab", "StrikeGroundKick")
        })
        foreach (var kind in new[] { StrikeKind.Punch, StrikeKind.Kick })
        {
            sequence.Reset();
            sequence.Start("a", kind, true, 1, angle, floor);
            Check(sequence.Clip == (kind == StrikeKind.Punch ? punch : kick), "elevation and stance");
            sequence.Queue("b");
            double last = 0;
            foreach (var mark in export.RootElement.GetProperty("moves").GetProperty(sequence.Clip)
                .GetProperty("contact_times").EnumerateArray())
            {
                last = 1 + mark.GetDouble();
                Check(sequence.TakeContact(last - .001) == null && sequence.TakeContact(last) == "a", "contact mark");
                Check(sequence.TakeReady(last) == null, "jab cannot be interrupted");
            }
            Check(sequence.TakeReady(last + .129) == null && sequence.TakeReady(last + .13) == "b", "final recovery");
        }
        sequence.Start("a", StrikeKind.Punch, true, 1, 0, true);
        Check(sequence.TakeContact(2) == "a" && sequence.ActiveRecipient == "a" && sequence.TakeContact(2) == "a" && sequence.TakeContact(2) == null,
            "slow frame drains jab once per mark");
        sequence.Start("a", StrikeKind.Kick, false, 2);
        sequence.Queue("b");
        sequence.CancelQueue();
        Check(sequence.TakeContact(3) == "a" && sequence.TakeReady(3) == null, "Tab preserves outgoing hit");
        sequence.Start("a", StrikeKind.Punch, true, 3);
        sequence.Queue("b");
        sequence.Reset();
        Check(sequence.ActiveRecipient == null && sequence.TakeContact(4) == null && sequence.TakeReady(4) == null, "clear cancels both");
        foreach (var (angle, floor) in new[] { (0, false), (70, false), (-70, false), (0, true) })
        foreach (var kind in new[] { StrikeKind.Punch, StrikeKind.Kick })
        {
            sequence.Start("partner", kind, false, 2, angle, floor);
            float radians = angle * MathF.PI / 180;
            var aim = new Vector3(0, MathF.Sin(radians), MathF.Cos(radians)) * (floor ? 2.6f : 9.5f);
            var metadata = export.RootElement.GetProperty("moves").GetProperty(sequence.Clip);
            double start = 2 + metadata.GetProperty("travel")[0][0].GetDouble();
            double hit = 2 + metadata.GetProperty("contact_times")[0].GetDouble();
            Check(StrikeApproach.TryPlan(aim, .75f, sequence.Clip, 2, sequence.FirstContact, .02f, out var plan),
                "approach " + sequence.Clip);
            Check(plan.Offset(start).Length() < .0001f, "windup");
            for (int phase = 0; phase < 20; phase++)
            {
                double t = 2 + phase * .001;
                float remaining = aim.Length();
                for (; t <= hit; t += .02)
                {
                    float next = Vector3.Distance(plan.Offset(t), aim);
                    Check(next <= remaining + .0001f && next >= 1.299f, "monotone stop");
                    remaining = next;
                }
                Check(Math.Abs(remaining - 1.3f) < .001f, "within reach on contact");
            }
        }
        foreach (float z in new[] { 0, 1.8f, 10.2f, float.PositiveInfinity, float.NaN })
            Check(!StrikeApproach.TryPlan(new Vector3(0, 0, z), .75f, "StrikeDashPunch", 0, .34, .02f, out _),
                "no unsafe dash");
        Check(StrikeApproach.TryPlan(new Vector3(0, 0, 10.06f), .75f, "StrikeDashPunch", 0, .34, .02f, out _),
            "first partner near nominal range");
        var guard = new GuardWindow();
        Check(guard.Step(0, false, true, true) == GuardState.None, "lock click");
        Check(guard.Step(.1, true, false, true) == GuardState.None, "holding acquisition");
        Check(guard.Step(1, true, true, false) == GuardState.Parry, "tap within a frame");
        Check(guard.Step(1.249, true, false, false) == GuardState.Parry, "tap persists");
        Check(guard.Step(1.25, true, false, false) == GuardState.None, "tap expires");
        Check(guard.Step(2, true, true, true) == GuardState.Parry, "press before release");
        Check(guard.Step(2.25, true, false, true) == GuardState.Block, "hold boundary");
        Check(guard.Step(3, true, false, false) == GuardState.None, "release");
        guard.Step(4, true, true, true);
        Check(guard.Step(4.1, false, false, true) == GuardState.None &&
            guard.Step(5, true, false, true) == GuardState.None, "switch disarms");
        guard.Reset();
        guard.Step(6, true, true, true);
        guard.Step(6.2, true, true, true);
        Check(guard.Step(6.26, true, true, true) == GuardState.Block, "spam cannot extend parry");
        guard.Step(6.3, false, false, false);
        Check(guard.Step(6.4, true, true, false) == GuardState.None, "switch cannot bypass cooldown");
        Check(guard.Step(6.5, true, true, true) == GuardState.Parry, "fresh parry on boundary");
        guard.RewardParry();
        Check(guard.Step(6.8, true, true, true) == GuardState.Parry, "successful parry refunds cooldown");
        Check(AttackWindow.RecoveryState(.8, true) == EnemyState.Open &&
            AttackWindow.RecoveryState(.95, true) == EnemyState.Blocking &&
            AttackWindow.RecoveryState(1.299, true) == EnemyState.Blocking &&
            AttackWindow.RecoveryState(1.30, true) == EnemyState.Parrying &&
            AttackWindow.RecoveryState(1.549, true) == EnemyState.Parrying &&
            AttackWindow.RecoveryState(1.55, true) == EnemyState.Open, "full defense after rewarded opening");
        var window = new AttackWindow();
        foreach (var outcome in new[] { AttackOutcome.Countered, AttackOutcome.Evaded,
            AttackOutcome.Interrupted, AttackOutcome.Hit, AttackOutcome.Blocked })
        {
            window.Reset();
            Check(window.Step(0, false, GuardState.None, false) == AttackOutcome.None, "no distant cue");
            Check(window.Step(.5, true, GuardState.None, true) == AttackOutcome.None, "no cue during dodge");
            Check(window.Step(1, true, GuardState.None, false) == AttackOutcome.Warning, "one warning");
            double contact = window.Contact;
            Check(window.Step(contact - .01, true, GuardState.Parry, false) == AttackOutcome.None, "wait for contact");
            var defense = outcome == AttackOutcome.Countered ? GuardState.Parry :
                outcome == AttackOutcome.Blocked ? GuardState.Block : GuardState.None;
            Check(window.Step(contact, outcome != AttackOutcome.Interrupted, defense, outcome == AttackOutcome.Evaded)
                == outcome, "resolve " + outcome);
            Check(window.Step(contact + 1, true, GuardState.None, false) == AttackOutcome.None, "cooldown");
            double rearm = contact + (outcome == AttackOutcome.Countered ? 1.55 : 1.20);
            Check(window.Step(rearm - .001, true, GuardState.None, false) == AttackOutcome.None, "finish parry");
            Check(window.Step(rearm, true, GuardState.None, false) == AttackOutcome.Warning, "rearm");
        }
        window.Reset();
        Check(!window.Pending && window.Contact == 0, "cancel");
        Check(AttackWindow.RecoveryState(.59) == EnemyState.Open &&
            AttackWindow.RecoveryState(.60) == EnemyState.Blocking &&
            AttackWindow.RecoveryState(.95) == EnemyState.Parrying &&
            AttackWindow.RecoveryState(1.20) == EnemyState.Open, "readable recovery");
        Check(AttackWindow.Defend(EnemyState.Open) == AttackOutcome.Hit &&
            AttackWindow.Defend(EnemyState.Attacking) == AttackOutcome.Blocked &&
            AttackWindow.Defend(EnemyState.Blocking) == AttackOutcome.Blocked &&
            AttackWindow.Defend(EnemyState.Parrying) == AttackOutcome.Parried, "enemy guard");
        foreach (double cadence in new[] { .10, .15, .20, .25, .30, .35 })
        {
            var partner = new PartnerPressure();
            Check(!partner.Record(0) && partner.Record(cadence), "two contacts force guard");
            Check(partner.Guarding(cadence * 2) && !partner.Record(cadence * 2), "no stagger loop");
            Check(!partner.Guarding(cadence + PartnerPressure.GuardDuration), "guard expires");
            partner.Reset();
            Check(!partner.Record(0) && !partner.Record(.81), "spaced hits");
        }
        var partners = new[] { new PracticeHealth(), new PracticeHealth(), new PracticeHealth() };
        foreach (var partner in partners)
        {
            Check(partner.Remaining == 4 && !partner.IsStaggered(0), "fresh partner");
            Check(partner.Apply(StrikeKind.Punch, 1) && partner.Remaining == 3, "punch");
            Check(partner.IsStaggered(1.29) && !partner.IsStaggered(1.3), "stagger expires");
            Check(partner.Apply(StrikeKind.Punch, 1.4) && partner.Apply(StrikeKind.Kick, 1.8), "finish");
            Check(partner.KnockedOut && !partner.IsStaggered(1.81) &&
                !partner.Apply(StrikeKind.Kick, 2) && partner.Remaining == 0, "only one knockout");
        }
        foreach (var partner in partners)
        {
            partner.Reset();
            Check(!partner.KnockedOut && partner.Remaining == 4 && !partner.IsStaggered(0), "replay");
        }
        var chain = new StrikeChain();
        Check(chain.Press(0) == StrikeKind.Punch && chain.Press(.25) == StrikeKind.Punch &&
            chain.Press(.6) == StrikeKind.Kick && chain.Count == 3, "punch punch kick");
        Check(chain.Press(1.41) == StrikeKind.Punch && chain.Count == 1, "expired chain");
        chain.Reset();
        Check(chain.Count == 0, "release resets chain");
        Console.WriteLine($"{checks} targeting checks passed");
    }
}
