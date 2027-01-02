using System;

namespace Flyboyz.Core
{
    // Permanent facts live in the same ledger as Jackpot's unlock. An unfinished
    // swarm restarts on entry. No live enemies or partial health are serialized.
    public sealed class StaffLesson
    {
        public const int SwarmSize = 5;
        public const float CoachRange = 3, FaceGap = .06f, ArenaOffset = 6;
        public static readonly System.Numerics.Vector3 HalfSize = new System.Numerics.Vector3(9, 6, 10);
        public const string Complete = "event.jackpot.staff_clear";
        private static readonly string[] Studs =
            { "event.jackpot.staff_left", "event.jackpot.staff_middle", "event.jackpot.staff_right" };
        private readonly CampaignProgress ledger;
        public StaffLesson(CampaignProgress ledger) =>
            this.ledger = ledger ?? throw new ArgumentNullException(nameof(ledger));

        public bool Learned => ledger.HasSeen(WeaponRow.For(Weapon.Staff).Lesson);
        public bool Done => ledger.HasSeen(Complete);
        public bool Lit(int index) => ledger.HasSeen(Studs[index]);
        public int Count => (Lit(0) ? 1 : 0) + (Lit(1) ? 1 : 0) + (Lit(2) ? 1 : 0);
        public bool Ready => Learned && Count == Studs.Length && !Done;
        public bool CanLearn(bool interact, float distance) =>
            !Learned && interact && distance >= 0 && distance <= CoachRange;

        public bool Strike(int index, Weapon committed) =>
            Learned && !Done && committed == Weapon.Staff && index >= 0 && index < Studs.Length &&
            ledger.MarkOnce(Studs[index]);

        public bool ClearSwarm() => Ready && ledger.MarkOnce(Complete);
    }
}
