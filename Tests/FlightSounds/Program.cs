using System;
using System.Collections.Generic;
using System.Linq;
using Flyboyz.Core;
using static Flyboyz.Core.FlightSoundBank;

void Check(bool pass, string message)
{
    if (!pass) throw new Exception(message);
}

var sounds = new List<float[]>();
foreach (FlightSound cue in Enum.GetValues(typeof(FlightSound)))
{
    var samples = Render(cue);
    Check(samples.Length >= Rate / 10 && samples.Length <= Rate / 2, "length");
    Check(samples.All(s => float.IsFinite(s) && Math.Abs(s) < 1), "headroom");
    Check(samples[0] == 0, "starts cleanly");
    if (cue == FlightSound.Wings)
    {
        Check(Math.Abs(samples[^1] + samples[1]) < .001, "loop slope");
        Check(Math.Abs(samples.Average()) < .001, "wing DC offset");
    }
    else Check(samples[^1] == 0, "one-shot fade");
    Check(samples.SequenceEqual(Render(cue)), "deterministic render");
    Check(!sounds.Any(previous => samples.SequenceEqual(previous)), "distinct cues");
    double rms = Math.Sqrt(samples.Average(s => s * s));
    Check(rms > .025 && rms < .4, "cue level " + cue);
    Console.WriteLine($"{cue,-10} {samples.Length * 1000 / Rate} ms  RMS {rms:F3}");
    sounds.Add(samples);
}
Check(sounds.Count == 11, "full set");
Check(WingPitch(-1,20) == WingPitch(0,20) && WingPitch(0,20) < WingPitch(20,20) &&
    WingPitch(20,20) < WingPitch(40,20) && WingPitch(100,20) == WingPitch(40,20), "pitch follows speed");
Check(WingPitch(40,40) == WingPitch(20,20), "profile scaling");
