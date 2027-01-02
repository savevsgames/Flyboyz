using System;
using static System.Math;

namespace Flyboyz.Core
{
    public enum FlightSound { Wings, Light, Heavy, Block, Parry, Warning, SlowIn, SlowOut, Throw, Reel, Alert }

    // Original mono effects, rendered once when the player loads. No sample files or music.
    public static class FlightSoundBank
    {
        public const int Rate = 24000;
        private const double Turn = 2 * PI;

        public static float WingPitch(float speed, float cruise) =>
            .83f + .32f * Math.Clamp(speed / Math.Max(1, cruise), 0, 2);

        private static double Duration(FlightSound cue) => cue switch
        {
            FlightSound.Wings => .5,
            FlightSound.Light => .125,
            FlightSound.Heavy => .28,
            FlightSound.Block => .14,
            FlightSound.Parry => .34,
            FlightSound.Warning => .23,
            FlightSound.SlowIn or FlightSound.SlowOut => .42,
            FlightSound.Throw => .32,
            FlightSound.Reel => .26,
            FlightSound.Alert => .37,
            _ => throw new ArgumentOutOfRangeException(nameof(cue))
        };

        public static float[] Render(FlightSound cue)
        {
            int length = (int)Round(Rate * Duration(cue));
            var data = new float[length];
            uint seed = 1701u + (uint)cue;
            double air = 0;
            for (int i = 0; i < length; ++i)
            {
                double t = (double)i / Rate;
                // All modulation fits an integer number of turns in this half-second loop.
                if (cue == FlightSound.Wings)
                {
                    double wing = Turn * 196 * t + .37 * Sin(Turn * 8 * t);
                    data[i] = (float)((.44 * Sin(wing) + .23 * Sin(2 * wing) + .13 * Sin(5 * wing))
                        * (.83 + .16 * Sin(Turn * 6 * t)));
                    continue;
                }

                seed = unchecked(1664525u * seed + 1013904223u);
                double noise = (seed >> 8) / 8388608.0 - 1;
                air += .14 * (noise - air);
                double x = (double)i / (length - 1);
                double swell = Sin(PI * x);
                double Thud(double low, double drop) =>
                    Sin(Turn * low * t + drop * (1 - Exp(-65 * t)));
                double tone = cue switch
                {
                    FlightSound.Light => (.49 * Thud(129, 16) + .38 * noise) * Exp(-5 * x),
                    FlightSound.Heavy => .64 * Thud(68, 22) * Exp(-4 * x) + .34 * noise * Exp(-14 * x),
                    FlightSound.Block => (.36 * Sin(Turn * 421 * t) + .45 * noise) * Exp(-6 * x),
                    FlightSound.Parry => (.28 * Sin(Turn * 1670 * t) + .20 * Sin(Turn * 2591 * t)
                        + .23 * noise * Exp(-30 * x)) * Exp(-4.2 * x),
                    FlightSound.Warning => .27 * Sin(Turn * (510 + 300 * x) * t) * swell,
                    FlightSound.SlowIn => (.9 * air + .17 * Sin(Turn * (710 - 320 * x) * t)) * swell,
                    FlightSound.SlowOut => (.9 * air + .17 * Sin(Turn * (70 + 320 * x) * t)) * swell,
                    FlightSound.Throw => (.97 * air + .13 * noise) * swell * swell,
                    FlightSound.Reel => (.34 * noise + .24 * Sin(Turn * 825 * t))
                        * Pow(.5 + .5 * Sin(Turn * (28 + 23 * x) * t), 4) * (1 - x),
                    FlightSound.Alert => .32 * Sin(Turn * (840 + 210 * x) * t)
                        * Pow(Sin(2 * PI * x), 2),
                    _ => 0
                };
                double edge = Min(1, Min(i / 24.0, (length - 1 - i) / 192.0));
                data[i] = (float)(tone * edge);
            }
            return data;
        }
    }
}
