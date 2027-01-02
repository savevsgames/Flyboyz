using System;
using Flyboyz.Core;

namespace Flyboyz.Presentation.Flight
{
    /// <summary>
    /// Turns forward input and the view's pitch into the level and climb input that FlightController takes, so he
    /// flies where the player looks. No engine calls, so tests can check the arithmetic directly.
    /// Angles are degrees, up positive.
    /// </summary>
    public static class LookFlight
    {
        /// <summary>Looking this close to the horizon is exactly level, with a climb of exactly zero.</summary>
        public const float LevelWithin = 6f;

        /// <summary>From here on the flight angle is the view angle.</summary>
        public const float TrueFrom = 15f;

        /// <summary>On the floor, forward takes off only when looking up more than this.</summary>
        public const float TakeOffAbove = 25f;

        /// <summary>Going down more steeply than this lands him. Shallower skims over the floor.</summary>
        public const float LandBelow = 30f;

        /// <summary>Gap under the soles where he slows down to land.</summary>
        public const float LandHeight = 0.5f;

        /// <summary>Gap a skim settles at.</summary>
        public const float SkimHeight = 0.1f;

        // FlightController keeps its profile private, so both numbers use the faster one. That stays within the
        // landing speed on the slower profile too. The margin keeps rounding from crossing the limit.
        private static readonly FlightTuning Fastest = FlightTuning.Swift;
        private static readonly float LandingInput = 0.99f * FlightGround.RunSpeed / Fastest.Cruise;

        // Easing out of a descent, below the 52 units/s² the weaker brake can manage.
        private const float FlareRate = 45f;
        private const float FlareSoftness = 4.5f;

        public struct Command
        {
            public float Forward;
            public float Strafe;
            public float Climb;
        }

        /// <summary>The flight angle for a view angle: level near the horizon, then easing in without a jump.</summary>
        public static float Angle(float pitch)
        {
            float size = Math.Abs(pitch);
            if (size <= LevelWithin)
            {
                return 0f;
            }

            if (size < TrueFrom)
            {
                // Meets zero and the true angle with matching slopes.
                float span = TrueFrom - LevelWithin;
                float t = (size - LevelWithin) / span;
                size = TrueFrom * t * t * (3f - 2f * t) + span * t * t * (t - 1f);
            }

            return pitch < 0f ? -size : size;
        }

        /// <param name="strafe">Right positive, always level.</param>
        /// <param name="forward">Backward is the exact reverse of forward.</param>
        /// <param name="climb">Separate climb input, added as it is.</param>
        /// <param name="pitch">The view's pitch.</param>
        /// <param name="boost">Boost held.</param>
        /// <param name="onFloor">Standing or walking, or asking for the near-ground stance.</param>
        /// <param name="gap">Gap under the soles, FlightGround.Range or more when there is no floor in reach.</param>
        public static Command Steer(
            float strafe, float forward, float climb, float pitch, bool boost, bool onFloor, float gap)
        {
            var level = new Command { Forward = forward, Strafe = strafe, Climb = climb };
            float angle = Angle(pitch);
            if (onFloor && !(forward > 0f && angle > TakeOffAbove))
            {
                return level;
            }

            float radians = angle * (float)(Math.PI / 180.0);
            float along = forward * (float)Math.Cos(radians);
            float rise = angle == 0f ? 0f : forward * (float)Math.Sin(radians);
            if (rise < 0f && gap < FlightGround.Range)
            {
                if (!boost && Math.Abs(angle) > LandBelow)
                {
                    if (gap < LandHeight)
                    {
                        float planar = (float)Math.Sqrt(along * along + strafe * strafe);
                        float scale = planar > LandingInput ? LandingInput / planar : 1f;
                        along *= scale;
                        strafe *= scale;
                    }
                }
                else
                {
                    // Turn the descent into level speed as the floor comes up.
                    float deepest = -Descent(gap) / (boost ? Fastest.Boost : Fastest.Cruise);
                    if (rise < deepest)
                    {
                        rise = deepest;
                        along = Math.Sign(forward) * (float)Math.Sqrt(Math.Max(0f, forward * forward - rise * rise));
                    }
                }
            }

            return new Command { Forward = along, Strafe = strafe, Climb = climb + rise };
        }

        /// <summary>Fastest descent that still eases out at the skim height, and exactly zero once there.</summary>
        private static float Descent(float gap)
        {
            float room = gap - SkimHeight;
            return room <= 0.01f
                ? 0f
                : (float)Math.Sqrt(FlareSoftness * FlareSoftness + 2f * FlareRate * room) - FlareSoftness;
        }
    }
}
