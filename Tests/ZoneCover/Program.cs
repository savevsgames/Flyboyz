using System;
using Flyboyz.Core;
using static Flyboyz.Core.StrikeZone;
using static Flyboyz.Core.StrikeWeight;
using static Flyboyz.Core.AttackOutcome;
var cover = new ZoneCover();
var clock = new FlyTime();
clock.Set(0,true,true,true);
void Check(bool ok) { if (!ok) throw new Exception("zone cover"); }
AttackOutcome Tap(double time, StrikeZone zone) =>
    cover.Contact(EnemyState.Open,zone,Light,clock.EnemyTime(time),ZoneCover.Seconds);
Check(Tap(0,Low)==Hit && Tap(3.99,Low)==Blocked && Tap(4,Low)==Hit);
Check(Tap(4.1,High)==Hit && Tap(4.2,Low)==Hit && Tap(4.3,StrikeZone.None)==Hit);
Check(cover.Contact(EnemyState.Attacking,Low,Light,1.1,1)==Blocked);
Check(cover.Contact(EnemyState.Parrying,Low,Heavy,1.11,1)==Parried && cover.At(1.11)==Low);
Check(cover.Contact(EnemyState.Attacking,Low,Heavy,1.12,1)==GuardBroken && cover.At(1.12)==StrikeZone.None);
Check(cover.Contact(EnemyState.Open,Low,Light,1.13,1)==Hit);
Check(cover.Contact(EnemyState.Open,Low,Heavy,1.14,1)==GuardBroken && cover.At(1.14)==StrikeZone.None);
Check(cover.Contact(EnemyState.Attacking,High,Heavy,1.2,1)==GuardBroken && cover.At(1.2)==StrikeZone.None);
Check(Tap(5,Middle)==Hit && cover.Contact(EnemyState.Parrying,High,Light,1.3,1)==Parried);
cover.Reset();
Check(cover.At(1.4)==StrikeZone.None && cover.Contact(EnemyState.Open,High,Light,1.4,0)==Hit && cover.At(1.4)==StrikeZone.None);
Console.WriteLine("Last zone, changing aim, Fly Time expiry, parry, guard break and reset passed.");
