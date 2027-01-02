using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.Json;
using Flyboyz.Core;
using static Flyboyz.Core.StoryChapter;

static void Check(bool condition, string why)
{
    if (!condition) throw new Exception(why);
}
static T Read<T>(string file) => JsonSerializer.Deserialize<T>(
    File.ReadAllText(Path.Combine(AppContext.BaseDirectory, file + ".json")),
    new JsonSerializerOptions { IncludeFields = true });

var rooms = Read<OpeningRooms>("JoinedOpeningRooms");
var flood = Read<FloodSurvey>("FloodSurvey");
var slot = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
try
{
    var route = new StoryRoute(ProgressFile.Load(slot));
    void Reload(string expected)
    {
        ProgressFile.Save(slot, route.Save);
        route = new StoryRoute(ProgressFile.Load(slot));
        Check(route.Chapter == expected && !route.Replaying, "continue " + expected);
        Check(route.Reached(expected) == (expected != Finished), "menu gate");
        if (expected != Opening) Check(route.Playing.Rank(Talent.Strength) == 1, "lost rank");
        Console.WriteLine("Saved and restored " + expected);
    }
    Check(!route.Select(Attic) && !route.Complete(Opening) && !route.Complete(Mill), "premature jump");
    Reload(Opening);
    // MissionSession separately checks all steps leading to this handoff.
    Check(route.Playing.Advance(5, RescueCheckpoint.Regrouped) && route.Playing.Spend(Talent.Strength), "reunion");
    var session = new MissionSession(route.Playing, rooms, flood);
    session.ClearAmbush();
    session.ReachSurface(MissionSession.Outside);
    Check(route.Complete(Opening) && !route.Complete(Opening), "surface");
    Reload(Safehouse);
    var memory = new RailSpy();
    Check(!route.Remember(memory) && !route.Complete(Safehouse), "no shortcut to lab");
    route.Playing.MarkOnce("event.jackpot.staff");
    Check(!route.BeginMemory() && !route.InMemory, "finish staff practice first");
    Reload(Safehouse);
    route.Playing.MarkOnce(StaffLesson.Complete);
    Reload(Safehouse);
    Check(route.InMemory && !route.Reached(Lab), "continue on the rail");
    for (int i = 0; i < 4; i++)
    {
        memory.Tick(memory.Goal, 0, true, true, RailSpy.LineSeconds);
        if (i < 3) Check(!route.Remember(memory) && !route.Complete(Safehouse), "partial memory");
    }
    Check(route.Remember(memory) && !route.Remember(memory), "save the leak once");
    ProgressFile.Save(slot, route.Save);
    Check(new StoryRoute(ProgressFile.Load(slot)).Frontier == Lab, "leave during the final line");
    Check(route.Complete(Safehouse), "return with the clue");
    Reload(Lab);
    Check(new WeaponKit(route.Save).Learned(Weapon.Staff) && !new WeaponKit(route.Save).Learned(Weapon.Reel), "staff only");
    Check(route.InIntro && !route.Complete(Lab) && route.ReadIntro(), "watch breakout");
    Reload(Lab);
    Check(!route.InIntro && !route.ReadIntro(), "resume at complaint");
    Check(route.Complete(Lab), "archive");
    Reload(Attic);
    var legacy = new CampaignProgress();
    legacy.Advance(5, RescueCheckpoint.Regrouped);
    legacy.MarkOnce(MissionSession.Surface);
    new WeaponKit(legacy).Teach(Weapon.Staff);
    legacy.MarkOnce(StoryRoute.Archive);
    legacy.MarkOnce(StoryTable.Title);
    legacy.MarkOnce(StoryRoute.Leak);
    Check(new StoryRoute(legacy).Frontier == Attic, "pre-flashback archive save");
    var attic = new AtticMission();
    attic.Dialogue.Skip();
    attic.Tick(0,false,false);
    route.Playing.MarkOnce(AtticMission.Home);
    Reload(Attic);
    attic.Tick(AtticMission.RestSeconds,false,false);
    attic.Tick(.1f,false,true);
    for (int i=0;i<AtticMission.Count;i++) attic.AssassinDown(i);
    attic.Dialogue.Skip();
    attic.Tick(0,false,false);
    Check(attic.Step == AtticStep.Complete && route.Complete(Attic), "attic escape");
    Reload(Return);
    Check(route.Complete(Return), "resupply");
    Reload(Crossing);
    Check(!route.Complete(Crossing), "cannot skip chase");
    session = new MissionSession(route.Playing, rooms, flood);
    var chase = session.BeginBasket();
    for (int i = 0; i < 900 && !chase.Captured; i++) chase.Tick(.02f, chase.Target, true, true);
    Check(chase.Captured, "catch");
    Reload(Crossing);
    session = new MissionSession(route.Playing, rooms, flood);
    chase = session.BeginBasket();
    Check(chase.Step == BasketStep.Caught, "restore captured");
    chase.Tick(.02f, chase.Target, true, true);
    session.Dialogue.Skip();
    chase.Tick(.02f, chase.Target, true, false);
    Check(route.Complete(Crossing), "clue");
    Reload(Mill);
    Check(route.Select(Attic) && route.Replaying, "replay attic");
    Check(route.Complete(Attic) && route.Replaying && !route.Playing.HasSeen(BasketMission.Caught), "fresh chase");
    Check(route.Save.HasSeen(BasketMission.Clue), "saved clue unchanged");
    Check(route.Complete(Return), "replay resupply");
    route.Playing.MarkOnce(BasketMission.Clue);
    Check(route.Complete(Crossing) && !route.Replaying && route.Playing == route.Save, "return to real ledger");
    Reload(Mill);
    var kit = new WeaponKit(route.Playing);
    Check(kit.Select(Weapon.Staff) && kit.Select(Weapon.Pebble) && kit.Select(Weapon.Reel), "mill loadout");
    route.Playing.MarkOnce(MillMission.StopFact);
    Reload(Mill);
    Check(route.Complete(Mill) && !route.Complete(Mill), "one escape");
    Reload(Lift);
    route.Playing.MarkOnce(LiftMission.Stiltz);
    Reload(Lift);
    Check(route.Complete(Lift), "second team spotted");
    Reload(Club);
    Check(ClubApproach.IssueWeapons(route.Playing), "late gear");
    foreach (var fact in new[]{ ClubApproach.Call, ClubApproach.Entered, ClubApproach.Escaped })
    {
        Check(route.Playing.MarkOnce(fact), fact);
        Reload(Club);
        Check(!route.Playing.MarkOnce(fact), "no duplicate " + fact);
    }
    Check(route.Complete(Club), "retreat");
    Reload(Credits);
    Check(route.Complete(Credits), "credits");
    Reload(Finished);
    Check(route.Select(Safehouse) && route.Replaying && !route.InMemory, "fresh replay at briefing");
    route.Playing.MarkOnce("event.jackpot.staff");
    route.Playing.MarkOnce(StaffLesson.Complete);
    Check(route.InMemory && !route.Playing.HasSeen(StoryRoute.Leak) &&
        route.Save.HasSeen(StoryRoute.Leak) && route.Remember(memory) && route.Complete(Safehouse) &&
        route.Frontier == Finished, "replay preserves completed run");
    Check(route.Select(Opening) && route.Replaying && route.Playing.OpeningStep == 0, "fresh Dad");
    Check(!route.Playing.HasSeen(MissionSession.Surface), "no future story leaked");
    foreach (var c in StoryTable.Rows.Select(r=>r.Id))
    {
        if (c == Finished) continue;
        Check(route.Select(c) && route.Replaying && new StoryRoute(route.Playing).Frontier == c, "replay " + c);
    }
    Reload(Finished);
    var rows = StoryTable.Rows.ToList();
    var extra = new StoryRow("chapter.test", "Inserted", "Test.unity", "event.test.end");
    rows.Insert(rows.FindIndex(r => r.Id == Attic), extra);
    var moved = new StoryRoute(route.Save,rows);
    Check(moved.Chapter == extra.Id && moved.Complete(extra.Id) && moved.Chapter == Finished, "insert once");
    rows.Remove(extra);
    rows.Reverse();
    Check(new StoryRoute(route.Save,rows).Frontier == Finished, "remove and reorder");
    var midway = new CampaignProgress();
    foreach (var row in StoryTable.Rows.TakeWhile(r => r.Id != Mill)) row.Seed(midway);
    var edit = StoryTable.Rows.ToList();
    var lift = edit.Single(r => r.Id == Lift);
    edit.Remove(lift);
    edit.Insert(edit.FindIndex(r => r.Id == Lab), lift);
    var reordered = new StoryRoute(midway, edit);
    Check(reordered.Chapter == Lift && reordered.Complete(Lift) && reordered.Chapter == Mill,
        "new earlier scene returns to first unfinished objective");
    Check(reordered.Select(Lift) && !reordered.Playing.HasSeen(StoryRoute.Archive), "replay seeds by current order");
    edit.Remove(lift);
    Check(new StoryRoute(midway, edit).Chapter == Mill, "removed scene leaves existing progress intact");
    var earlier = new CampaignProgress();
    foreach (var row in rows.Where(r => r.Id != Return)) row.Seed(earlier);
    Check(new StoryRoute(earlier,rows).Frontier == Return, "old clue without gear");
    var live = new CampaignProgress();
    foreach (var row in StoryTable.Rows)
    {
        ProgressFile.Save(slot, live);
        var body = File.ReadAllText(slot).Replace("Flyboyz 2\n","Flyboyz 1\n");
        File.WriteAllText(slot,body);
        Check(new StoryRoute(ProgressFile.Load(slot)).Chapter == row.Id,"v1 " + row.Id);
        row.Seed(live);
    }
    Check(live.Points == 5, "before rally");
    foreach (var fact in StoryTable.Rally) live.MarkOnce(fact);
    Check(live.Points == StoryTable.Budget && live.Points == 6,"six rewards");
    live.CombatProbe = () => CampaignProgress.Threat(false,false,30,true);
    Check(!live.Spend(Talent.Strength) && CampaignProgress.Threat(true,false,99,false) &&
        CampaignProgress.Threat(false,true,99,false), "combat gate");
    live.CombatProbe = () => CampaignProgress.Threat(false,false,30,false);
    foreach (Talent t in Enum.GetValues<Talent>()) for(int i=0;i<2;i++) Check(live.Spend(t),"spend after fight");
    ProgressFile.Save(slot, live);
    var full = ProgressFile.Load(slot);
    Check(full.Points == 0 && full.Rank(Talent.Toughness)==2,"load events before ranks");
    string stats = Path.ChangeExtension(slot,".stats");
    File.WriteAllText(stats,"record");
    File.WriteAllText(stats+".bak","backup");
    string ext = ProgressFile.NewGame(slot);
    foreach(var file in new[] { slot,slot+".bak",stats,stats+".bak" })
    {
        Check(File.Exists(file+ext),"archive");
        File.Delete(file+ext);
    }
    Check(new StoryRoute(ProgressFile.Load(slot)).Frontier == Opening,"new game");
    using var names = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"Names.json")));
    var events = names.RootElement.GetProperty("event").EnumerateArray().Select(v=>v.GetString()).ToHashSet();
    var ids = names.RootElement.GetProperty("chapter").EnumerateArray().Select(v=>v.GetString()).ToHashSet();
    foreach(var row in StoryTable.Rows)
        Check(ids.Contains(row.Id) && row.Facts.Concat(row.Rewards).All(events.Contains) &&
            (row.Requires == null || row.Facts.Contains(row.Requires)), "unregistered " + row.Id);
    var lessons = StoryTable.Rows.SelectMany(r=>r.Gear).ToHashSet();
    foreach(var w in Enum.GetValues<Weapon>())
        if (w >= Weapon.Staff) Check(lessons.Contains(WeaponRow.For(w).Lesson),"missing lesson "+w);
}
finally { File.Delete(slot); File.Delete(slot + ".bak"); }
