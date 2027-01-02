using System;
using System.Linq;
using System.Collections.Generic;

namespace Flyboyz.Core
{
    public sealed class StoryRoute
    {
        public const string Leak = "event.story.rail_leak";
        public const string Archive = "event.story.archive", MillExit = "event.story.mill_exit";
        public CampaignProgress Save { get; }
        public CampaignProgress Playing { get; private set; }
        public string Chapter { get; private set; }
        public bool Replaying => Playing != Save;
        public string Frontier => Latest(Save);
        public IReadOnlyList<StoryRow> Rows { get; }
        public StoryRow Current => Rows.FirstOrDefault(row => row.Id == Chapter);

        public StoryRoute(CampaignProgress save, IReadOnlyList<StoryRow> rows = null)
        {
            Save = save ?? throw new ArgumentNullException(nameof(save));
            Rows = rows ?? StoryTable.Rows;
            if (Rows.Select(r => r.Id).Distinct().Count() != Rows.Count ||
                Rows.Select(r => r.End).Distinct().Count() != Rows.Count)
                throw new ArgumentException("Duplicate chapter or completion event.");
            Playing = Save;
            Chapter = Frontier;
        }

        private string Latest(CampaignProgress progress) =>
            Rows.FirstOrDefault(row => !row.Done(progress))?.Id ?? StoryChapter.Finished;

        public bool Reached(string id)
        {
            foreach (var row in Rows)
            {
                if (row.Id == id) return true;
                if (!row.Done(Save)) break;
            }
            return false;
        }

        public bool Select(string id)
        {
            if (!Reached(id)) return false;
            Chapter = id;
            if (id == Frontier) { Playing = Save; return true; }
            Playing = new CampaignProgress();
            foreach (var row in Rows)
            {
                if (row.Id == id) break;
                row.Seed(Playing);
            }
            foreach (Talent talent in Enum.GetValues(typeof(Talent)))
                for (int i = 0; i < Save.Rank(talent); i++) Playing.Spend(talent);
            return true;
        }

        public bool InMemory => Current?.Memory != null && Current.Gear.All(Playing.HasSeen) &&
            (Current.MemoryGate == null || Playing.HasSeen(Current.MemoryGate));
        public bool InIntro => Current?.IntroFact != null && !Playing.HasSeen(Current.IntroFact);
        public bool ReadIntro() => InIntro && Playing.MarkOnce(Current.IntroFact);
        public bool BeginMemory()
        {
            if (Current?.Memory == null || Current.MemoryGate != null || InMemory) return false;
            foreach (var fact in Current.Gear) Playing.MarkOnce(fact);
            return true;
        }

        public bool Remember(RailSpy memory) => InMemory && memory != null && memory.Done && Playing.MarkOnce(Current.End);

        public bool Complete(string chapter)
        {
            var row = Current;
            if (InIntro || row == null || chapter != Chapter || (row.Requires != null && !Playing.HasSeen(row.Requires))) return false;
            foreach (var grant in row.Gear) Playing.MarkOnce(grant);
            Playing.MarkOnce(row.End);
            if (!row.Done(Playing)) return false;
            Chapter = Latest(Playing);
            if (Replaying && Chapter == Frontier) Playing = Save;
            return true;
        }
    }
}
