using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Flyboyz.Core;

static void Check(bool condition, string label)
{
    if (!condition) throw new Exception(label);
}

static void Reject<T>(Action action) where T : Exception
{
    try { action(); }
    catch (T) { return; }
    throw new Exception("Expected " + typeof(T).Name);
}

string folder = Directory.CreateTempSubdirectory().FullName;
string path = Path.Combine(folder, "campaign.sav");
const string briefing = "event.opening.briefing";
const string lesson = "event.training.lesson";
try
{
    CampaignProgress state = ProgressFile.Load(path);
    Check(state.Points == 0 && !state.Spend(Talent.Strength), "no starting points");
    Check(!state.MarkOnce("invalid\nid") && !state.Advance(-1, 0) && !state.Advance(6, 0), "bounds");
    Check(state.Advance(2, 0) && state.MarkOnce(briefing), "training briefing");
    ProgressFile.Save(path, state);
    state = ProgressFile.Load(path);
    Check(state.OpeningStep == 2 && state.HasSeen(briefing) && !state.MarkOnce(briefing), "once only");
    Check(state.Advance(3, 0) && state.Points == 1 && state.Spend(Talent.Strength), "training reward");
    Check(state.Advance(3, 0) && state.Points == 0 && !state.Advance(2, 0), "retry");
    Check(!state.Advance(4, 0) && !state.Advance(5, RescueCheckpoint.Protected), "mismatched phase");
    for (int i = 0; i <= 4; i++)
    {
        var checkpoint = (RescueCheckpoint)i;
        Check(state.Advance(Math.Min(3 + i, 5), checkpoint), "advance");
        ProgressFile.Save(path, state);
        state = ProgressFile.Load(path);
        var rescue = new RescueMission(state.Checkpoint);
        Check(state.Checkpoint == checkpoint && state.Points == i / 2, "points at checkpoint");
        Check(rescue.ControlledActor == (i == 0 ? RescueMission.Dad : i == 1 ? null : RescueMission.Kid), "handoff");
        Check(rescue.DoorOpen == (i >= 3) && state.HasSeen(briefing), "door and dialogue");
    }
    Check(state.Spend(Talent.Strength) && !state.Spend(Talent.Strength) && state.Points == 1, "rank cap");
    Check(!state.Spend((Talent)3) && !state.Advance(5, RescueCheckpoint.Released), "invalid requests");

    int legal = 0;
    for (int a = 0; a <= 2; a++)
    for (int b = 0; b <= 2; b++)
    for (int c = 0; c <= 2; c++)
    {
        state = new CampaignProgress();
        state.Advance(5, RescueCheckpoint.Regrouped);
        state.MarkOnce(lesson);
        bool purchased = true;
        foreach (Talent talent in Enum.GetValues<Talent>())
            for (int i = 0; i < new[] { a, b, c }[(int)talent]; i++) purchased &= state.Spend(talent);
        Check(purchased == (a + b + c <= 3), "budget");
        Check(state.HasSeen(lesson), "talents never gate story");
        if (!purchased) continue;
        legal++;
        ProgressFile.Save(path, state);
        state = ProgressFile.Load(path);
        Check(state.HasSeen(lesson) && state.Points == 3 - a - b - c, "lesson and wallet");
        Check(state.DetectionScale == 1 - .1f * a && state.ImpactScale == 1 + .1f * b &&
              state.HealthScale == 1 + .1f * c, "modifiers");
    }
    Check(legal == 17, "all opening builds");
    ProgressFile.Save(path, state);
    File.AppendAllText(path, "damage");
    state = ProgressFile.Load(path);
    Check(state.HasSeen(lesson), "fallback");
    ProgressFile.Save(path, state);
    File.Delete(path);
    Check(ProgressFile.Load(path).HasSeen(lesson), "backup survives repair");
    File.Delete(path + ".bak");
    foreach (string body in new[] { "54003", "40000", "54000\nevent.a\nevent.a" })
    {
        string hash = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(body)));
        File.WriteAllText(path, $"Flyboyz 1\n{hash}\n{body}");
        Reject<InvalidDataException>(() => ProgressFile.Load(path));
    }
    string old = "54222";
    File.WriteAllText(path, $"Flyboyz 1\n{Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(old)))}\n{old}");
    Check(ProgressFile.Load(path).Points == 0, "refund removed budget");
    File.WriteAllText(path, "Flyboyz 3\nfuture");
    Reject<NotSupportedException>(() => ProgressFile.Load(path));
    Reject<NotSupportedException>(() => ProgressFile.Save(path, state));
    Check(File.ReadAllText(path) == "Flyboyz 3\nfuture", "future save preserved");
    Console.WriteLine("Progress passed: 27 allocations, 17 affordable, handoff, retry, recovery and version checks.");
}
finally { Directory.Delete(folder, true); }
