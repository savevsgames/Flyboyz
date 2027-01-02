using System;
using System.Collections.Generic;

namespace Flyboyz.Core
{
    public enum AtticStep { Home, Rest, Warning, Duel, Departure, Complete }

    // Enemy time applies to the ambush alone. It does not spend the pilot's stamina.
    public sealed class AtticMission
    {
        public const string Home = "event.attic.home", Leave = "event.attic.leave";
        public const string Mom = "actor.mom";
        public const float RestSeconds = 2.4f, RetrySeconds = .55f, DiveSeconds = .35f;
        public static readonly IReadOnlyList<OpeningLine> Lines = Array.AsReadOnly(new[]
        {
            new OpeningLine(Home, RescueMission.Kid, "DRAFT | Mom? Dad put me in his chamber. The water hit before he could get out.", true),
            new OpeningLine(Home, Mom, "DRAFT | Did you see where he went?", true),
            new OpeningLine(Home, RescueMission.Kid, "DRAFT | I tried. Everything went blue.", true),
            new OpeningLine(Home, Mom, "DRAFT | I'll go find out. You rest your wings, honey. Just for a minute.", true),
            new OpeningLine(Leave, RescueMission.Kid, "DRAFT | Moths took out the light. A spider went for my bed. Mantis knows where I sleep.", true),
            new OpeningLine(Leave, RescueMission.Kid, "DRAFT | If I stay, they'll come back. I've got to get to the safehouse.", true)
        });

        public OpeningDialogue Dialogue { get; } = new OpeningDialogue();
        public AtticStep Step { get; private set; } = AtticStep.Home;
        public const int Moths = 2, Spider = Moths, Count = Moths + 1;
        private readonly EnemyWaves attackers = new EnemyWaves(Count);
        public int Remaining => attackers.Remaining;
        public int Misses { get; private set; }
        public float Dive { get; private set; }
        private float rest = RestSeconds;

        public AtticMission() => Dialogue.Begin(Home, Lines);

        public void Retry()
        {
            if (Step != AtticStep.Duel && Step != AtticStep.Warning) return;
            attackers.Reset();
            Dive = 0;
            rest = RetrySeconds;
            Step = AtticStep.Rest;
        }

        public void Tick(float seconds, bool paused, bool evadePressed)
        {
            if (paused) return;
            if (!(seconds >= 0 && seconds < float.PositiveInfinity)) throw new ArgumentOutOfRangeException(nameof(seconds));
            switch (Step)
            {
                case AtticStep.Home:
                    if (!Dialogue.Current.HasValue) Step = AtticStep.Rest;
                    break;
                case AtticStep.Rest:
                    if ((rest -= seconds) <= 0) Step = AtticStep.Warning;
                    break;
                case AtticStep.Warning:
                    Dive = Math.Min(1, Dive + seconds * FlyTime.FocusRate / DiveSeconds);
                    if (Dive >= 1) { Misses++; Retry(); }
                    else if (evadePressed) Step = AtticStep.Duel;
                    break;
                case AtticStep.Departure:
                    if (!Dialogue.Current.HasValue) Step = AtticStep.Complete;
                    break;
            }
        }

        public void AssassinDown(int slot)
        {
            if (Step != AtticStep.Duel || !attackers.KnockOut(0, slot) || !attackers.Cleared) return;
            Step = AtticStep.Departure;
            Dialogue.Begin(Leave, Lines);
        }
    }
}
