using System;
using System.Numerics;

namespace Flyboyz.Core
{
    public enum ApproachStep { Curtain, Gap, Aisle, Inside }

    // January's club floor and ranks share the same forward axis. Only the
    // narrow slit and the handoff are compulsory. The aisle pin is guidance.
    public sealed class ClubApproach
    {
        public const string Call = "event.story.call", Entered = "event.club.entered", Escaped = "event.club.escaped";
        public Vector3 InsideDoor => Gap + Vector3.UnitZ * 4;
        public void Restore(CampaignProgress ledger)
        {
            if (ledger == null) return;
            if (!ledger.HasSeen(Entered) && !ledger.HasSeen(Escaped))
            {
                BeginCall(ledger);
                return;
            }
            Step = ApproachStep.Aisle;
            previous = InsideDoor;
        }
        public static bool IssueWeapons(CampaignProgress ledger)
        {
            var kit = new WeaponKit(ledger);
            bool needle = kit.Teach(Weapon.Needle);
            return kit.Teach(Weapon.Nunchucks) || needle;
        }
        private static readonly OpeningLine[] RadioLines =
        {
            new OpeningLine(Call, AtticMission.Mom, "DRAFT | Honey? Dad just woke up. Here, take the radio.", true),
            new OpeningLine(Call, RescueMission.Dad, "DRAFT | Hey, kid. It's Dad. I hear you got them out. I'm proud of you.", true)
        };
        public OpeningDialogue Radio { get; } = new OpeningDialogue();
        public void BeginCall(CampaignProgress ledger)
        {
            if (ledger != null && !ledger.HasSeen(Call)) Radio.Begin(Call, RadioLines);
        }

        // Return true only on the frame that earns a save.
        public bool Answer(CampaignProgress ledger, bool skip)
        {
            if (!Radio.Current.HasValue || ledger == null) return false;
            if (skip) Radio.Skip();
            else Radio.Advance();
            return !Radio.Current.HasValue && ledger.MarkOnce(Call);
        }

        public const float Approach = 14, Behind = 1.5f, HalfWidth = 3, HalfHeight = 2, Arrival = 4;
        public const int Recruits = 6;
        public Vector3 Recruit(int slot) => Curtain + new Vector3(-1.5f + slot*.48f,0,-slot*2);
        public Vector3 Post(bool stick) => Curtain + Vector3.UnitX * (stick ? 3 : -3);
        public readonly Vector3 Curtain, Start, Gap, Aisle, Handoff;
        public ApproachStep Step { get; private set; }
        public bool Through => Step == ApproachStep.Aisle || Step == ApproachStep.Inside;
        public Vector3 Goal => !Through ? Gap : aisleReached ? Handoff : Aisle;
        private bool aisleReached;
        private Vector3 previous;

        public ClubApproach(Func<string, Vector3> floor, Func<string, Vector3> ranks)
        {
            Curtain = floor("flight.0");
            Start = Curtain - Approach * Vector3.UnitZ;
            Gap = Curtain + Behind * Vector3.UnitZ;
            Aisle = floor("flight.5");
            Handoff = ranks("flight.5");
            Reset();
        }

        public void Reset()
        {
            previous = Start;
            aisleReached = false;
            Step = ApproachStep.Curtain;
        }

        public void Reveal()
        {
            if (Step == ApproachStep.Curtain) Step = ApproachStep.Gap;
        }

        public void Move(Vector3 at)
        {
            Vector3 from = previous;
            previous = at;
            if (Step == ApproachStep.Gap && from.Z < Gap.Z && at.Z >= Gap.Z)
            {
                var offset = Vector3.Lerp(from, at, (Gap.Z - from.Z) / (at.Z - from.Z)) - Gap;
                if (Math.Abs(offset.X) <= HalfWidth && Math.Abs(offset.Y) <= HalfHeight)
                    Step = ApproachStep.Aisle;
            }
            if (Step != ApproachStep.Aisle) return;
            aisleReached = at.Z >= Aisle.Z - Arrival;
            var leg = at - from;
            float t = leg.LengthSquared() > 0 ?
                Math.Clamp(Vector3.Dot(Handoff - from, leg) / leg.LengthSquared(), 0, 1) : 0;
            if (Vector3.Distance(from + leg * t, Handoff) <= Arrival) Step = ApproachStep.Inside;
        }
    }
}
