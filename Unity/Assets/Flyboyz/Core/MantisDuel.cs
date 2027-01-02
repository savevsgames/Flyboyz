using System;
using System.Numerics;

namespace Flyboyz.Core
{
    public enum MantisPhase { Patience, Reach, Redirect, Retreat, Won, Lost }
    public enum MantisBeat { Waiting, Windup, Opening, Counter, Rest, Moving }

    // All times are on the opponent clock. Contacts come from the regular strike
    // sequence. No extra attack button, no invisible boss health pool.
    public sealed class MantisDuel
    {
        public const int Chances = 4;
        public const float Close = 2, Inside = 4, LongArm = 9, Trigger = 12;
        public const double Swing = 1.05, Gap = 1.4, Finish = 2.2;
        public readonly Vector3 Entry;
        private readonly Vector3[] marks;
        private int point;
        private Vector3 origin;
        private double duration;
        public Vector3 Position { get; private set; }
        public MantisPhase Phase { get; private set; }
        public MantisBeat Beat { get; private set; }
        public double Left { get; private set; }
        public float Progress => duration > 0 ? (float)(1 - Left / duration) : 0;
        public int Lives { get; private set; }
        public bool EyeDark => Phase == MantisPhase.Retreat || Phase == MantisPhase.Won;
        public bool Done => Phase == MantisPhase.Won || Phase == MantisPhase.Lost;

        public MantisDuel(Func<string, Vector3> socket)
        {
            Entry = socket("club.view");
            marks = new[] { socket("flight.3"), socket("flight.4"), socket("retreat"), socket("flight.5") };
            Reset();
        }

        public void Reset()
        {
            point = 0;
            Position = marks[point];
            Lives = Chances;
            Phase = MantisPhase.Patience;
            Begin(MantisBeat.Waiting, 0);
        }

        private void Begin(MantisBeat beat, double seconds)
        {
            Beat = beat;
            Left = duration = seconds;
        }

        private void Counter()
        {
            if (--Lives == 0) Phase = MantisPhase.Lost;
            Begin(MantisBeat.Counter, .85);
        }

        public void Strike(StrikeWeight weight, StrikeZone zone, float distance)
        {
            if (Done || EyeDark || Beat == MantisBeat.Moving || Beat == MantisBeat.Counter || distance > Close) return;
            if (Beat != MantisBeat.Opening || (Phase == MantisPhase.Redirect &&
                (weight != StrikeWeight.Heavy || zone != StrikeZone.High)))
            {
                Counter();
                return;
            }
            origin = Position;
            point++;
            Phase = point == 1 ? MantisPhase.Reach : point == 2 ? MantisPhase.Redirect : MantisPhase.Retreat;
            Begin(MantisBeat.Moving, point == 1 ? 2.4 : 1.25);
        }

        public void Tick(double dt, float distance, bool visible, GuardState guard, bool dodge)
        {
            if (!(dt >= 0) || double.IsInfinity(dt)) throw new ArgumentOutOfRangeException(nameof(dt));
            if (Done || dt == 0) return;
            if (Beat == MantisBeat.Waiting)
            {
                float range = Phase == MantisPhase.Reach ? Trigger : Phase == MantisPhase.Redirect ? Inside : 7;
                if (visible && distance <= range) Begin(MantisBeat.Windup, Swing);
                return;
            }
            Left = Math.Max(0, Left - dt);
            if (Beat == MantisBeat.Moving)
            {
                float travel = EyeDark ? Math.Max(0, (Progress - .35f) / .65f) : Progress;
                Position = Vector3.Lerp(origin, marks[point], travel);
                if (Left > 0) return;
                if (EyeDark) Phase = MantisPhase.Won;
                else Begin(MantisBeat.Waiting, 0);
                return;
            }
            if (Left > 0) return;
            bool exposed = visible && !dodge && guard == GuardState.None;
            if (Beat == MantisBeat.Windup)
            {
                if (Phase == MantisPhase.Reach)
                {
                    // The first sweep denies camping under his guard. Start outside
                    // the elbow, survive the blade, then fly inside before it returns.
                    if (visible && distance >= Inside && distance <= Trigger &&
                        (distance > LongArm || !exposed)) Begin(MantisBeat.Opening, Gap);
                    else if ((visible && distance < Inside) || (exposed && distance <= LongArm)) Counter();
                    else Begin(MantisBeat.Rest, .7);
                }
                else if (exposed && distance <= Inside) Counter();
                else if (Phase == MantisPhase.Patience) Begin(MantisBeat.Opening, 1.15);
                else if (visible && !dodge && distance <= Inside && guard == GuardState.Parry)
                    Begin(MantisBeat.Opening, Finish);
                else Begin(MantisBeat.Rest, .7);
                return;
            }
            if (Beat == MantisBeat.Opening && Phase == MantisPhase.Reach && exposed && distance <= LongArm)
                Counter();
            else Begin(MantisBeat.Waiting, 0);
        }
    }
}
