using System;
using System.Numerics;
using Flyboyz.Core;

internal static class Program
{
    private static int checks;

    private static void Check(bool ok, string reason)
    {
        if (!ok) throw new Exception(reason);
        checks++;
    }

    private static TargetSample At(float x, float y, float z, float distance, bool clear = true) =>
        new TargetSample(new Vector3(x, y, z), distance, clear);

    private static void Main()
    {
        var samples = new[] { At(0, 0, 10, 6), At(2, 0, 7, 3), At(0, 3, 9, 5) };
        var right = Vector2.UnitX;
        var up = Vector2.UnitY;
        int Pick(int current, Vector2 held = default, bool click = true) =>
            TargetSelection.Pick(samples, current, held, click);

        Check(Pick(-1) == 0, "centre beats nearer");
        Check(Pick(-1, right) == 0, "first strike aims at reticle even while moving");
        Check(Pick(0, right) == 1 && Pick(0, up) == 2, "directional chain");
        Check(Pick(0, -right) == 0 && Pick(0, -up) == 0, "circle without dropping lock");
        Check(Pick(0, right * .1f) == 0, "dead zone");
        Check(Pick(0, right, false) == 1 && Pick(0, -right, false) == 0, "directional Tab");
        Check(Pick(-1, default, false) == 1 && Pick(1, default, false) == 2 &&
            Pick(2, default, false) == 0 && Pick(0, default, false) == 1, "nearest-first wrap");
        samples[1] = At(2, 0, 7, 3, false);
        Check(Pick(0, right) == 0 && Pick(0, default, false) == 2, "wall blocks switch");
        samples[0] = At(0, 0, 10, 6, false);
        Check(Pick(0) == 2, "invalid lock cannot keep covered target");
        samples[2] = At(0, 0, -10, 6);
        Check(Pick(-1) == -1 && Pick(-1, default, false) == 2, "Tab can acquire behind camera");
        samples[2] = At(5, 0, 10, 7);
        Check(Pick(-1) == -1, "outside 25 degrees");
        samples[2] = At(0, 0, 12, 24);
        Check(Pick(-1) == 2, "inclusive acquisition");
        samples[2] = At(0, 0, 12, 30);
        Check(Pick(-1) == -1 && Pick(2) == 2, "retain without acquiring");
        samples[2] = At(0, 0, 12, 30.01f);
        Check(Pick(2) == -1, "out of reach");
        samples[0] = samples[1] = At(0, 0, 5, 5);
        Check(Pick(-1) == 0 && Pick(0, default, false) == 1, "stable tie");
        Check(Pick(0, up) == 0, "overlapping projection");
        samples[0] = At(2, 0, 5, 5);
        samples[1] = At(3, 0, 10, 6);
        Check(Pick(0, -right) == 1, "perspective rather than world X");
        var chain = new StrikeChain();
        Check(chain.Press(0) == StrikeKind.Punch && chain.Press(.25) == StrikeKind.Punch &&
            chain.Press(.6) == StrikeKind.Kick && chain.Count == 3, "punch punch kick");
        Check(chain.Press(1.41) == StrikeKind.Punch && chain.Count == 1, "expired chain");
        chain.Reset();
        Check(chain.Count == 0, "release resets chain");
        Console.WriteLine($"{checks} targeting checks passed");
    }
}
