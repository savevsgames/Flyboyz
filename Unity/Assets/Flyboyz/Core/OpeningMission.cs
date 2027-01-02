using System;

namespace Flyboyz.Core
{
    // Persist the numeric values. Only a completed objective moves the pilot forward.
    public enum OpeningStep { Arrival = 0, Clearance = 1, Training = 2, Ceremony = 3, Sealed = 4, Rescue = 5 }

    public readonly struct OpeningSnapshot
    {
        public readonly OpeningStep Step;
        public readonly RescueCheckpoint Checkpoint;
        public readonly bool Briefed, Assembled;

        public OpeningSnapshot(OpeningStep step, RescueCheckpoint checkpoint, bool briefed, bool assembled)
        {
            Step = step;
            Checkpoint = checkpoint;
            Briefed = briefed;
            Assembled = assembled;
        }
    }

    public sealed class OpeningMission
    {
        public const string Arrival = "event.opening.arrival", Scan = "event.opening.scan",
            Briefing = "event.opening.briefing", Training = "event.opening.training",
            Ceremony = "event.opening.ceremony", Seal = "event.opening.seal",
            Extract = "event.opening.rescue", Release = "event.rescue.release", Reunion = "event.rescue.reunion";

        private OpeningStep beforeSeal;
        private bool briefed, assembled;
        public RescueMission Passage { get; }
        public string Pilot => Passage.ControlledActor;
        public OpeningStep Step => Passage.HandedOff ? OpeningStep.Rescue :
            Passage.Checkpoint == RescueCheckpoint.Protected ? OpeningStep.Sealed : beforeSeal;
        public OpeningSnapshot Save => new OpeningSnapshot(Step, Passage.Checkpoint, briefed, assembled);
        public string Objective => Step switch
        {
            OpeningStep.Arrival => Arrival,
            OpeningStep.Clearance => Scan,
            OpeningStep.Training => briefed ? Training : Briefing,
            OpeningStep.Ceremony => assembled ? Seal : Ceremony,
            OpeningStep.Sealed => Extract,
            _ => Passage.Checkpoint == RescueCheckpoint.Rescued ? Release :
                Passage.Checkpoint == RescueCheckpoint.Released ? Reunion : null
        };
        public string WaitMark => Step switch
        {
            OpeningStep.Training when briefed => "anchor.shiter.training_wait",
            OpeningStep.Ceremony when assembled => "anchor.shiter.kid_wait",
            _ => null
        };

        public OpeningMission(OpeningSnapshot save = default, RescueMission passage = null)
        {
            if (save.Step < OpeningStep.Arrival || save.Step > OpeningStep.Rescue ||
                (save.Step < OpeningStep.Sealed) != (save.Checkpoint == RescueCheckpoint.BeforeSeal) ||
                (save.Step == OpeningStep.Sealed) != (save.Checkpoint == RescueCheckpoint.Protected) ||
                (save.Step != OpeningStep.Training && save.Briefed != (save.Step > OpeningStep.Training)) ||
                (save.Step != OpeningStep.Ceremony && save.Assembled != (save.Step > OpeningStep.Ceremony)) ||
                (passage != null && passage.Checkpoint != save.Checkpoint))
                throw new ArgumentException("Inconsistent opening checkpoint.", nameof(save));
            beforeSeal = save.Step;
            briefed = save.Briefed;
            assembled = save.Assembled;
            Passage = passage ?? new RescueMission(save.Checkpoint);
        }

        public void Retry() => Passage.Retry();

        // Only the rescue crew can extract from the sealed pod. No active pilot during the surge.
        public bool Complete(string objective, string actor, string pod = null)
        {
            if (objective == null || objective != Objective || actor != Pilot) return false;
            switch (objective)
            {
                case Arrival: beforeSeal = OpeningStep.Clearance; break;
                case Scan: beforeSeal = OpeningStep.Training; break;
                case Briefing: briefed = true; break;
                case Training: beforeSeal = OpeningStep.Ceremony; break;
                case Ceremony: assembled = true; break;
                case Seal: return Passage.Seal(actor, pod);
                case Extract: return Passage.Rescue(pod);
                case Release: return Passage.UseFarFork(actor);
                default: return false; // Only simultaneous squad presence can resolve reunion.
            }
            return true;
        }
    }
}
