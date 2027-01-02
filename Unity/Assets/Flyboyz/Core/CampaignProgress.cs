using System;
using System.Collections.Generic;

namespace Flyboyz.Core
{
    public enum Talent { Stealth, Strength, Toughness }

    public sealed class CampaignProgress
    {
        public const int MaxRank = StoryTable.RanksPerTalent;
        internal const int MaxEvents = 256;
        private const float PerRank = 0.1f;
        private const int Ceremony = 3, Sealed = 4, Rescue = 5;
        private readonly int[] ranks = new int[3];
        private readonly SortedSet<string> seen = new SortedSet<string>(StringComparer.Ordinal);

        public int OpeningStep { get; private set; }
        public RescueCheckpoint Checkpoint { get; private set; }
        internal IEnumerable<string> Events => seen;
        public int Rank(Talent talent) => ranks[(int)talent];
        public float DetectionScale => 1f - PerRank * Rank(Talent.Stealth);
        public float ImpactScale => 1f + PerRank * Rank(Talent.Strength);
        public float HealthScale => 1f + PerRank * Rank(Talent.Toughness);

        // The save never supplies a wallet. Replaying a checkpoint cannot mint points.
        public int Points => StoryTable.Earned(this)
                           - Rank(Talent.Stealth) - Rank(Talent.Strength) - Rank(Talent.Toughness);

        public const float CombatRange = 30;
        public Func<bool> CombatProbe { private get; set; }
        public bool EnemiesNearby => CombatProbe?.Invoke() == true;
        public static bool Threat(bool fight, bool noticed, float distance, bool visible) =>
            fight || noticed || (visible && distance <= CombatRange);

        public bool Spend(Talent talent)
        {
            if (talent < Talent.Stealth || talent > Talent.Toughness ||
                EnemiesNearby || Points <= 0 || Rank(talent) >= MaxRank) return false;
            ranks[(int)talent]++;
            return true;
        }

        // Record a safe snapshot from the mission owner, never a transient crossing.
        public bool Advance(int openingStep, RescueCheckpoint checkpoint)
        {
            if (openingStep < OpeningStep || openingStep > Rescue || checkpoint < Checkpoint ||
                checkpoint > RescueCheckpoint.Regrouped) return false;
            if (openingStep < Sealed && checkpoint != RescueCheckpoint.BeforeSeal ||
                openingStep == Sealed && checkpoint != RescueCheckpoint.Protected ||
                openingStep == Rescue && checkpoint < RescueCheckpoint.Rescued) return false;
            OpeningStep = openingStep;
            Checkpoint = checkpoint;
            return true;
        }

        // Story lessons and dialogue are permanent facts independent of rank purchases.
        public bool HasSeen(string id) => seen.Contains(id);

        public bool MarkOnce(string id)
        {
            if (string.IsNullOrEmpty(id) || id.Length > 96 || seen.Count >= MaxEvents) return false;
            foreach (char c in id)
                if (!(c >= 'a' && c <= 'z' || c >= '0' && c <= '9' || c == '.' || c == '_'))
                    return false;
            return seen.Add(id);
        }
    }
}
