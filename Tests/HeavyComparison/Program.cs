using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text.Json;
using Flyboyz.Core;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
// Run this same source against both revisions. The old Core has neither
// a heavy damage modifier nor an independent refill lockout.
var bonus = (int?)typeof(HeavyStrike).GetField("Bonus")?.GetRawConstantValue() ?? 0;
var delay = (float?)typeof(HeavyStrike).GetField("RefillDelay")?.GetRawConstantValue() ?? 0;
var damage = typeof(WeaponRow).GetMethod("DamageBonus");
var spend = typeof(FlightStamina).GetMethod("TrySpend");
using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TrainingLayout.json")));
Vector3 Read(string key, string list = "anchors", string value = "centre")
{
    var v = json.RootElement.GetProperty(list).EnumerateArray().Single(e => e.GetProperty("key").GetString() == key).GetProperty(value);
    return new Vector3(v[0].GetSingle(), v[1].GetSingle(), v[2].GetSingle());
}
var entry = Read("anchor.shiter.training_entry");
var centre = Read("arena.floor","parts");
centre.Y = (centre.Y + Read("arena.floor","parts","size").Y / 2 + Read("arena.ceiling","parts").Y
    - Read("arena.ceiling","parts","size").Y / 2) / 2;
var pebble = WeaponRow.For(Weapon.Pebble);
Console.WriteLine($"Core benchmark, 60 Hz. Heavy cost {HeavyStrike.Cost:F3}, bonus {bonus}, delay {delay:F2}. " +
    $"Pebble bonus {pebble.Bonus}, recovery {pebble.Recovery:F2}, sweep {pebble.Sweep:F2}.");
Console.WriteLine("Fight,Loadout,Seconds,Hits,Swings,PaidHeavies,LightFallbacks");
foreach (string fight in new[] {"F2", "F3", "F4", "F5"})
foreach (string kit in new[] {"Light", "Heavy", "Staff", "Pebble"})
{
    var points = fight switch
    {
        "F2" => Enumerable.Range(1,3).Select(i => Read("anchor.shiter.training_enemy_0" + i)),
        "F3" => FruitSwarm.Anchors(centre, FruitSwarm.DefaultCount).Take(FruitSwarm.DefaultCount),
        "F4" => Enumerable.Range(0,MothEclipse.Count).Select(i => centre + MothEclipse.Slot(i) * new Vector3(-1,1,-1)),
        _ => new[] {centre - 4 * Vector3.UnitX, centre, centre + 4 * Vector3.UnitX}
    };
    var foes = points.Select((p,i) => new Dummy(p, fight == "F3" ? FruitSwarm.Health(i) : PracticeHealth.Maximum)).ToArray();
    var bar = new FlightStamina();
    var tuning = BoostTuning.Default;
    var chain = new StrikeChain();
    var seq = new StrikeSequence<Dummy>();
    var button = new StrikeButton();
    var eclipse = new MothEclipse();
    var weapon = kit == "Staff" ? Weapon.Staff : kit == "Pebble" ? Weapon.Pebble : Weapon.Unarmed;
    var row = WeaponRow.For(weapon);
    bool hold = kit == "Heavy";
    bool Pay()
    {
        object[] args = spend.GetParameters().Length == 3
            ? new object[] {row.Cost, tuning, delay} : new object[] {row.Cost, tuning};
        return (bool)spend.Invoke(bar, args);
    }
    int swings = 0, hits = 0, paid = 0;
    float radius = fight == "F2" ? .3f : .75f;
    Vector3 pilot = entry;
    const float dt = 1f / 60;
    int frame = 0;
    for (; foes.Any(f => !f.Hp.KnockedOut); ++frame)
    {
        if (frame >= 60 * 120) throw new Exception("Failed to finish " + fight + " " + kit);
        double now = frame / 60d;
        var focus = foes.Where(f => !f.Hp.KnockedOut).OrderBy(f => Vector3.DistanceSquared(f.At, pilot)).First();
        Vector3 delta = focus.At - pilot;
        float gap = delta.Length();
        if (fight == "F4" && !eclipse.Revealed)
        {
            bar.Step(false, tuning, dt, true);
            eclipse.Step(dt, true, false, gap, true);
            continue;
        }
        bar.Step(false, tuning, dt);
        if (seq.ActiveRecipient == null)
        {
            // Close to normal melee distance for the staff to catch nearby bodies.
            float approach = weapon == Weapon.Pebble ? row.Reach + radius : 1.5f;
            if (gap > approach + .0001f)
            {
                pilot += delta / gap * Math.Min(gap - approach, FlightTuning.Precise.Cruise * dt);
                continue;
            }
            seq.Queue(focus, button.Generation + 1);
            if (seq.TakeReady(now) == null) continue;
            button.Sample(now, true, hold);
            seq.Start(focus, chain.Press(now), true, now, count: chain.Count, weapon: weapon);
            swings++;
        }
        if (seq.Charging) button.Sample(now, false, false);
        seq.Advance(now, button, Pay);
        var target = seq.TakeContact(now);
        if (target == null) continue;
        bool heavy = seq.Weight == StrikeWeight.Heavy;
        if (heavy) paid++;
        int extra = damage == null ? row.Bonus : (int)damage.Invoke(row, new object[] {seq.Kind, heavy});
        foreach (var foe in foes)
        {
            if (foe != target && !row.Sweeps(pilot, target.At, foe.At, radius)) continue;
            if (foe.Hp.Apply(seq.Kind, now, extra)) hits++;
        }
    }
    if (hits < foes.Length || swings > hits || hold && paid == 0 || !hold && paid != 0)
        throw new Exception("Invalid contacts or charges");
    Console.WriteLine($"{fight},{kit},{(frame-1)/60d:F2},{hits},{swings},{paid},{(hold ? swings-paid : 0)}");
}

sealed class Dummy
{
    public readonly Vector3 At;
    public readonly PracticeHealth Hp = new PracticeHealth();
    public Dummy(Vector3 point, int health) { At = point; Hp.Reset(health); }
}
