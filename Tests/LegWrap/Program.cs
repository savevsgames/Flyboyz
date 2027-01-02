using System;
using System.Numerics;
using Flyboyz.Core;

void Check(bool ok) { if (!ok) throw new Exception("Wrap regression"); }
var wrap = new LegWrap();
Vector3 At(int i, float h = 2) => new Vector3(5*(float)Math.Cos(i*Math.PI/36),h,5*(float)Math.Sin(i*Math.PI/36));
foreach (int sign in new[] { -1, 1 })
{
    for (int i = 0; i < 216; ++i)
    {
        Check(!wrap.Step(i*.02,At(i*sign),true));
        Check(wrap.Left == 3-i/72);
    }
    Check(wrap.Step(5,At(sign*216),true) && wrap.Fallen && wrap.Left == 0);
    Check(wrap.Damage(2,StrikeWeight.Heavy)==4 && wrap.Damage(2,StrikeWeight.Light)==2);
    wrap.Step(9.99,At(0),false);
    Check(wrap.Fallen);
    wrap.Step(10,At(0),false);
    Check(!wrap.Fallen && wrap.Damage(2,StrikeWeight.Heavy)==2);
}
foreach (var reason in new[] { "release", "reverse", "high", "low", "leg", "cross" })
{
    wrap.Reset();
    for (int i = 0; i <= 144; i++) wrap.Step(i*.01,At(i),true);
    Check(wrap.Left == 1);
    var end = reason switch
    {
        "reverse" => At(143), "high" => At(145,4.1f), "low" => At(145,-.1f),
        "leg" => new Vector3(1.5f,2,0), "cross" => At(180), _ => At(145)
    };
    wrap.Step(2,end,reason!="release");
    Check(wrap.Left==3);
}
Console.WriteLine("Three laps either way, branch cuts, reset, swept legs, fall and heavy damage passed");
