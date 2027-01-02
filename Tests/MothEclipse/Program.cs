using System;
using System.Numerics;
using Flyboyz.Core;

static void Check(bool ok, string reason)
{
    if (!ok) throw new Exception(reason);
}

var state = new MothEclipse();
Check(!state.Step(1, false, false, 2, true), "loitering");
Check(!state.Step(.4f, true, false, 5, true), "short focus");
Check(!state.Step(.2f, false, false, 5, true) && state.Focus == 0, "lost lock");
Check(!state.Step(1, true, false, 2, false), "wall");
Check(!state.Step(1, true, true, 30, true), "too far");
Check(!state.Step(.3f, true, false, 6, true) && state.Step(.3f, true, false, 6, true), "focus");
Check(!state.Step(1, true, true, 2, true) && state.Revealed, "only once");
state.Reset();
Check(!state.Revealed && state.Focus == 0 && !state.Step(0, false, true, 8, false), "retry and occlusion");
Check(state.Step(0, false, true, 8, true), "squad assist");

var group = new EnemyGroup<int>(-Vector3.One * 15, Vector3.One * 15, MothEclipse.RetreatSeconds);
int[] actors = new int[MothEclipse.Count];
for (int i = 0; i < actors.Length; i++)
{
    Vector3 slot = MothEclipse.Slot(i);
    Check(group.Ring.Clamp(slot) == slot, "inside");
    for (int j = 0; j < i; j++)
        Check(Vector3.Distance(slot, MothEclipse.Slot(j)) >= SparringRing.Separation, "separation");
    group.Join(actors[i] = i);
}
group.Step(actors, 0);
Check(group.Lead == 0, "one lead");
group.Hurt(0, 0);
group.Step(actors, .2);
Check(group.Lead == 1, "rotate");
foreach (int actor in actors) group.Hurt(actor, 1);
group.Step(actors, 1.1);
Check(group.Lead == -1, "retreat");
group.Step(actors, 3);
Check(group.Lead >= 0, "recover");
group.Reset();
Check(!group.Contains(0), "clean retry");
Console.WriteLine("Eclipse focus, assist, retry and six-moth group passed.");
