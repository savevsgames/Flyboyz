using System;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text.Json;
using Flyboyz.Core;

void Check(bool ok, string why) { if (!ok) throw new Exception(why); }
using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"LiftStudy.json")));
var arena = json.RootElement.GetProperty("arena");
Vector3 V(JsonElement v) => new Vector3(v[0].GetSingle(),v[1].GetSingle(),v[2].GetSingle());
var markers = json.RootElement.GetProperty("rooms")[0].GetProperty("markers").EnumerateArray()
    .ToDictionary(m => m.GetProperty("key").GetString(), m => V(m.GetProperty("centre")));
var m = new LiftMission(key => markers[key]);
var lane = arena.GetProperty("lane");
var height = arena.GetProperty("height");
var route = arena.GetProperty("escape");
Check(m.Centre == V(arena.GetProperty("centre")) && m.Stud == V(route[0]) && m.Turn == V(route[1]) &&
    m.Exit == V(route[2]) && LiftMission.Inner == lane[0].GetSingle() && LiftMission.Outer == lane[1].GetSingle() &&
    LiftMission.Low == height[0].GetSingle() && LiftMission.High == height[1].GetSingle() &&
    LiftMission.Footprint == arena.GetProperty("footRadius").GetSingle() &&
    LiftMission.SoftEdge == arena.GetProperty("softRadius").GetSingle(), "lift survey");
Check(m.Stud.X - 4 > V(arena.GetProperty("landing").GetProperty("high")).X + 1 &&
    m.Turn.X == m.Exit.X && Vector3.Distance(m.Hook,m.Centre + new Vector3(0,8,-22)) <= WeaponRow.For(Weapon.Reel).Reach,
    "east safety margin and reel acquisition");
Vector3 At(float radius, double angle, float y=8) =>
    m.Centre + new Vector3(radius*(float)Math.Cos(angle),y,radius*(float)Math.Sin(angle));
foreach (int hz in new[]{30,60,144})
foreach (int speed in new[]{20,40})
foreach (float r in new[]{16,22,30})
foreach (int sign in new[]{-1,1})
{
    m.Reset();
    var first = m.Shipment(false);
    var second = m.Shipment(true);
    Check(m.Departure == 0 && m.Rise == 0 && first.X > second.X, "reset teams and Stiltz");
    int samples = (int)Math.Ceiling(2*Math.PI*r*hz/speed);
    for(int i=0;i<=3*samples;i++)
    {
        if(i < 3*samples) Check(m.Stage == LiftStage.Orbit, "early fall");
        m.Step(At(r,sign*i*2*Math.PI/samples,sign==1?4:16),true,1d/hz);
    }
    Check(m.Stage == LiftStage.Clear,"three turns");
    m.Step(m.Centre,false,2);
    Check(m.Stage == LiftStage.Clear,"no fall near pilot");
    m.Step(m.Stud,false,.01);
    m.Step(m.Centre,false,1);
    Check(m.Stage == LiftStage.Clear,"abort unsafe fall");
    m.Step(m.Stud,false,.01);
    m.Step(m.Stud,false,1);
    Check(m.Stage == LiftStage.Down,"safe landing");
    m.Hit(3,StrikeWeight.Heavy);
    Check(m.Health == 4,"double damage");
    Check(m.Shipment(false).X > first.X && m.Shipment(true) == second, "first team leaves while second waits");
    m.Hit(4,StrikeWeight.Light);
    m.Step(m.Exit,false,1);
    Check(m.Stage == LiftStage.Lane,"no skipping lane");
    m.Step(m.Turn,false,1);
    Check(m.Shipment(true).X > second.X && m.Rise == 0, "second team moves while Stiltz stays down");
    m.Step(m.Exit,false,1);
    Check(m.Stage == LiftStage.Complete && m.Rise == 1 && m.Departure > 0, "Stiltz gets up after the kid turns");
    m.Step(m.Exit,false,2);
    Check(m.Departure == 1 && m.Shipment(true).X > m.Exit.X, "Stiltz retreats, flasks leave");
}
foreach (var invalid in new[]{At(15,0),At(31,0),At(22,0,3),At(22,0,17),At(22,Math.PI)})
{
    m.Reset();
    for(int i=0;i<=72;i++) m.Step(At(22,i*Math.PI/36),true,.01);
    m.Step(invalid,true,.01);
    Check(m.Turns==0,"off course or across the feet");
}
m.Reset();
m.Hit(10,StrikeWeight.Heavy);
Check(m.Health==10 && m.Stage==LiftStage.Orbit,"retry and immunity");
for(int i=0;i<=216;i++) m.Step(At(22,i*Math.PI/36),true,.01);
m.Step(m.Stud,false,.01);
m.Step(m.Stud,false,1);
m.Hit(1,StrikeWeight.Light);
m.Step(m.Head,false,5);
Check(m.Stage==LiftStage.Orbit && m.Health==9,"second wrap retains damage");
var ledger = new CampaignProgress();
ledger.MarkOnce(LiftMission.Stiltz);
m.Reset(ledger);
Check(m.Health == 0 && m.Stage == LiftStage.Lane && m.Shipment(false).X > m.Exit.X, "continue after Stiltz");
m.Step(m.Entry, false, .2);
m.Step(m.Turn, false, .1);
m.Step(m.Exit, false, 1);
Check(m.Stage == LiftStage.Complete && m.Departure > 0, "leave the yard without repeating the boss");
m.Reset(new CampaignProgress());
Check(m.Health == LiftMission.Maximum && m.Stage == LiftStage.Orbit, "fresh replay still fights Stiltz");
Console.WriteLine("Lift study matched. 36 routes, six feet, reel, drop safety, recovery, retry and extraction passed.");
