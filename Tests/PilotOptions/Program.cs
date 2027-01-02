using System;
using Flyboyz.Core;

void Check(bool pass, string message)
{
    if (!pass) throw new Exception(message);
}

var options = new PilotOptions(1, false, 1, true);
Check(options.MouseSpeed == 1 && options.PitchSpeed == 1 && options.VolumePercent == 100 && options.Health, "defaults");
options.Adjust(OptionRow.MouseSpeed, 1);
options.Adjust(OptionRow.InvertPitch, -1);
options.Adjust(OptionRow.Volume, -1);
options.Adjust(OptionRow.Health, 1);
Check(options.MouseSpeed == 1.25f && options.PitchSpeed == -1.25f &&
    options.VolumePercent == 95 && !options.Health, "independent changes");
foreach (OptionRow row in Enum.GetValues(typeof(OptionRow))) options.Adjust(row, 0);
var restored = new PilotOptions(options.MouseSpeed, options.InvertPitch, options.VolumePercent / 100f, options.Health);
Check(restored.PitchSpeed == -1.25f && restored.VolumePercent == 95 && !restored.Health, "round trip");
for (int i = 0; i < 50; i++)
{
    restored.Adjust(OptionRow.MouseSpeed, -1);
    restored.Adjust(OptionRow.Volume, -1);
}
Check(restored.PitchSpeed == -.25f && restored.VolumePercent == 0, "lower bounds");
for (int i = 0; i < 50; i++)
{
    restored.Adjust(OptionRow.MouseSpeed, 1);
    restored.Adjust(OptionRow.Volume, 1);
}
Check(restored.PitchSpeed == -3f && restored.VolumePercent == 100, "upper bounds");
var bad = new PilotOptions(float.NaN, false, float.PositiveInfinity, false);
Check(bad.MouseSpeed == 1 && bad.VolumePercent == 100 && !bad.Health, "invalid preferences");
Console.WriteLine("Pilot options passed defaults, independent changes, reload, limits and invalid input.");
