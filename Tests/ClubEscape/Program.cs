using System;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text.Json;
using Flyboyz.Core;

static void Check(bool value, string reason)
{
    if (!value) throw new Exception(reason);
}
static Vector3 Point(JsonElement p) => new Vector3(p[0].GetSingle(), p[1].GetSingle(), p[2].GetSingle());

using var file = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "JanuarySites.json")));
var layout = file.RootElement.GetProperty("rooms").EnumerateArray().ToDictionary(r => r.GetProperty("key").GetString());
var ranks = layout["room.shiter.study_ranks"];
var duel = layout["room.shiter.study_duel"];
static Vector3 Find(JsonElement room, string name)
{
    bool socket = name.StartsWith("socket.", StringComparison.Ordinal);
    var entries = room.GetProperty(socket ? "markers" : "parts").EnumerateArray();
    var part = entries.Single(p => p.GetProperty("key").GetString() == (socket ? name.Substring(7) : name));
    return Point(part.GetProperty("centre"));
}

bool Clear(Vector3 a, Vector3 b, Vector3 margin)
{
    foreach (var room in new[] { layout["room.shiter.study_floor"], ranks, duel })
    foreach (var box in room.GetProperty("parts").EnumerateArray())
    {
        if (!box.GetProperty("solid").GetBoolean()) continue;
        var center = Point(box.GetProperty("centre"));
        var half = Point(box.GetProperty("size")) / 2 + margin;
        int steps = Math.Max(1, (int)Math.Ceiling(Vector3.Distance(a,b) * 10));
        for (int i = 0; i <= steps; ++i)
        {
            var d = Vector3.Abs(Vector3.Lerp(a,b,i/(float)steps) - center);
            if (d.X <= half.X && d.Y <= half.Y && d.Z <= half.Z) return false;
        }
    }
    return true;
}

var body = new Vector3(.54f,.92f,.54f);
var mission = new ClubEscape(id => Find(ranks,id), id => Find(duel,id));
Vector3 Brace(int tank) => mission.Valve(tank) - new Vector3(0,4,9);
void Arm(int last)
{
    mission.Reset();
    Check(mission.Step == ClubStep.Tanks, "fresh approach");
    int first = 1-last;
    Check(mission.Hit(first,StrikeKind.Punch,StrikeWeight.Light,Brace(first)) &&
        mission.Integrity(first) == 1, "crack");
    Check(mission.Hit(first,StrikeKind.Punch,StrikeWeight.Light,Brace(first)) &&
        !mission.Hit(first,StrikeKind.Kick,StrikeWeight.Heavy,Brace(first)), "no double detonation");
    mission.Tick(30,Brace(last),default,Vector3.UnitZ,false);
    Check(mission.Time == 0 && mission.Step == ClubStep.Tanks, "second tank required");
    Check(mission.Hit(last,StrikeKind.Punch,StrikeWeight.Heavy,Brace(last)), "heavy breaks last seal");
    Check(mission.Step == ClubStep.Escape && mission.Chain.Count == 15 &&
        mission.Chain[0].Part == "tank." + first && mission.Chain[1].Part == "tank." + last, "fuse order");
    for (int i = 0; i < 4; ++i)
        foreach (var part in new[] { "run.", "cup.", "crate." })
            Check(mission.Chain.Any(b => b.Part == part + i && b.Start < ClubEscape.Flashover), "no cargo survives");
    Check(!mission.Hit(last,StrikeKind.Punch,StrikeWeight.Heavy,Brace(last)), "single fuse");
}

var front = new ClubBurst("test", Vector3.Zero, 5, 1, 1);
Check(!front.Catches(Vector3.Zero,Vector3.UnitX*10,0,2), "clear before ignition");
Check(front.Catches(-Vector3.UnitX*8, Vector3.UnitX*8,1,2), "cross a growing pulse between frames");
Check(front.Catches(-Vector3.UnitZ*9,Vector3.UnitZ*9,2,3), "cross a full pulse between frames");
Check(!front.Catches(Vector3.UnitY*6,Vector3.UnitY*7,1,3), "miss pulse");
Check(Clear(Brace(0), Brace(1), body), "clear traverse");
Check(Clear(mission.Lookout,mission.Fire,Vector3.Zero), "lookout can see fire");

foreach (int last in new[] { 0,1 })
foreach (int hz in new[] { 30,60,144 })
foreach (int speed in new[] { 20,40,80 })
{
    Arm(last);
    Vector3 at = Brace(last);
    Check(Clear(mission.Start,Brace(1-last),body), "departure path");
    Check(Clear(at,mission.Valve(last),Vector3.Zero) &&
        Vector3.Distance(at,mission.Valve(last)) < WeaponRow.For(Weapon.Pebble).Reach, "targetable seal");
    mission.Tick(0, at, at, Vector3.UnitZ,false);
    Check(mission.Remaining == ClubEscape.Limit, "suspension");
    mission.Tick(3, at, at, Vector3.UnitZ,false);
    Check(mission.Step == ClubStep.Caught, "stationary pilot caught");
    Check(mission.RetryPosition == at, "same side checkpoint");
    mission.Reset();
    Check(mission.Time == 0 && mission.Step == ClubStep.Escape && mission.Integrity(last) == 0, "escape retry");

    void Fly(Vector3 goal)
    {
        Check(Clear(at,goal,body), $"obstructed line {at} -> {goal}");
        Vector3 origin = at;
        int ticks = (int)Math.Ceiling(Vector3.Distance(at,goal)*hz/speed);
        for (int tick = 1; tick <= ticks; tick++)
        {
            at = Vector3.Lerp(origin,goal,tick/(float)ticks);
            mission.Tick(1d/hz, at, at, Vector3.UnitX, true);
        }
    }
    Fly(mission.Vent + Vector3.UnitX * 2);
    Check(mission.Step == ClubStep.Outside && !mission.Failed, $"vent {last}/{hz}/{speed}");
    Fly(mission.Exit);
    Fly(mission.Lookout);
    Check(mission.Step == ClubStep.Lookout, "must turn");
    var face = Vector3.Normalize(mission.Fire-at);
    mission.Tick(11,at,at,face,false);
    Check(mission.Step == ClubStep.Lookout, "blocked view");
    mission.Tick(.1,at,at,-face,true);
    Check(mission.Step == ClubStep.Lookout, "wrong direction");
    mission.Tick(.1,at,at,face,true);
    Check(mission.Step == ClubStep.Complete && mission.RetryPosition == mission.Start, "crew clear, replay");
}

Arm(1);
var wrong = mission.Vent + new Vector3(10,20,0);
mission.Tick(1,wrong,wrong,Vector3.UnitX,false);
Check(mission.Step == ClubStep.Escape, "overflight bypass");
mission.Tick(ClubEscape.Limit,wrong,wrong,Vector3.UnitX,false);
Check(mission.Step == ClubStep.Timeout, "missed vent");
mission.Reset();
var safe = mission.Vent - Vector3.UnitX;
mission.Tick(1,safe,safe,Vector3.UnitX,false);
mission.Tick(8.8,safe,safe,Vector3.UnitX,false);
mission.Tick(.8, mission.Vent + Vector3.UnitX * 10,safe,Vector3.UnitX,false);
Check(mission.Step == ClubStep.Outside, "valid crossing before deadline on late frame");
Console.WriteLine("Club escape passed both tank orders, chain timing, blast sweeps, retries and lookout at 20/40/80 U/s and 30/60/144 Hz.");

var floor = layout["room.shiter.study_floor"];
ClubApproach Front() => new ClubApproach(key => Find(floor,"socket."+key), key => Find(ranks,"socket."+key));
var lessons = new CampaignProgress();
var kit = new WeaponKit(lessons);
Check(!ClubApproach.IssueWeapons(lessons), "do not bypass Jackpot prerequisites");
kit.Teach(Weapon.Staff);
kit.Teach(Weapon.Pebble);
kit.Teach(Weapon.Reel);
Check(ClubApproach.IssueWeapons(lessons) && kit.Learned(Weapon.Needle) && kit.Learned(Weapon.Nunchucks), "issue late weapons together");
Check(!ClubApproach.IssueWeapons(lessons), "do not save repeated lessons");
foreach (string fact in new[]{ ClubApproach.Entered, ClubApproach.Escaped })
{
    var loaded = new CampaignProgress();
    loaded.MarkOnce(fact);
    var inside = Front();
    inside.Restore(loaded);
    Check(!inside.Radio.HazardsPaused && inside.Through && inside.InsideDoor.Z > inside.Gap.Z, "resume past the recruits without replaying the call");
    inside.Move(inside.InsideDoor);
    inside.Move(inside.Handoff);
    Check(inside.Step == ApproachStep.Inside, "resume reaches tanks");
}
var approach = Front();
approach.BeginCall(null);
Check(!approach.Radio.HazardsPaused, "standalone trial");
foreach (bool skipCall in new[] { false, true })
{
    var ledger = new CampaignProgress();
    var radioFront = Front();
    radioFront.BeginCall(ledger);
    Check(radioFront.Radio.HazardsPaused && radioFront.Radio.Current?.Speaker == AtticMission.Mom, "Mom opens radio");
    if (!skipCall)
    {
        Check(!radioFront.Answer(ledger,false) && !ledger.HasSeen(ClubApproach.Call), "wait for Dad");
        Check(radioFront.Radio.Current?.Speaker == RescueMission.Dad && radioFront.Radio.Current.Value.Text.Contains("proud"), "Dad answers");
    }
    Check(radioFront.Answer(ledger,skipCall) && ledger.HasSeen(ClubApproach.Call), "record radio once");
    Check(!radioFront.Answer(ledger,true) && !radioFront.Radio.HazardsPaused, "release controls without duplicate saves");
    var resume = Front();
    resume.Restore(ledger);
    Check(!resume.Radio.HazardsPaused, "resume at the door");
}
var boss = new MantisDuel(key => Find(duel,"socket."+key));
Check(approach.Handoff == mission.Start && mission.Lookout == boss.Entry, "shared sockets");
Check(Clear(approach.Start, approach.Gap, body) && Clear(approach.Gap, approach.Aisle, body) &&
    Clear(approach.Aisle, approach.Handoff, body), "aisle clears floor furniture, doors, straps and cargo");
for (int i=0; i<ClubApproach.Recruits; i++)
{
    var target = approach.Recruit(i);
    if (i>0) Check(target.Z < approach.Recruit(i-1).Z && Vector3.Distance(target,approach.Recruit(i-1))>=2,"ordered queue");
    Check(Vector3.Distance(target, approach.Start) < MothEclipse.Reach &&
        Clear(approach.Start, target, Vector3.One * .92f), "all six slots visible and in reach");
}
foreach (bool stick in new[]{false,true})
    Check(Clear(approach.Post(stick),approach.Post(stick),Vector3.One*1.2f),"clear doorman post");
approach.Move(approach.Handoff);
Check(!approach.Through, "cannot bypass closed curtain");
approach.Reveal();
approach.Move(approach.Start);
Check(!approach.Through, "backwards entry");
var outside = Vector3.UnitX * (ClubApproach.HalfWidth+1);
approach.Move(approach.Gap + outside - Vector3.UnitZ);
approach.Move(approach.Gap + outside + Vector3.UnitZ);
Check(!approach.Through, "must pass through slit");
foreach (int hz in new[] {30,60,144})
foreach (bool call in new[] {true,false})
{
    approach.Reset();
    var curtain = new MothEclipse();
    int tick = 0;
    while (tick++ < hz && !curtain.Step(1f/hz, !call, call, ClubApproach.Approach, true))
        Check(approach.Step == ApproachStep.Curtain, "no early reveal");
    Check(curtain.Revealed && (call ? tick == 1 : tick >= hz*MothEclipse.FocusSeconds), "break formation");
    approach.Reveal();
    approach.Move(approach.Gap + Vector3.UnitZ*5);
    Check(approach.Step == ApproachStep.Aisle && approach.Goal == approach.Aisle, "swept entry");
    approach.Move(approach.Aisle);
    Check(approach.Goal == mission.Start, "tank marker");
    approach.Move(approach.Handoff + Vector3.UnitZ*6);
    Check(approach.Step == ApproachStep.Inside, "swept handoff");
}
Console.WriteLine("Club finale passed both entrances, six recruits and two doormen, bypass rejection, swept transit and both handoffs.");
