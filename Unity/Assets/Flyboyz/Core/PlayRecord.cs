using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Flyboyz.Core
{
    // A chapter tally has no authority over unlocks. The same units are used by the totals and the export.
    public sealed class PlayTally
    {
        private readonly Dictionary<Weapon, long> hits = new Dictionary<Weapon, long>();
        public double ActiveSeconds { get; internal set; }
        public double RetrySeconds { get; internal set; }
        public double FlyLengths { get; internal set; }
        public long Retries { get; internal set; }
        public long Beaten { get; internal set; }
        public long HitsTaken { get; internal set; }
        public long Blocks { get; internal set; }
        public long Parries { get; internal set; }
        public long Dodges { get; internal set; }
        public long LongestChain { get; internal set; }
        public bool HealthOff { get; internal set; }
        public double? BestReplaySeconds { get; internal set; }
        public long HitsLanded
        {
            get
            {
                long n = 0;
                foreach (long count in hits.Values) n += count;
                return n;
            }
        }
        public long HitsWith(Weapon weapon) => hits.TryGetValue(weapon, out long n) ? n : 0;
        internal void AddHits(Weapon weapon, long count) => hits[weapon] = HitsWith(weapon) + count;

        internal void Add(PlayTally other)
        {
            ActiveSeconds += other.ActiveSeconds;
            RetrySeconds += other.RetrySeconds;
            FlyLengths += other.FlyLengths;
            Retries += other.Retries;
            Beaten += other.Beaten;
            HitsTaken += other.HitsTaken;
            Blocks += other.Blocks;
            Parries += other.Parries;
            Dodges += other.Dodges;
            LongestChain = Math.Max(LongestChain, other.LongestChain);
            HealthOff |= other.HealthOff;
            foreach (var item in other.hits) AddHits(item.Key, item.Value);
        }
    }

    public sealed class PlayRecord
    {
        internal readonly SortedDictionary<string, PlayTally> Chapters =
            new SortedDictionary<string, PlayTally>(StringComparer.Ordinal);
        private readonly HashSet<string> facts = new HashSet<string>(StringComparer.Ordinal);
        private CampaignProgress ledger;
        private string chapter;
        private PlayTally attempt;
        private long chain;
        private bool replay;
        private double replaySeconds;

        public PlayTally For(string id) => Chapters.TryGetValue(id, out var tally) ? tally : new PlayTally();

        public PlayTally Total
        {
            get
            {
                var sum = new PlayTally();
                foreach (var tally in Chapters.Values) sum.Add(tally);
                return sum;
            }
        }

        public void Begin(string id, bool replaying, CampaignProgress progress)
        {
            Quit();
            ledger = progress ?? throw new ArgumentNullException(nameof(progress));
            chapter = id ?? throw new ArgumentNullException(nameof(id));
            replay = replaying;
            facts.UnionWith(ledger.Events);
            attempt = new PlayTally();
        }

        public void Active(double seconds, bool healthEnabled)
        {
            if (attempt == null || !(seconds > 0) || double.IsInfinity(seconds)) return;
            attempt.ActiveSeconds += seconds;
            attempt.HealthOff |= !healthEnabled;
            if (replay) replaySeconds += seconds;
        }

        // One world unit is an adult fly length. The adapter excludes walking and spawns.
        public void Flew(double lengths)
        {
            if (attempt != null && lengths > 0 && !double.IsInfinity(lengths)) attempt.FlyLengths += lengths;
        }

        public void Hit(Weapon weapon)
        {
            if (attempt == null) return;
            attempt.AddHits(weapon, 1);
            attempt.LongestChain = Math.Max(attempt.LongestChain, ++chain);
        }

        public void Defended(AttackOutcome outcome)
        {
            if (attempt == null) return;
            if (outcome == AttackOutcome.Hit) { attempt.HitsTaken++; chain = 0; }
            if (outcome == AttackOutcome.Blocked) attempt.Blocks++;
            if (outcome == AttackOutcome.Countered || outcome == AttackOutcome.Parried) attempt.Parries++;
        }

        public void Dodged() { if (attempt != null) attempt.Dodges++; }
        public void BeatEnemy() { if (attempt != null) attempt.Beaten++; }

        private PlayTally Current()
        {
            if (!Chapters.TryGetValue(chapter, out var t)) Chapters.Add(chapter, t = new PlayTally());
            return t;
        }

        // The story slot may also be saved after purchases, returning to the menu or retrying I/O.
        // Only fresh facts end a segment. Several facts written together commit just once.
        public bool Checkpoint()
        {
            if (attempt == null || replay) return false;
            bool changed = false;
            foreach (string id in ledger.Events) changed |= facts.Add(id);
            if (!changed) return false;
            Current().Add(attempt);
            attempt = new PlayTally();
            return true;
        }

        public bool Retry()
        {
            if (attempt == null) return false;
            if (!replay)
            {
                var chapterStats = Current();
                chapterStats.Retries++;
                chapterStats.RetrySeconds += attempt.ActiveSeconds;
            }
            attempt = new PlayTally();
            chain = 0;
            return !replay;
        }

        public bool Finish()
        {
            bool changed = Checkpoint();
            // Replaying a card without a controllable pilot must not set a zero-second record.
            if (attempt != null && replay && replaySeconds > 0)
            {
                var t = Current();
                if (!t.BestReplaySeconds.HasValue || replaySeconds < t.BestReplaySeconds.Value)
                {
                    t.BestReplaySeconds = replaySeconds;
                    changed = true;
                }
            }
            Quit();
            return changed;
        }

        public void Quit()
        {
            attempt = null;
            ledger = null;
            chapter = null;
            facts.Clear();
            chain = 0;
            replaySeconds = 0;
        }

        public string ToText()
        {
            var lines = new StringBuilder("Flyboyz playtest\n");
            void Write(string id, PlayTally t)
            {
                lines.AppendLine(id);
                lines.AppendFormat(CultureInfo.InvariantCulture,
                    "Active {0:F2} min  |  Retries {1} ({2:F2} min)  |  Flight {3:F1} fly lengths\n" +
                    "Beaten {4}  |  Hits landed {5}  |  Taken {6}  |  Blocks {7}  |  Parries {8}  |  Dodges {9}  |  Best chain {10}  |  Health off {11}\n",
                    t.ActiveSeconds/60, t.Retries, t.RetrySeconds/60, t.FlyLengths, t.Beaten, t.HitsLanded,
                    t.HitsTaken, t.Blocks, t.Parries, t.Dodges, t.LongestChain, t.HealthOff);
                foreach (Weapon weapon in Enum.GetValues(typeof(Weapon)))
                    lines.Append(weapon).Append(' ').Append(t.HitsWith(weapon)).Append("  ");
                if (t.BestReplaySeconds.HasValue)
                    lines.AppendFormat(CultureInfo.InvariantCulture, "Best replay {0:F2} s", t.BestReplaySeconds);
                lines.AppendLine().AppendLine();
            }
            Write("Total", Total);
            foreach (var item in Chapters) Write(item.Key, item.Value);
            return lines.ToString();
        }
    }
}
