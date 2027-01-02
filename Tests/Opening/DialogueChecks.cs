using System;
using System.Text.Json;
using Flyboyz.Core;
using static Flyboyz.Core.OpeningMission;

static class DialogueChecks
{
    public static void Run(JsonElement names)
    {
        void Check(bool ok) { if (!ok) throw new Exception("Dialogue assertion failed"); }
        foreach (var line in OpeningScript.Lines)
        {
            Check(names.GetProperty("actor").ToString().Contains(line.Speaker));
            Check(names.GetProperty("event").ToString().Contains(line.Trigger));
            Check(line.Text.StartsWith("DRAFT | "));
        }
        var talk = new OpeningDialogue();
        talk.Begin(Arrival);
        Check(!talk.HazardsPaused && talk.Current?.Speaker == RescueMission.Kid);
        talk.Begin(Briefing);
        Check(talk.HazardsPaused && talk.Current?.Trigger == Briefing);
        talk.Advance();
        Check(talk.HazardsPaused);
        talk.Begin(Ceremony);
        talk.Skip();
        Check(talk.HazardsPaused && talk.Current?.Trigger == Ceremony);
        talk.Advance();
        talk.Begin(Ceremony);
        Check(!talk.HazardsPaused && talk.Current == null);
        talk.Begin(Extract);
        talk.Skip();
        Check(talk.Current == null && !talk.HazardsPaused);
        Console.WriteLine("Opening script and skip checks passed");
    }
}
