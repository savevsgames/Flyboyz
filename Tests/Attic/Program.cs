using System;
using System.IO;
using System.Numerics;
using System.Text.Json;
using Flyboyz.Core;

static void Check(bool condition, string label)
{
    if (!condition) throw new Exception(label);
}

var names = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Names.json"))).RootElement;
foreach (var line in AtticMission.Lines)
{
    Check(line.Required && line.Text.StartsWith("DRAFT | "), "draft");
    Check(names.GetProperty("actor").ToString().Contains(line.Speaker) &&
        names.GetProperty("event").ToString().Contains(line.Trigger), "registered");
}
foreach (int hz in new[] { 30, 60, 144 })
{
    var m = new AtticMission();
    float dt = 1f / hz;
    Check(m.Dialogue.Current?.Speaker == RescueMission.Kid, "tell Mom");
    m.Dialogue.Advance();
    Check(m.Dialogue.Current?.Speaker == AtticMission.Mom, "Mom replies");
    m.Tick(10, false, true);
    Check(m.Step == AtticStep.Home, "wait for conversation");
    m.Dialogue.Skip();
    m.Tick(dt, false, false);
    Check(m.Step == AtticStep.Rest, "quiet");
    m.Tick(AtticMission.RestSeconds, false, true);
    Check(m.Step == AtticStep.Warning, "no buffered dodge");
    m.Tick(10, true, true);
    Check(m.Step == AtticStep.Warning && m.Dive == 0, "paused");
    int frames = 0;
    while (m.Step == AtticStep.Warning && frames < hz * 2) { m.Tick(dt, false, false); frames++; }
    Check(Math.Abs(frames * dt - 1.4f) < 1.1f * dt, "quarter speed");
    Check(m.Misses == 1 && m.Step == AtticStep.Rest && !m.Dialogue.Current.HasValue, "instant retry");
    m.Tick(AtticMission.RetrySeconds, false, false);
    m.Tick(1.5f, false, true);
    Check(m.Misses == 2 && m.Step == AtticStep.Rest, "late dodge");
    m.Tick(AtticMission.RetrySeconds, false, false);
    m.Tick(.6f, false, true);
    Check(m.Step == AtticStep.Duel, "fresh dodge");
    m.Tick(60, false, false);
    Check(m.Step == AtticStep.Duel, "requires KO");
    m.AssassinDown(0);
    Check(m.Remaining == 2, "first moth down");
    m.Retry();
    Check(m.Remaining == 3, "retry restores all three");
    Check(m.Step == AtticStep.Rest && m.Dive == 0, "retry duel");
    m.Tick(AtticMission.RetrySeconds, false, false);
    m.Tick(dt, false, true);
    var brain = new EnemyGroup<int>(-Vector3.One * 12, Vector3.One * 12, MothEclipse.RetreatSeconds);
    brain.Join(1);
    brain.Join(2);
    brain.Join(3);
    brain.Step(new[] { 1,2,3 }, 0);
    Check(brain.Lead == 0, "ambush starts");
    brain.Hurt(1, 0);
    brain.Step(new[] { 1,2,3 }, .1);
    Check(brain.Lead == 1, "second attacker takes over");
    brain.Step(new[] { 1,2,3 }, 2);
    Check(brain.Lead >= 0, "return");
    m.AssassinDown(AtticMission.Spider);
    m.AssassinDown(AtticMission.Spider);
    m.AssassinDown(1);
    Check(m.Step == AtticStep.Duel && m.Remaining == 1, "must defeat both moths too");
    m.AssassinDown(0);
    Check(m.Step == AtticStep.Departure && m.Dialogue.Current?.Trigger == AtticMission.Leave, "depart");
    m.Dialogue.Skip();
    m.Tick(dt, false, false);
    Check(m.Step == AtticStep.Complete, "safehouse");
    Console.WriteLine($"{hz} Hz: quiet beat, warning, retries, dodge, single group and departure passed.");
}
