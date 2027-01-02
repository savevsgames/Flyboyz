using System;
using System.IO;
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
    void Reload(StoryChapter expected)
    {
        ProgressFile.Save(slot, route.Save);
        route = new StoryRoute(ProgressFile.Load(slot));
        Check(route.Chapter == expected && !route.Replaying, "continue " + expected);
        foreach (StoryChapter c in Enum.GetValues<StoryChapter>())
            Check(route.Reached(c) == (c <= expected && c < Finished), "menu gate " + c);
        if (expected != Opening) Check(route.Playing.Rank(Talent.Strength) == 1, "lost rank");
        Console.WriteLine("Saved and restored " + expected);
    }
    Check(!route.Select(Attic) && !route.Complete(Opening) && !route.Complete(Mill), "premature jump");
    Reload(Opening);
    // MissionSession separately checks all steps leading to this handoff.
    Check(route.Playing.Advance(5, RescueCheckpoint.Regrouped) && route.Playing.Spend(Talent.Strength), "reunion");
    var session = new MissionSession(route.Playing, rooms, flood);
    session.ClearAmbush();
    session.ReachSurface(MissionSession.Return);
    Check(route.Complete(Opening) && !route.Complete(Opening), "surface");
    Reload(Safehouse);
    Check(route.Complete(Safehouse), "Jackpot");
    Reload(Lab);
    Check(new WeaponKit(route.Save).Learned(Weapon.Staff) && !new WeaponKit(route.Save).Learned(Weapon.Reel), "staff only");
    Check(route.Complete(Lab), "archive");
    Reload(Attic);
    var attic = new AtticMission();
    attic.Dialogue.Skip();
    attic.Tick(0,false,false);
    attic.Tick(AtticMission.RestSeconds,false,false);
    attic.Tick(.1f,false,true);
    attic.AssassinDown();
    attic.Dialogue.Skip();
    attic.Tick(0,false,false);
    Check(attic.Step == AtticStep.Complete && route.Complete(Attic), "attic escape");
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
    Reload(Return);
    Check(route.Select(Attic) && route.Replaying, "replay attic");
    Check(route.Complete(Attic) && route.Replaying && !route.Playing.HasSeen(BasketMission.Caught), "fresh chase");
    Check(route.Save.HasSeen(BasketMission.Clue), "saved clue unchanged");
    route.Playing.MarkOnce(BasketMission.Clue);
    Check(route.Complete(Crossing) && !route.Replaying && route.Playing == route.Save, "return to real ledger");
    Check(route.Complete(Return), "resupply");
    Reload(Mill);
    var kit = new WeaponKit(route.Playing);
    Check(kit.Select(Weapon.Staff) && kit.Select(Weapon.Pebble) && kit.Select(Weapon.Reel), "mill loadout");
    Check(route.Complete(Mill) && !route.Complete(Mill), "one escape");
    Reload(Finished);
    Check(route.Select(Opening) && route.Replaying && route.Playing.OpeningStep == 0, "fresh Dad");
    Check(!route.Playing.HasSeen(MissionSession.Surface), "no future story leaked");
    foreach (StoryChapter c in Enum.GetValues<StoryChapter>())
    {
        if (c == Finished) continue;
        Check(route.Select(c) && route.Replaying && new StoryRoute(route.Playing).Frontier == c, "replay " + c);
    }
    Reload(Finished);
}
finally { File.Delete(slot); File.Delete(slot + ".bak"); }
