using System;
using System.Numerics;

namespace Flyboyz.Core
{
    public enum LiftStage { Orbit, Clear, Falling, Down, Lane, Exit, Complete }

    // Coordinates are in the survey's world frame. The six legs fit inside one
    // swept exclusion disk. LegWrap still owns reversal, lap count and damage.
    public sealed class LiftMission
    {
        public const string Stiltz = "event.lift.stiltz";
        public const float Inner = 16, Outer = 30, Low = 4, High = 16, SoftEdge = 40, Footprint = 12;
        public const double DropSeconds = .85;
        public const int Maximum = 10;
        public readonly Vector3 Centre, Entry, Stud, Turn, Exit, Hook, Head;
        public readonly Vector3[] Feet = new Vector3[6];
        public LiftStage Stage { get; private set; }
        public int Health { get; private set; }
        public double Left { get; private set; }
        // The first load leaves during the fight. The second waits at the
        // line until Stiltz falls. Neither load belongs to the human lift.
        private double elapsed, afterHit, afterTurn;
        public float Rise => (float)Math.Clamp(afterTurn / .6, 0, 1);
        public float Departure => (float)Math.Clamp((afterTurn - .6) / 1.4, 0, 1);
        public Vector3 Shipment(bool second)
        {
            float t = (float)(second ? afterHit / 3.5 : elapsed / 8);
            float x = second ? -20 : 0;
            return Centre + Vector3.Lerp(new Vector3(x,20,33), new Vector3(64,37,33), Math.Min(t,1));
        }
        public double Turns => wrap.Turns;
        public int LapsLeft => wrap.Left;
        private readonly LegWrap wrap = new LegWrap();
        private Vector3 previous;
        private bool tracking;
        public Vector3 Goal => Stage switch
        {
            LiftStage.Orbit => Hook,
            LiftStage.Down => Head,
            LiftStage.Lane => Turn,
            LiftStage.Exit or LiftStage.Complete => Exit,
            _ => Stud
        };

        public LiftMission(Func<string, Vector3> marker)
        {
            Entry = marker("approach");
            Stud = marker("lap");
            Exit = marker("exit");
            for (int i = 0; i < Feet.Length; i++) Feet[i] = marker("foot." + i);
            Centre = (Feet[0] + Feet[5]) / 2;
            Turn = new Vector3(Exit.X, Stud.Y + 1, Stud.Z + 10);
            Hook = (Feet[0] + Feet[3]) / 2 + Vector3.UnitY * Stud.Y;
            Head = Centre + new Vector3(13, 5, 0);
            Reset();
        }

        public void Reset(CampaignProgress ledger = null)
        {
            elapsed = afterHit = afterTurn = 0;
            Stage = LiftStage.Orbit;
            Health = Maximum;
            Left = 0;
            tracking = false;
            wrap.Reset();
            if (ledger?.HasSeen(Stiltz) == true)
            {
                Stage = LiftStage.Lane;
                Health = 0;
                elapsed = 8; // The first team is gone. Let the kid see the second one leave.
            }
        }

        private static Vector3 Level(Vector3 relative) => new Vector3(relative.X, 0, relative.Z);
        public float Radius(Vector3 pilot) => Level(pilot - Centre).Length();
        public bool OnCourse(Vector3 pilot) => Radius(pilot) >= Inner - .001f &&
            Radius(pilot) <= Outer + .001f && pilot.Y >= Low && pilot.Y <= High;

        public void Step(Vector3 pilot, bool attached, double dt)
        {
            if (!(dt >= 0) || double.IsInfinity(dt)) throw new ArgumentOutOfRangeException(nameof(dt));
            elapsed += dt;
            if (Health == 0) afterHit += dt;
            if (Stage == LiftStage.Exit || Stage == LiftStage.Complete) afterTurn += dt;
            switch (Stage)
            {
                case LiftStage.Orbit:
                    Vector3 offset = Level(pilot - Centre);
                    if (!attached || !OnCourse(pilot) ||
                        (tracking && !SparringRing.Clear(previous, offset, Vector3.Zero, Footprint)))
                    {
                        tracking = false;
                        wrap.Reset();
                        return;
                    }
                    tracking = true;
                    previous = offset;
                    // Map the clear band to practice scale without changing its angle.
                    if (wrap.Step(0, offset / 5 + Vector3.UnitY * 2, true)) Stage = LiftStage.Clear;
                    break;
                case LiftStage.Clear:
                    if (Vector3.Distance(pilot, Stud) <= 3)
                    {
                        Stage = LiftStage.Falling;
                        Left = DropSeconds;
                    }
                    break;
                case LiftStage.Falling:
                    // Keep the entire pilot east of the footprint until impact.
                    if (pilot.X < Stud.X - 4)
                    {
                        Stage = LiftStage.Clear;
                        Left = 0;
                    }
                    else if ((Left -= dt) <= 0)
                    {
                        Stage = LiftStage.Down;
                        Left = LegWrap.DownSeconds;
                    }
                    break;
                case LiftStage.Down:
                    if ((Left -= dt) <= 0)
                    {
                        Stage = LiftStage.Orbit;
                        tracking = false;
                        wrap.Reset();
                        Left = 0;
                    }
                    break;
                case LiftStage.Lane:
                    if (Vector3.Distance(pilot, Turn) <= 4) Stage = LiftStage.Exit;
                    break;
                case LiftStage.Exit:
                    if (Vector3.Distance(pilot, Exit) <= 4) Stage = LiftStage.Complete;
                    break;
            }
        }

        public void Hit(int damage, StrikeWeight weight)
        {
            if (Stage != LiftStage.Down || damage <= 0) return;
            Health = Math.Max(0, Health - wrap.Damage(damage, weight));
            if (Health == 0) Stage = LiftStage.Lane;
        }
    }
}
