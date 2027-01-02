using System;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text.Json;
using Flyboyz.Core;

static void Check(bool yes, string message)
{
    if (!yes) throw new Exception(message);
}

static T Read<T>(string file) => JsonSerializer.Deserialize<T>(
    File.ReadAllText(Path.Combine(AppContext.BaseDirectory, file + ".json")),
    new JsonSerializerOptions { IncludeFields = true });
static Vector3 At(JsonElement a) => new Vector3(a[0].GetSingle(), a[1].GetSingle(), a[2].GetSingle());

var rooms = Read<OpeningRooms>("JoinedOpeningRooms");
var survey = Read<FloodSurvey>("FloodSurvey");
var park = Read<JsonElement>("Park").GetProperty("rooms")[0].GetProperty("parts").EnumerateArray()
    .Where(p => p.GetProperty("solid").GetBoolean())
    .Select(p => (at: At(p.GetProperty("centre")), half: At(p.GetProperty("size")) * .5f)).ToArray();
var first = new MissionSession(new CampaignProgress(), rooms, survey);
try { first.BeginBasket(); throw new Exception("Started before the surface"); }
catch (InvalidOperationException) { }

var progress = new CampaignProgress();
Check(progress.Advance(5, RescueCheckpoint.Regrouped), "return");
var session = new MissionSession(progress, rooms, survey);
session.ClearAmbush();
session.ReachSurface(MissionSession.Return);
var chase = session.BeginBasket();
Check(chase == session.BeginBasket() && chase.Step == BasketStep.Spot, "launch once");
Vector3 spot = chase.Target;
chase.Tick(.1f, spot, false, true);
Check(chase.Step == BasketStep.Spot, "occluded start");
chase.Tick(.1f, spot, true, true);
session.MenuOpen = true;
chase.Tick(1, spot, true, true);
Check(chase.Step == BasketStep.Chase && chase.Target == spot, "pause");
session.MenuOpen = false;
chase.Tick(1, spot, true, false);
Check(chase.Target != spot, "fled");
session.Retry();
Check(chase.Step == BasketStep.Spot && chase.Target == spot, "retry chase");
chase.Tick(.1f, spot, true, false);

void RunToBasket()
{
    for (int i = 0; i < 1200 && chase.Step == BasketStep.Chase; i++)
    {
        chase.Tick(1f / 60, chase.Target, true, true);
        foreach (var part in park)
        {
            Vector3 gap = Vector3.Abs(chase.Target - part.at) - part.half;
            Check(Math.Max(gap.X, Math.Max(gap.Y, gap.Z)) >= .6f, "blocked flight path");
        }
    }
    Check(chase.Step == BasketStep.Drop && chase.Target == chase.Basket, "under basket");
}

RunToBasket();
chase.Tick(.1f, spot, true, true);
chase.Tick(.1f, chase.Target, false, true);
Check(!chase.Captured, "range and cover");
chase.Tick(BasketMission.Window, spot, true, false);
Check(chase.Step == BasketStep.Chase, "miss");
RunToBasket();
int writes = 0;
string slot = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
void Save() { writes++; ProgressFile.Save(slot, session.Progress); }
try
{
    session.Changed += Save;
    chase.Tick(.1f, chase.Target, true, true);
    Check(chase.Step == BasketStep.Caught && writes == 1, "save catch");
    chase.Tick(.1f, chase.Target, true, false);
    Check(!session.Paused, "fresh edge");
    chase.Tick(.1f, chase.Target, true, true);
    Check(session.Paused && chase.Step == BasketStep.Questions, "mandatory lines");
    session.Retry();
    Check(chase.Step == BasketStep.Caught && !session.Paused, "retry interrupted conversation");
    session = new MissionSession(ProgressFile.Load(slot), rooms, survey);
    chase = session.BeginBasket();
    Check(chase.Step == BasketStep.Caught, "reload catch");
    chase.Tick(.1f, chase.Target, true, true);
    int questions = 0;
    while (session.Dialogue.Current is OpeningLine line)
    {
        Check(line.Required && line.Text.StartsWith("DRAFT | ") && line.Trigger == BasketMission.Questions, "script");
        if (line.Text.EndsWith("?")) questions++;
        session.Dialogue.Advance();
    }
    chase.Tick(.1f, chase.Target, true, false);
    Check(questions == 3 && chase.Step == BasketStep.Complete, "full interview");

    session = new MissionSession(ProgressFile.Load(slot), rooms, survey);
    session.Changed += Save;
    chase = session.BeginBasket();
    chase.Tick(.1f, chase.Target, true, true);
    session.Dialogue.Skip();
    chase.Tick(.1f, chase.Target, true, false);
    session.Retry();
    chase.Tick(.1f, chase.Target, true, true);
    Check(writes == 2 && session.Progress.HasSeen(BasketMission.Clue), "skip delivers clue once");
    var loaded = new MissionSession(ProgressFile.Load(slot), rooms, survey);
    Check(loaded.BeginBasket().Step == BasketStep.Complete && loaded.Finished, "persistent completion");
}
finally { File.Delete(slot); File.Delete(slot + ".bak"); }
Console.WriteLine("Basket chase, geometry, miss, capture, questions, skip and save recovery passed.");
