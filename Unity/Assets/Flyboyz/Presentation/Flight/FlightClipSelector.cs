using System;

namespace Flyboyz.Presentation.Flight
{
    /// <summary>What the selector needs to know about one frame of movement.</summary>
    public struct FlightMotion
    {
        /// <summary>Horizontal speed, never negative.</summary>
        public float Horizontal;

        /// <summary>Upward speed.</summary>
        public float Vertical;

        /// <summary>Degrees per second, positive to the right.</summary>
        public float TurnRate;

        /// <summary>Direction of travel in degrees from his facing, positive to the right.</summary>
        public float Bearing;

        public bool Grounded;
        public bool LowHover;

        /// <summary>Gap under the soles.</summary>
        public float GroundDistance;
    }

    /// <summary>
    /// Picks the clip for the current motion, in the air and on the floor. No engine calls, so tests can step it
    /// directly. Each choice is easier to keep than to enter, and every clip has a short minimum hold.
    /// It only follows the movement and never holds it back.
    /// Speeds are units per second and suit both flight profiles (cruise 10 and 12, boost 20 and 26).
    /// </summary>
    public sealed class FlightClipSelector
    {
        // Registered in docs/Names.json.
        public const string Hover = "Hover";
        public const string FlyForward = "FlyForward";
        public const string Boost = "Boost";
        public const string Climb = "Climb";
        public const string Dive = "Dive";
        public const string BankLeft = "BankLeft";
        public const string BankRight = "BankRight";
        public const string BrakeToHover = "BrakeToHover";
        public const string Stand = "Stand";
        public const string Walk = "Walk";
        public const string WalkTakeOff = "WalkTakeOff";
        public const string WalkLanding = "WalkLanding";
        public const string GroundGuard = "GroundGuard";
        public const string GroundForward = "GroundForward";
        public const string GroundBack = "GroundBack";
        public const string GroundLeft = "GroundLeft";
        public const string GroundRight = "GroundRight";

        // Lengths and markers from Art/Characters/export/Kid.json.
        public const float BrakeSeconds = 0.75f;
        public const float WalkSpeed = 1.056f;
        public const float TakeOffRelease = 0.44f;
        public const float TakeOffLength = 0.7f;
        public const float LandingTouch = 0.16f;
        public const float LandingLength = 0.7f;

        // His boots leave the floor on the first tick of a climb. Starting at the push off matches that.
        private const float TakeOffStart = TakeOffRelease - 0.08f;

        private const float MinHold = 0.15f;
        private const float MoveAbove = 2.5f;
        private const float StillBelow = 1f;
        private const float SettleSeconds = 0.06f; // a reversal passes through zero faster than this
        private const float BoostAbove = 14f;
        private const float BoostBelow = 12.5f;

        // Vertical speed over horizontal speed: 72 degrees to enter, 65 to leave. Below that the flying clips tilt
        // along the path instead.
        private const float VerticalAbove = 3.1f;
        private const float VerticalBelow = 2.1f;

        private const float BankAbove = 100f; // degrees per second
        private const float BankBelow = 45f;
        private const float BankMinSpeed = 6f;
        private const float BrakeFrom = 8f;
        private const float DefaultFullStopDistance = 15f;
        private const float BrakeMemory = 0.4f; // longest stop from boost is 0.5 s, at Swift

        private const float StepAbove = 0.25f; // on the floor
        private const float StepBelow = 0.1f;
        private const float StandSeconds = 0.1f;
        private const float RunningAbove = 1.2f; // still slowing down to a walk
        private const float TakeOffMaxSpeed = 6f;

        // Near-ground stance. Its boots touch the floor, so it needs the floor close as well as a slow glide (1.73).
        private const float StanceBelow = 0.12f;
        private const float StanceAbove = 0.2f;
        private const float StanceSlow = 2.1f;
        private const float StanceFast = 2.6f;
        private const float StanceMaxRise = 0.5f;
        private const float SectorMargin = 10f; // degrees past the 45 degree line before the direction changes

        private float held;
        private float still;
        private float floorStill;
        private float sinceFast = float.PositiveInfinity;
        private float flown;

        /// <summary>
        /// How far he has to fly before stopping plays BrakeToHover. After less he settles straight into Hover.
        /// 15 is 1.5 seconds of cruise or 0.75 of boost, at Precise.
        /// </summary>
        public float FullStopDistance { get; set; } = DefaultFullStopDistance;

        public string Clip { get; private set; } = Hover;

        /// <summary>Seconds into the clip where it should start.</summary>
        public float StartTime => Clip == WalkTakeOff ? TakeOffStart : Clip == WalkLanding ? LandingTouch : 0f;

        /// <summary>True in the near-ground clips, where he faces the view and can back away.</summary>
        public bool InStance => Clip == GroundGuard || IsGlide(Clip);

        /// <summary>True in the clips that should tilt along the flight path. The others are posed upright.</summary>
        public bool FollowsPath => Clip == FlyForward || Clip == Boost || Clip == BankLeft || Clip == BankRight;

        public void Reset()
        {
            Clip = Hover;
            held = still = floorStill = flown = 0f;
            sinceFast = float.PositiveInfinity;
        }

        /// <summary>Motion in open air.</summary>
        public string Step(float horizontal, float vertical, float turnRate, float deltaTime)
        {
            return Step(
                new FlightMotion
                {
                    Horizontal = horizontal, Vertical = vertical, TurnRate = turnRate,
                    GroundDistance = float.PositiveInfinity
                },
                deltaTime);
        }

        public string Step(in FlightMotion motion, float deltaTime)
        {
            float speed = (float)Math.Sqrt(
                motion.Horizontal * motion.Horizontal + motion.Vertical * motion.Vertical);
            held += deltaTime;
            still = speed < StillBelow ? still + deltaTime : 0f;
            floorStill = motion.Horizontal < StepBelow ? floorStill + deltaTime : 0f;
            sinceFast = speed >= BrakeFrom ? 0f : sinceFast + deltaTime;

            // Counts on through a reversal, which never comes to rest.
            bool rested = motion.Grounded || still >= SettleSeconds && (Clip == Hover || Clip == BrakeToHover);
            flown = rested ? 0f : flown + speed * deltaTime;

            string next = motion.Grounded ? ChooseOnFloor(motion) : ChooseOffFloor(motion, speed);

            // A take-off shows at once, because he is already moving.
            if (next != Clip && (held >= MinHold || next == WalkTakeOff))
            {
                Clip = next;
                held = 0f;
            }

            return Clip;
        }

        private string ChooseOnFloor(in FlightMotion motion)
        {
            bool stepping = Clip == Walk || Clip == WalkLanding;
            if (stepping ? floorStill >= StandSeconds : motion.Horizontal < StepAbove)
            {
                return Stand;
            }

            bool landing = Clip == WalkLanding
                ? held < LandingLength - LandingTouch
                : !stepping && Clip != Stand && motion.Horizontal > RunningAbove;
            return landing ? WalkLanding : Walk;
        }

        private string ChooseOffFloor(in FlightMotion motion, float speed)
        {
            if ((Clip == Walk || Clip == WalkLanding) && motion.Vertical > 0.05f && motion.Horizontal > StepAbove)
            {
                return WalkTakeOff;
            }

            if (Clip == WalkTakeOff && held < TakeOffLength - TakeOffStart && speed < TakeOffMaxSpeed &&
                motion.Horizontal > StepAbove && motion.Vertical > -0.05f)
            {
                return WalkTakeOff;
            }

            if (motion.LowHover && motion.Vertical < StanceMaxRise &&
                motion.GroundDistance < (InStance ? StanceAbove : StanceBelow) &&
                motion.Horizontal < (InStance ? StanceFast : StanceSlow))
            {
                return motion.Horizontal < (IsGlide(Clip) ? StepBelow : StepAbove) ? GroundGuard : Glide(motion.Bearing);
            }

            return ChooseInAir(motion.Horizontal, motion.Vertical, motion.TurnRate, speed);
        }

        private static bool IsGlide(string clip)
        {
            return clip == GroundForward || clip == GroundBack || clip == GroundLeft || clip == GroundRight;
        }

        private string Glide(float bearing)
        {
            if (IsGlide(Clip) && Math.Abs(Wrap(bearing - Middle(Clip))) < 45f + SectorMargin)
            {
                return Clip;
            }

            bearing = Wrap(bearing);
            return Math.Abs(bearing) <= 45f ? GroundForward
                : Math.Abs(bearing) >= 135f ? GroundBack
                : bearing > 0f ? GroundRight : GroundLeft;
        }

        private static float Middle(string clip)
        {
            return clip == GroundBack ? 180f : clip == GroundRight ? 90f : clip == GroundLeft ? -90f : 0f;
        }

        private static float Wrap(float degrees)
        {
            return degrees - 360f * (float)Math.Floor((degrees + 180f) / 360f);
        }

        private string ChooseInAir(float horizontal, float vertical, float turnRate, float speed)
        {
            bool resting = Clip == Hover || Clip == BrakeToHover;
            if (resting && speed < MoveAbove)
            {
                return Clip == BrakeToHover && held < BrakeSeconds ? BrakeToHover : Hover;
            }

            if (speed < StillBelow)
            {
                if (still < SettleSeconds)
                {
                    return Clip;
                }

                return sinceFast <= BrakeMemory && flown >= FullStopDistance ? BrakeToHover : Hover;
            }

            float climb = Math.Abs(vertical);
            string upright = vertical > 0f ? Climb : Dive;
            if (climb > horizontal * (Clip == upright ? VerticalBelow : VerticalAbove))
            {
                return upright;
            }

            if (speed > (Clip == Boost ? BoostBelow : BoostAbove))
            {
                return Boost;
            }

            string bank = turnRate > 0f ? BankRight : BankLeft;
            if (horizontal > BankMinSpeed && Math.Abs(turnRate) > (Clip == bank ? BankBelow : BankAbove))
            {
                return bank;
            }

            return FlyForward;
        }
    }
}
