using System;
using System.Numerics;

namespace Flyboyz.Core
{
    public enum MillStep { Divert, Hold, Climb, Handle, Reveal, Aim, Cross, Yard, ClearScreen, Rejoin, Leave, Escaped }

    // World coordinates supplied by the R1 survey at identity. The bypass never shuts off.
    public sealed class MillMission
    {
        public const float UseRange = 2.5f, HoldRange = 6, HoldSeconds = 5, HitPenalty = 1;
        public const float AimCos = .96f, ArrivalRadius = 4, RevealRadius = 5;
        public readonly Vector3 Start, Switch, Handle, Reveal, Bypass, Cross, Rush, Cover, Gate;
        private readonly Vector3 climb, screenEnd, join;
        private Vector3 previous;
        public MillStep Step { get; private set; }
        public float Diverted { get; private set; }
        public bool Stopped => Step >= MillStep.Climb;
        public bool SawBypass => Step >= MillStep.Cross;
        public bool Complete => Step == MillStep.Escaped;

        public static ReelWeight GuardWeight(int post) => post switch
        {
            0 => ReelWeight.Weak,
            1 => ReelWeight.Heavy,
            _ => throw new ArgumentOutOfRangeException(nameof(post))
        };

        public MillMission(Func<string, Vector3> mark, Vector3 bypass)
        {
            Start = mark("flight.0");
            Switch = mark("divert");
            climb = mark("flight.2") + Vector3.UnitY * 7 + Vector3.UnitZ * 2;
            Handle = mark("handle");
            Reveal = mark("reveal");
            Bypass = bypass;
            Cross = mark("cross");
            Rush = mark("open.1");
            Cover = (mark("low.11") + mark("low.12")) * .5f;
            screenEnd = mark("low.13");
            join = mark("rush.10");
            Gate = mark("rush.11");
            Reset();
        }

        public const string StopFact = "event.mill.stopped";
        public void Reset(bool stopped = false)
        {
            Step = stopped ? MillStep.Climb : MillStep.Divert;
            Diverted = stopped ? 1 : 0;
            previous = stopped ? Switch : Start;
        }

        public void Hit()
        {
            if (Step == MillStep.Hold) Diverted = Math.Max(0, Diverted - HitPenalty / HoldSeconds);
        }

        public Vector3 Goal => Step switch
        {
            MillStep.Divert or MillStep.Hold => Switch,
            MillStep.Climb => climb,
            MillStep.Handle => Handle,
            MillStep.Reveal => Reveal,
            MillStep.Aim => Bypass,
            MillStep.Cross => Cross,
            MillStep.Yard => Rush,
            MillStep.ClearScreen => screenEnd,
            MillStep.Rejoin => join,
            _ => Gate
        };

        public string Objective => Step switch
        {
            MillStep.Divert => "Blue stripes hide you. Reach the red switch and press E.",
            MillStep.Hold => "Stay within 6 U. Try 4 and left click on the mill guard.",
            MillStep.Climb => "Carts stopped. Climb to the left of the funnel.",
            MillStep.Handle => "Fly over the brass handle on the west rail.",
            MillStep.Reveal => "Cross above the funnel to inspect the line.",
            MillStep.Aim => "Face the amber stream from above the funnel.",
            MillStep.Cross => "Fly over the lip and under the overhead ring.",
            MillStep.Yard => "Dive into the yard. Blue hides you. Red leads past the guard.",
            MillStep.ClearScreen => "Keep the screen on your right until you pass its end.",
            MillStep.Rejoin => "Climb right under the amber cable.",
            MillStep.Leave => "Fly through the high gate.",
            _ => "R1 complete. The supply line is still running. R to replay."
        };

        public string Line => Step switch
        {
            MillStep.Divert => "DRAFT  Conquer   Fruit flies are stealing the ants' grain! Cut the feed. Starve the army.",
            MillStep.Hold => "DRAFT  Kid   I've got the switch. Keep them off me!",
            MillStep.Climb or MillStep.Handle => "DRAFT  Jackpot   Every cart's stopped. Go check the funnel.",
            MillStep.Reveal or MillStep.Aim => "DRAFT  Kid   Then what's that sound?",
            MillStep.Cross => "DRAFT  Kid   Second chute! They're still loading.",
            _ => "DRAFT  Conquer   Fall back. We're done here."
        };

        public void Tick(Vector3 at, double seconds, bool interact, bool clear, Vector3 view, Vector3 forward)
        {
            if (!(seconds >= 0) || double.IsInfinity(seconds)) throw new ArgumentOutOfRangeException(nameof(seconds));
            float distance = Vector3.Distance(at, Goal);
            switch (Step)
            {
                case MillStep.Divert:
                    if (interact && clear && distance <= UseRange) Step = MillStep.Hold;
                    break;
                case MillStep.Hold:
                    if (distance <= HoldRange && clear)
                    {
                        Diverted = Math.Min(1, Diverted + (float)seconds / HoldSeconds);
                        if (Diverted >= 1) Step = MillStep.Climb;
                    }
                    break;
                case MillStep.Climb:
                    if (distance <= ArrivalRadius || Vector3.Distance(at, Handle) <= ArrivalRadius)
                        Step = MillStep.Handle;
                    break;
                case MillStep.Handle:
                    if (distance <= ArrivalRadius) Step = MillStep.Reveal;
                    break;
                case MillStep.Reveal:
                    if (clear && distance <= RevealRadius) Step = MillStep.Aim;
                    break;
                case MillStep.Aim:
                    if (!clear || Vector3.Distance(at, Reveal) > RevealRadius) Step = MillStep.Reveal;
                    else if (clear && Vector3.Dot(forward, Vector3.Normalize(Bypass - view)) >= AimCos)
                        Step = MillStep.Cross;
                    break;
                case MillStep.Cross:
                    if (distance <= ArrivalRadius) Step = MillStep.Yard;
                    break;
                case MillStep.Yard:
                    if (distance <= 5) Step = MillStep.Rejoin;
                    else if (Vector3.Distance(at, Cover) <= 5) Step = MillStep.ClearScreen;
                    break;
                case MillStep.ClearScreen:
                    if (at.Z >= screenEnd.Z - 2) Step = MillStep.Rejoin;
                    break;
                case MillStep.Rejoin:
                    if (distance <= 5) Step = MillStep.Leave;
                    break;
                case MillStep.Leave:
                    if (previous.Z < Gate.Z && at.Z >= Gate.Z)
                    {
                        float t = (Gate.Z - previous.Z) / (at.Z - previous.Z);
                        Vector3 crossing = Vector3.Lerp(previous, at, t);
                        if (Vector3.Distance(crossing, Gate) <= 9) Step = MillStep.Escaped;
                    }
                    break;
            }
            previous = at;
        }
    }
}
