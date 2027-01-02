using System;
using System.Numerics;

namespace Flyboyz.Core
{
    // The two existing passage checkpoints also commit Scout and Conquer atomically.
    public sealed class VeteranExit
    {
        public const string First = "event.rescue.relay_one", Second = "event.rescue.relay_two";
        private const string Power = "event.rescue.coils", Pipe = "event.rescue.pipe";
        public static readonly Vector3[] Switches = {
            new Vector3(6,-112,-53), new Vector3(-3,-110,-53), new Vector3(-10,-108,-48)
        };
        public static readonly Vector3 Wake = new Vector3(12.5f,-117,-53.5f);
        public static readonly Vector3 Strike = new Vector3(22,-108,-46), Brace = new Vector3(40,-108,-46);
        public const double Cycle = 3, Safe = 2, Hold = 1.5;
        public const float Reach = 1.6f;
        private readonly CampaignProgress save;
        private readonly RescueMission passage;
        private readonly Action changed;
        private double phase;
        public int Switch { get; private set; }
        public double Held { get; private set; }
        public bool SafeNow => phase < Safe;
        public int Count => passage.Checkpoint >= RescueCheckpoint.Regrouped ? 4 :
            passage.DoorOpen ? 3 : save.HasSeen(Pipe) ? 2 : save.HasSeen(Power) ? 1 : 0;
        public bool Joined(int slot) => Count > (slot switch { 2 => 0, 1 => 1, 3 => 2, _ => 3 });

        public VeteranExit(CampaignProgress save, RescueMission passage, Action changed)
        {
            this.save = save;
            this.passage = passage;
            this.changed = changed;
            if (Count == 0) Switch = save.HasSeen(Second) ? 2 : save.HasSeen(First) ? 1 : 0;
        }

        // Switched coils stay off through a retry.
        public void Reset()
        {
            Held = phase = 0;
        }

        private void Complete(string id)
        {
            if (!save.MarkOnce(id)) throw new InvalidOperationException("Cannot save veteran job");
            Switch = 0;
            Reset();
            changed();
        }

        public void StrikePipe(bool heavy)
        {
            if (heavy && passage.Checkpoint == RescueCheckpoint.Rescued && Count == 1) Complete(Pipe);
        }

        // Returns true only when Conquer can let go. The level commits the passage change.
        public bool Step(Vector3 at, double dt, bool press, bool hold)
        {
            if (!passage.HandedOff || !(dt > 0) || double.IsInfinity(dt)) return false;
            if (Count == 0)
            {
                phase = (phase + dt) % Cycle;
                if (press && SafeNow && Vector3.Distance(at, Switches[Switch]) <= Reach)
                {
                    if (++Switch == Switches.Length) Complete(Power);
                    else
                    {
                        phase = Safe;
                        if (save.MarkOnce(Switch == 1 ? First : Second)) changed();
                    }
                }
            }
            if (Count != 3) return false;
            Held = hold && Vector3.Distance(at, Brace) <= Reach ? Held + dt : 0;
            return Held >= Hold;
        }
    }
}
