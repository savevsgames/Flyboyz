using System;
using System.Numerics;
using static Flyboyz.Core.OpeningMission;

namespace Flyboyz.Core
{
    // One campaign ledger and one passage shared with the level adapter.
    public sealed class MissionSession
    {
        public readonly OpeningMission Mission;
        public readonly CampaignProgress Progress;
        public readonly OpeningTriggers Triggers;
        public readonly FloodEscape Flood;
        public readonly VeteranExit Exit;
        public OpeningDialogue Dialogue { get; private set; } = new OpeningDialogue();
        public bool MenuOpen { get; set; }
        public bool Paused => MenuOpen || Dialogue.HazardsPaused;
        public event Action Changed;
        public const string Surface = "event.opening.surface";
        public bool Finished => Progress.HasSeen(Surface);
        public static readonly Vector3 Start = new Vector3(-410,17,-126);
        public static readonly Vector3 Return = new Vector3(-166,14,74);

        public MissionSession(CampaignProgress progress, OpeningRooms rooms, FloodSurvey survey)
        {
            Progress = progress;
            var step = (OpeningStep)progress.OpeningStep;
            Mission = new OpeningMission(new OpeningSnapshot(step, progress.Checkpoint,
                step > OpeningStep.Training || progress.HasSeen(Briefing),
                step > OpeningStep.Ceremony || progress.HasSeen(Ceremony)));
            Triggers = new OpeningTriggers(Mission, rooms);
            Triggers.Fired += Record;
            Flood = new FloodEscape(Mission.Passage, survey);
            Exit = new VeteranExit(progress, Mission.Passage, () => Changed?.Invoke());
        }

        public BasketMission Basket { get; private set; }

        public BasketMission BeginBasket(Vector3[] route = null)
        {
            if (!Finished) throw new InvalidOperationException("Reach the surface before starting the chase.");
            return Basket ??= new BasketMission(this, route, Record);
        }

        private void Record(string id)
        {
            if (!Progress.Advance((int)Mission.Step, Mission.Passage.Checkpoint))
                throw new InvalidOperationException("Opening cannot rewind its save");
            if (!Progress.MarkOnce(id)) return;
            Dialogue.Begin(id);
            Changed?.Invoke();
        }

        public void Applied(RescueCheckpoint checkpoint, bool restoring)
        {
            if (restoring || checkpoint != Mission.Passage.Checkpoint) return;
            if (checkpoint == RescueCheckpoint.Rescued) Record(Extract);
            if (checkpoint == RescueCheckpoint.Regrouped)
            {
                Progress.MarkOnce("event.rescue.door");
                Record(Reunion);
            }
        }

        public bool Spend(Talent talent)
        {
            if (!MenuOpen || !Progress.Spend(talent)) return false;
            Changed?.Invoke();
            return true;
        }

        public static readonly Vector3 Formation = new Vector3(-150,-14,0);
        public static readonly Vector3 Port = new Vector3(-108,-14,0);
        public static readonly Vector3 Outside = new Vector3(-118,26,-40);
        public const string Entrance = "event.rescue.entrance";
        public bool AtEntrance => Progress.HasSeen(Entrance);
        public bool Enter(Vector3 at)
        {
            if (Paused || !NeedsAmbush || AtEntrance || Vector3.DistanceSquared(at,new Vector3(-137,-14,14)) > 49)
                return false;
            Record(Entrance);
            return true;
        }

        public const string Ambush = "event.rescue.ambush";
        public bool NeedsAmbush => Mission.Passage.Checkpoint == RescueCheckpoint.Regrouped &&
            !Finished && !Progress.HasSeen(Ambush);

        public void ClearAmbush()
        {
            if (NeedsAmbush) Record(Ambush);
        }

        public void ReachSurface(Vector3 at)
        {
            if (!Paused && !Finished && !NeedsAmbush && Mission.Passage.Checkpoint == RescueCheckpoint.Regrouped &&
                Vector3.DistanceSquared(at, Outside) <= 16) Record(Surface);
        }

        public Vector3 Retry()
        {
            Dialogue = new OpeningDialogue();
            Basket?.Retry();
            Exit.Reset();
            var pocket = Flood.Retry();
            if (Finished) return Return;
            if (Progress.HasSeen(Ambush) && Mission.Passage.Checkpoint == RescueCheckpoint.Regrouped) return Port;
            if (AtEntrance) return Formation;
            if (Mission.Passage.Checkpoint == RescueCheckpoint.Rescued && Exit.Count == 0) return VeteranExit.Wake;
            if (Mission.Passage.Checkpoint == RescueCheckpoint.Rescued && Exit.Count > 0)
                return Exit.Count == 1 ? new Vector3(14,-108,-46) : VeteranExit.Strike;
            return Mission.Objective switch
            {
                Arrival => Start,
                Scan => new Vector3(31,-14,0),
                Briefing => new Vector3(5,-14,0),
                Training => new Vector3(20,-76,43),
                Ceremony => new Vector3(12.5f,-117,-55),
                Seal => new Vector3(12.5f,-117,-58),
                _ => pocket
            };
        }
    }
}
