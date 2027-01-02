using System;

namespace Flyboyz.Core
{
    public enum StoryChapter { Opening, Safehouse, Lab, Attic, Crossing, Return, Mill, Finished }

    // The same permanent facts used by the missions also unlock the next chapter.
    // A replay has its own disposable ledger until it catches up with the live save.
    public sealed class StoryRoute
    {
        public const string Leak = "event.story.rail_leak";
        public const string Archive = "event.story.archive", MillExit = "event.story.mill_exit";
        public CampaignProgress Save { get; }
        public CampaignProgress Playing { get; private set; }
        public StoryChapter Chapter { get; private set; }
        public bool Replaying => Playing != Save;
        public StoryChapter Frontier => Latest(Save);

        public StoryRoute(CampaignProgress save)
        {
            Save = save ?? throw new ArgumentNullException(nameof(save));
            Playing = Save;
            Chapter = Frontier;
        }

        private static StoryChapter Latest(CampaignProgress progress)
        {
            if (!progress.HasSeen(MissionSession.Surface)) return StoryChapter.Opening;
            var gear = new WeaponKit(progress);
            if (!gear.Learned(Weapon.Staff)) return StoryChapter.Safehouse;
            // Existing saves past the archive already know why the squad went to the lab.
            if (!progress.HasSeen(Archive))
                return progress.HasSeen(Leak) ? StoryChapter.Lab : StoryChapter.Safehouse;
            if (!progress.HasSeen(AtticMission.Leave)) return StoryChapter.Attic;
            if (!progress.HasSeen(BasketMission.Clue)) return StoryChapter.Crossing;
            if (!gear.Learned(Weapon.Pebble) || !gear.Learned(Weapon.Reel)) return StoryChapter.Return;
            return progress.HasSeen(MillExit) ? StoryChapter.Finished : StoryChapter.Mill;
        }

        public bool Reached(StoryChapter chapter) =>
            chapter >= StoryChapter.Opening && chapter <= StoryChapter.Mill && chapter <= Frontier;

        public bool Select(StoryChapter chapter)
        {
            if (!Reached(chapter)) return false;
            Chapter = chapter;
            if (chapter == Frontier) { Playing = Save; return true; }

            Playing = new CampaignProgress();
            if (chapter == StoryChapter.Opening) return true;
            Playing.Advance(5, RescueCheckpoint.Regrouped);
            foreach (Talent talent in Enum.GetValues(typeof(Talent)))
                for (int i = 0; i < Save.Rank(talent); i++) Playing.Spend(talent);
            Playing.MarkOnce(MissionSession.Ambush);
            Playing.MarkOnce(MissionSession.Surface);
            var gear = new WeaponKit(Playing);
            if (chapter > StoryChapter.Safehouse)
            {
                gear.Teach(Weapon.Staff);
                Playing.MarkOnce(Leak);
            }
            if (chapter > StoryChapter.Lab) Playing.MarkOnce(Archive);
            if (chapter > StoryChapter.Attic) Playing.MarkOnce(AtticMission.Leave);
            if (chapter > StoryChapter.Crossing) Playing.MarkOnce(BasketMission.Clue);
            if (chapter > StoryChapter.Return) { gear.Teach(Weapon.Pebble); gear.Teach(Weapon.Reel); }
            return true;
        }

        // The memory is a checkpoint within Safehouse. A retry starts at the first
        // fold. A complete conversation survives leaving before the last prompt.
        public bool InMemory => Chapter == StoryChapter.Safehouse &&
            Playing.HasSeen(WeaponRow.For(Weapon.Staff).Lesson);

        public bool BeginMemory() => Chapter == StoryChapter.Safehouse &&
            new WeaponKit(Playing).Teach(Weapon.Staff);

        public bool Remember(RailSpy memory) => InMemory && memory != null && memory.Done &&
            Playing.MarkOnce(Leak);

        // Scene owners call only on their actual completion edge. Opening and Crossing
        // already record their own mandatory facts in MissionSession before this call.
        public bool Complete(StoryChapter chapter)
        {
            if (chapter != Chapter || chapter == StoryChapter.Finished) return false;
            var gear = new WeaponKit(Playing);
            switch (chapter)
            {
                case StoryChapter.Safehouse: if (!InMemory || !Playing.HasSeen(Leak)) return false; break;
                case StoryChapter.Lab: Playing.MarkOnce(Archive); break;
                case StoryChapter.Attic: Playing.MarkOnce(AtticMission.Leave); break;
                case StoryChapter.Return: gear.Teach(Weapon.Pebble); gear.Teach(Weapon.Reel); break;
                case StoryChapter.Mill: Playing.MarkOnce(MillExit); break;
            }
            if (Latest(Playing) != chapter + 1) return false;
            Chapter++;
            if (Chapter == Frontier) Playing = Save;
            return true;
        }
    }
}
