using System;
using System.Numerics;

namespace Flyboyz.Core
{
    // JsonUtility subset of Atlas's FloodSurvey. Later stages are deliberately ignored.
    [Serializable]
    public sealed class FloodSurvey
    {
        [Serializable] public sealed class Stage
        {
            public string stage;
            public float level, risePerSecond;
            public float[] current;
        }
        [Serializable] public sealed class Basin { public float[] low, high; }
        [Serializable] public sealed class Pocket { public string checkpoint; public float[] center; }
        [Serializable] public sealed class Fan
        {
            public float[] min, max;
            public float period, safeStart, safeEnd;
        }
        public Stage[] stages;
        public Basin[] basins;
        public Pocket[] pockets;
        public Fan fan;
    }

    public enum EscapeHit { None, Water, Fan }

    public sealed class FloodEscape
    {
        private readonly FloodSurvey.Stage[] stages = new FloodSurvey.Stage[4];
        private readonly Vector3[] pockets = new Vector3[5];
        private readonly (Vector3 lo, Vector3 hi)[] basins;
        private readonly FloodSurvey.Fan fan;
        private readonly (double start, double end)[] contacts;
        private readonly Vector3 fanMin, fanMax;
        private readonly float grace, radius;
        private readonly RescueMission mission;
        private FloodStage stage;
        private double time, soaked;
        private float floor = float.MaxValue;
        public float Level { get; private set; }
        public double Phase => time % fan.period;
        public bool FanClear => Phase >= fan.safeStart && Phase < fan.safeEnd;
        public Vector3 Pocket => pockets[(int)mission.Checkpoint];
        public Vector3 Drift { get; private set; }
        public EscapeHit Hit { get; private set; }

        private static bool Finite(float n) => !float.IsInfinity(n) && !float.IsNaN(n);
        private static Vector3 Point(float[] p) =>
            p != null && p.Length == 3 && Finite(p[0]) && Finite(p[1]) && Finite(p[2]) ?
                new Vector3(p[0], p[1], p[2]) : throw new ArgumentException("Expected finite XYZ");

        private static void Box(Vector3 a, Vector3 b)
        {
            if (!(a.X < b.X && a.Y < b.Y && a.Z < b.Z)) throw new ArgumentException("Empty volume");
        }

        public FloodEscape(RescueMission mission, FloodSurvey data, float graceSeconds = .35f, float bodyRadius = .54f)
        {
            this.mission = mission ?? throw new ArgumentNullException(nameof(mission));
            if (!Finite(graceSeconds) || graceSeconds <= 0 || !Finite(bodyRadius) || bodyRadius <= 0)
                throw new ArgumentException("Invalid flood tuning");
            grace = graceSeconds;
            radius = bodyRadius;
            if (data?.stages?.Length != stages.Length || data.pockets?.Length != pockets.Length ||
                data.basins == null || data.basins.Length == 0 || data.fan == null)
                throw new ArgumentException("Incomplete flood survey");
            foreach (var row in data.stages)
            {
                if (!Enum.TryParse(row.stage, out FloodStage id) || !Enum.IsDefined(typeof(FloodStage), id) ||
                    stages[(int)id] != null || !Finite(row.level) || !Finite(row.risePerSecond) || row.risePerSecond < 0)
                    throw new ArgumentException("Invalid stage");
                Point(row.current);
                stages[(int)id] = row;
            }
            contacts = new (double, double)[data.basins.Length];
            basins = new (Vector3, Vector3)[data.basins.Length];
            for (int i = 0; i < basins.Length; i++)
            {
                Vector3 lo = Point(data.basins[i].low), hi = Point(data.basins[i].high);
                Box(lo, hi);
                floor = Math.Min(floor, lo.Y);
                basins[i] = (lo, hi);
            }
            fan = data.fan;
            fanMin = Point(fan.min) - Vector3.One * radius;
            fanMax = Point(fan.max) + Vector3.One * radius;
            Box(Point(fan.min), Point(fan.max));
            if (!(0 <= fan.safeStart && fan.safeStart < fan.safeEnd && fan.safeEnd <= fan.period && Finite(fan.period)))
                throw new ArgumentException("Invalid fan cycle");
            var seen = new bool[pockets.Length];
            foreach (var row in data.pockets)
            {
                if (!Enum.TryParse(row.checkpoint, out RescueCheckpoint cp) || !Enum.IsDefined(typeof(RescueCheckpoint), cp)
                    || seen[(int)cp]) throw new ArgumentException("Invalid pocket");
                seen[(int)cp] = true;
                var p = Point(row.center);
                var water = new RescueMission(cp).Water;
                if (Inside(p, fanMin, fanMax) ||
                    (water != FloodStage.Dry && water != FloodStage.Surge && Wet(p, stages[(int)water].level)))
                    throw new ArgumentException("Unsafe pocket " + cp);
                pockets[(int)cp] = p;
            }
            Reset();
        }

        private static bool Inside(Vector3 p, Vector3 lo, Vector3 hi) =>
            p.X >= lo.X && p.X <= hi.X && p.Y >= lo.Y && p.Y <= hi.Y && p.Z >= lo.Z && p.Z <= hi.Z;

        private bool Wet(Vector3 p, float level)
        {
            foreach (var (lo, hi) in basins)
                if (p.Y - radius <= level && Inside(p, lo - Vector3.One * radius, hi + Vector3.One * radius))
                    return true;
            return false;
        }

        private void Reset()
        {
            stage = mission.Water;
            Level = stages[(int)stage].level;
            time = soaked = 0;
            Hit = EscapeHit.None;
            Drift = default;
        }

        public Vector3 FanApproach => (fanMin + fanMax) * .5f - Vector3.UnitZ * 12;
        public Vector3 RetryFan()
        {
            if (Hit != EscapeHit.Fan || mission.Checkpoint != RescueCheckpoint.Regrouped) return Retry();
            Reset();
            time = fan.safeStart; // Green at once, so that flying on always gets him through.
            return FanApproach;
        }

        public Vector3 Retry()
        {
            mission.Retry();
            Reset();
            return Pocket;
        }

        private static bool Axis(float p, float d, float lo, float hi, ref double enter, ref double exit)
        {
            if (d == 0) return p >= lo && p <= hi;
            double a = (lo - p) / (double)d, b = (hi - p) / (double)d;
            enter = Math.Max(enter, Math.Min(a, b));
            exit = Math.Min(exit, Math.Max(a, b));
            return enter <= exit;
        }

        private static bool Sweep(Vector3 a, Vector3 b, Vector3 lo, Vector3 hi, out double enter, out double exit)
        {
            enter = 0;
            exit = 1;
            var d = b - a;
            return Axis(a.X, d.X, lo.X, hi.X, ref enter, ref exit) &&
                   Axis(a.Y, d.Y, lo.Y, hi.Y, ref enter, ref exit) &&
                   Axis(a.Z, d.Z, lo.Z, hi.Z, ref enter, ref exit);
        }

        // Squad catch-up can bypass scenery but must wait for the same green signal.
        public bool AllowsVeteran(Vector3 from, Vector3 to) =>
            FanClear || !Sweep(from, to, fanMin, fanMax, out _, out _);

        // Return a latched failure. Drift is a displacement for the motor's collision sweep.
        public EscapeHit Step(Vector3 from, Vector3 to, double dt, bool hazardsPaused)
        {
            Drift = default;
            if (!hazardsPaused && (!(dt >= 0) || double.IsInfinity(dt))) throw new ArgumentException(nameof(dt));
            if (Hit != EscapeHit.None || hazardsPaused || dt == 0) return Hit;
            var row = stages[(int)mission.Water];
            if (stage != mission.Water)
            {
                if (stage == FloodStage.Dry) Level = floor;
                stage = mission.Water;
                if (row.risePerSecond == 0 || Level > row.level) Level = row.level;
                soaked = 0;
            }
            if (stage == FloodStage.Dry) return Hit;
            float old = Level;
            Level = Math.Min(row.level, Level + (float)(row.risePerSecond * dt));
            double start = time;
            time += dt;
            if (stage == FloodStage.Surge) return Hit; // Sealed 05.
            if (Sweep(from, to, fanMin, fanMax, out double enter, out double exit))
            {
                double phase = (start + dt * enter) % fan.period;
                if (phase < fan.safeStart || phase + (exit - enter) * dt >= fan.safeEnd)
                    return Hit = EscapeHit.Fan;
            }

            int count = 0;
            var pad = Vector3.One * radius;
            foreach (var (lo, hi) in basins)
            {
                if (!Sweep(from, to, lo - pad, hi + pad, out enter, out exit)) continue;
                // Clip against both the moving surface and the final cap.
                if (!Axis(from.Y - old, to.Y - from.Y - (float)(row.risePerSecond * dt),
                    float.NegativeInfinity, radius, ref enter, ref exit) ||
                    !Axis(from.Y, to.Y - from.Y, float.NegativeInfinity, row.level + radius, ref enter, ref exit))
                    continue;
                int j = count++;
                while (j > 0 && contacts[j - 1].start > enter)
                {
                    contacts[j] = contacts[j - 1];
                    j--;
                }
                contacts[j] = (enter, exit);
            }
            // Merge overlapping basins. Separate dips do not share a breath timer.
            double last = 0;
            for (int i = 0; i < count; i++)
            {
                var (a, b) = contacts[i];
                if (a > last) soaked = 0;
                double duration = Math.Max(0, b - Math.Max(last, a)) * dt;
                Drift += Point(row.current) * (float)duration;
                soaked += duration;
                if (soaked >= grace) return Hit = EscapeHit.Water;
                last = Math.Max(last, b);
            }
            if (last < 1) soaked = 0;
            return Hit;
        }
    }
}
