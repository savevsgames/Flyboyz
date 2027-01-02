using System;

namespace Flyboyz.Core
{
    // Save one coherent checkpoint. The temporary crossing and partial reunion
    // deliberately roll back to the last safe group position on retry.
    public enum RescueCheckpoint { BeforeSeal = 0, Protected = 1, Rescued = 2, Released = 3, Regrouped = 4 }
    public enum RescuePocket { Ceremony, Pod, NearFork, BeyondDoor }
    public enum FloodStage { Dry, Surge, Rescue, DoorOpen }

    public sealed class RescueMission
    {
        public const string Dad = "actor.dad", Kid = "actor.kid";
        public const string KidPod = "anchor.shiter.pod_05";
        private const int AllVeterans = 15;
        private int reunited;
        public RescueCheckpoint Checkpoint { get; private set; }
        public bool Across { get; private set; }
        public bool DoorOpen => Checkpoint >= RescueCheckpoint.Released;
        public bool HandedOff => Checkpoint >= RescueCheckpoint.Rescued;
        public string ControlledActor => Checkpoint == RescueCheckpoint.Protected ? null : HandedOff ? Kid : Dad;

        public FloodStage Water => Checkpoint switch
        {
            RescueCheckpoint.BeforeSeal => FloodStage.Dry,
            RescueCheckpoint.Protected => FloodStage.Surge,
            RescueCheckpoint.Rescued => FloodStage.Rescue,
            _ => FloodStage.DoorOpen
        };

        public RescuePocket SafePocket => Checkpoint switch
        {
            RescueCheckpoint.BeforeSeal => RescuePocket.Ceremony,
            RescueCheckpoint.Protected => RescuePocket.Pod,
            RescueCheckpoint.Rescued => RescuePocket.NearFork,
            _ => RescuePocket.BeyondDoor
        };

        public RescueMission(RescueCheckpoint saved = RescueCheckpoint.BeforeSeal)
        {
            if (saved < RescueCheckpoint.BeforeSeal || saved > RescueCheckpoint.Regrouped)
                throw new ArgumentOutOfRangeException(nameof(saved));
            Checkpoint = saved;
            Retry();
        }

        public void Retry()
        {
            Across = DoorOpen;
            reunited = Checkpoint == RescueCheckpoint.Regrouped ? (AllVeterans | 16) : 0;
        }

        public bool Seal(string actor, string pod)
        {
            if (Checkpoint != RescueCheckpoint.BeforeSeal || actor != Dad || pod != KidPod) return false;
            Checkpoint = RescueCheckpoint.Protected;
            return true;
        }

        // The rescue trigger fires only after the initial wave drains and the squad opens the pod.
        public bool Rescue(string pod)
        {
            if (Checkpoint != RescueCheckpoint.Protected || pod != KidPod) return false;
            Checkpoint = RescueCheckpoint.Rescued;
            return true;
        }

        public bool CanUseCrack(string actor) => Checkpoint == RescueCheckpoint.Rescued && actor == Kid;

        // Called at a completed directional crossing. The kid may back out and retry.
        public bool Cross(string actor, bool toFarSide)
        {
            if (!CanUseCrack(actor) || Across == toFarSide) return false;
            Across = toFarSide;
            return true;
        }

        public bool UseFarFork(string actor)
        {
            if (Checkpoint != RescueCheckpoint.Rescued || !Across || actor != Kid) return false;
            Checkpoint = RescueCheckpoint.Released;
            return true;
        }

        internal bool FinishBrace()
        {
            if (Checkpoint != RescueCheckpoint.Released) return false;
            Checkpoint = RescueCheckpoint.Regrouped;
            Retry();
            return true;
        }

        // Reunion volume reports enter/leave, not a cumulative number of visits.
        public bool SetPresent(string actor, bool present)
        {
            if (Checkpoint != RescueCheckpoint.Released) return false;
            int bit = actor switch
            {
                "actor.veteran_01" => 1, "actor.veteran_02" => 2,
                "actor.veteran_03" => 4, "actor.veteran_04" => 8, Kid => 16,
                _ => 0
            };
            int next = present ? reunited | bit : reunited & ~bit;
            if (next == reunited) return false;
            reunited = next;
            if (reunited == (AllVeterans | 16)) Checkpoint = RescueCheckpoint.Regrouped;
            return true;
        }
    }
}
