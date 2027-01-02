using Flyboyz.Core;
using UnityEngine;

namespace Flyboyz.Runtime
{
    // These belong to the device, independent of the campaign and its replay ledger.
    public static class PilotPreferences
    {
        private const string Speed = "Flyboyz.MouseSpeed", Invert = "Flyboyz.InvertPitch",
            Volume = "Flyboyz.Volume", Damage = "Flyboyz.Health";

        public static bool HealthOr(bool fallback) => PlayerPrefs.GetInt(Damage, fallback ? 1 : 0) != 0;

        public static PilotOptions Read(bool currentHealth) => new PilotOptions(
            PlayerPrefs.GetFloat(Speed, 1f), PlayerPrefs.GetInt(Invert, 0) != 0,
            PlayerPrefs.GetFloat(Volume, 1f), currentHealth);

        // Only write the changed preference. Turning down the volume in training
        // must never carry training's default of unlimited health into the story.
        public static void Write(OptionRow row, PilotOptions options)
        {
            switch (row)
            {
                case OptionRow.MouseSpeed: PlayerPrefs.SetFloat(Speed, options.MouseSpeed); break;
                case OptionRow.InvertPitch: PlayerPrefs.SetInt(Invert, options.InvertPitch ? 1 : 0); break;
                case OptionRow.Volume: PlayerPrefs.SetFloat(Volume, options.VolumePercent / 100f); break;
                case OptionRow.Health: PlayerPrefs.SetInt(Damage, options.Health ? 1 : 0); break;
            }
        }
    }
}
