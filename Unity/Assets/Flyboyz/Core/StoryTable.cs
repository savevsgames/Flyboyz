using System;
using System.Collections.Generic;
using System.Linq;

namespace Flyboyz.Core
{
    public static class StoryChapter
    {
        public const string Opening = "chapter.opening", Safehouse = "chapter.safehouse",
            Lab = "chapter.lab", Attic = "chapter.attic", Return = "chapter.return",
            Crossing = "chapter.crossing", Mill = "chapter.mill", Finished = "chapter.finished";
    }

    public enum SceneKind { Play, Flashback, Card, Ladybug }

    public sealed class StoryRow
    {
        public readonly string Id, Title, Scene, End, Card, Memory, Requires, Notes;
        public readonly SceneKind Kind;
        public readonly string[] Facts, Gear, Rewards;
        public readonly bool Alone;
        public StoryRow(string id, string title, string scene, string end, string[] facts = null,
            string[] gear = null, string[] rewards = null, string card = null, string memory = null,
            string requires = null, bool alone = false, string notes = null, SceneKind kind = SceneKind.Play)
        {
            Id = id;
            Title = title;
            Scene = scene;
            End = end;
            Gear = gear ?? Array.Empty<string>();
            Rewards = rewards ?? Array.Empty<string>();
            Facts = (facts ?? Array.Empty<string>()).Concat(Gear).Append(end).Distinct().ToArray();
            Card = card;
            Memory = memory;
            Requires = requires;
            Alone = alone;
            Notes = notes;
            Kind = memory != null ? SceneKind.Flashback : card != null ? SceneKind.Card : kind;
        }

        public bool Done(CampaignProgress progress) => progress.HasSeen(End) && Gear.All(progress.HasSeen);
        public void Seed(CampaignProgress progress)
        {
            if (Id == StoryChapter.Opening) progress.Advance(5, RescueCheckpoint.Regrouped);
            foreach (var fact in Facts) progress.MarkOnce(fact);
        }
    }

    public static class StoryTable
    {
        public const int RanksPerTalent = 2;
        public const string Title = "event.story.title";
        public static readonly string[] Rally = { "event.rally.veteran_01", "event.rally.veteran_02",
            "event.rally.veteran_03", "event.rally.veteran_04" };
        // Reserved grants for planned content. No rally scene or unlock is synthesized.
        public static readonly string[] ReservedGear = { "event.jackpot.needle", "event.jackpot.nunchucks" };
        private static readonly string[] Jobs = { "event.rescue.door", "event.rescue.pipe", "event.rescue.coils", "event.rescue.release" };

        public static readonly IReadOnlyList<StoryRow> Rows = Array.AsReadOnly(new[]
        {
            new StoryRow(StoryChapter.Opening, "Opening", "Opening.unity", Title,
                new[] { "event.opening.arrival", "event.opening.scan", "event.opening.briefing", "event.opening.training",
                    "event.opening.ceremony", "event.opening.seal", "event.opening.rescue", "event.rescue.relay_one", "event.rescue.relay_two", "event.rescue.coils",
                    "event.rescue.pipe", "event.rescue.release", "event.rescue.door", "event.rescue.reunion",
                    "event.rescue.entrance", "event.rescue.ambush", "event.opening.surface" },
                rewards: new[] { "event.opening.training", "event.opening.rescue", "event.rescue.reunion" },
                requires: "event.opening.surface"),
            new StoryRow(StoryChapter.Safehouse, "Safehouse", "StorySafehouse.unity", "event.story.rail_leak",
                gear: new[] { "event.jackpot.staff" }, memory: "CurtainRail.unity", requires: "event.story.rail_leak",
                card: "Jackpot hands you a toothpick staff. You remember a night on the curtain rail with Dad.\n\nEnter   Take the staff and remember"),
            new StoryRow(StoryChapter.Lab, "Lab archive", "StoryLabArchive.unity", "event.story.archive",
                card: "The archive shows Mantis breaking out of his cage. The staff mention a shuttered club at the edge of town.\n\nEnter   Leave the archive"),
            new StoryRow(StoryChapter.Attic, "Family attic", "Attic.unity", "event.attic.leave",
                new[] { "event.attic.home" }, rewards: new[] { "event.attic.leave" }, alone: true),
            new StoryRow(StoryChapter.Return, "Back at the safehouse", "StorySafehouse.unity", "event.jackpot.reel",
                gear: new[] { "event.jackpot.pebble", "event.jackpot.reel" },
                card: "Jackpot lays a pebble and a fly paper reel on the mitt. Time to follow the grain deliveries.\n\nEnter   Take the gear",
                notes: "Before the captive talks. No information from the crossing yet."),
            new StoryRow(StoryChapter.Crossing, "Household crossing", "Opening.unity", "event.basket.clue",
                new[] { "event.basket.caught", "event.basket.questions" }, requires: "event.basket.clue"),
            new StoryRow(StoryChapter.Mill, "Market mill", "MarketMill.unity", "event.story.mill_exit",
                rewards: new[] { "event.story.mill_exit" })
        });

        public static int Budget => Rows.Sum(row => row.Rewards.Length) + 1;

        public static int Earned(CampaignProgress p)
        {
            int points = 0;
            foreach (var row in Rows)
            foreach (var fact in row.Rewards)
                if (p.HasSeen(fact) || (fact == "event.opening.training" && p.OpeningStep >= 3) ||
                    (fact == "event.opening.rescue" && p.Checkpoint >= RescueCheckpoint.Rescued) ||
                    (fact == "event.rescue.reunion" && p.Checkpoint >= RescueCheckpoint.Regrouped)) points++;
            foreach (var fact in Rally) if (!p.HasSeen(fact)) return points;
            return points + 1;
        }

        public static bool WithPilot(CampaignProgress p, StoryRow row, int slot)
        {
            if (row.Alone) return false;
            if (p.HasSeen("event.story.farm_lost")) return p.HasSeen(Rally[slot]);
            return p.Checkpoint == RescueCheckpoint.Regrouped || p.HasSeen(Jobs[slot]);
        }
    }
}
