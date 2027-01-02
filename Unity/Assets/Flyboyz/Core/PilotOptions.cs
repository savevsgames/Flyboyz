using System;

namespace Flyboyz.Core
{
    public enum OptionRow { MouseSpeed, InvertPitch, Volume, Health }

    public sealed class PilotOptions
    {
        public const float SpeedStep = .25f, Minimum = .25f, Maximum = 3f;
        public float MouseSpeed { get; private set; }
        public bool InvertPitch { get; private set; }
        public int VolumePercent { get; private set; }
        public bool Health { get; private set; }
        public float PitchSpeed => InvertPitch ? -MouseSpeed : MouseSpeed;

        public PilotOptions(float speed, bool invert, float volume, bool health)
        {
            MouseSpeed = float.IsFinite(speed) ? Math.Clamp(speed, Minimum, Maximum) : 1f;
            InvertPitch = invert;
            VolumePercent = float.IsFinite(volume) ? (int)Math.Round(Math.Clamp(volume, 0f, 1f) * 100) : 100;
            Health = health;
        }

        public void Adjust(OptionRow row, int direction)
        {
            int step = Math.Sign(direction);
            if (step == 0) return;
            switch (row)
            {
                case OptionRow.MouseSpeed:
                    MouseSpeed = Math.Clamp(MouseSpeed + SpeedStep * step, Minimum, Maximum);
                    break;
                case OptionRow.InvertPitch: InvertPitch = !InvertPitch; break;
                case OptionRow.Volume: VolumePercent = Math.Clamp(VolumePercent + 5 * step, 0, 100); break;
                case OptionRow.Health: Health = !Health; break;
                default: throw new ArgumentOutOfRangeException(nameof(row));
            }
        }
    }
}
