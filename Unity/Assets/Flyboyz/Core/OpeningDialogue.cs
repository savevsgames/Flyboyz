using System;
using System.Collections.Generic;
using static Flyboyz.Core.OpeningMission;

namespace Flyboyz.Core
{
    public readonly struct OpeningLine
    {
        public readonly string Trigger, Speaker, Text;
        public readonly bool Required;
        public OpeningLine(string trigger, string speaker, string text, bool required)
        {
            Trigger = trigger;
            Speaker = speaker;
            Text = text;
            Required = required;
        }
    }

    public static class OpeningScript
    {
        private const string Dad = RescueMission.Dad, Kid = RescueMission.Kid,
            General = "actor.general_fliesenhover", Scout = "actor.veteran_04";

        public static readonly IReadOnlyList<OpeningLine> Lines = Array.AsReadOnly(new[]
        {
            new OpeningLine(Arrival, Kid, "DRAFT | You fly down here every morning?", false),
            new OpeningLine(Arrival, Dad, "DRAFT | Only on the days I go to work.", false),
            new OpeningLine(Scan, Dad, "DRAFT | Wings out, son. It counts them.", false),
            new OpeningLine(Briefing, General, "DRAFT | Fly into the training ring, Commander. Make them spot you. Then report to the serum lab.", true),
            new OpeningLine(Briefing, Kid, "DRAFT | Dad, show me the turn again.", true),
            new OpeningLine(Briefing, Dad, "DRAFT | Watch my feet. Let him throw the punch first.", true),
            new OpeningLine(Training, Kid, "DRAFT | I always turn too early.", false),
            new OpeningLine(Training, Dad, "DRAFT | So did I. We'll try again after work.", false),
            new OpeningLine(Ceremony, General, "DRAFT | Squad, take one through four. Commander, five is yours.", true),
            new OpeningLine(Seal, Dad, "DRAFT | Eyes on me, son. Keep those wings tucked.", true),
            new OpeningLine(Extract, Kid, "DRAFT | Where's my dad?", true),
            new OpeningLine(Extract, "actor.veteran_01", "DRAFT | That was the Commander's pod. Who's leading us out?", true),
            new OpeningLine(Extract, Scout, "DRAFT | Jackpot needs a wing at the coils. Meet me at the vent, little brother.", true),
            new OpeningLine(Release, Kid, "DRAFT | Got it! Come through!", false),
            new OpeningLine(Reunion, Scout, "DRAFT | Five of us. Stay low. I'll slip ahead and check the vent.", true),
            new OpeningLine("event.basket.questions", Kid, "DRAFT | Who sent you to strip the fruit trees?", true),
            new OpeningLine("event.basket.questions", "actor.fruit_fly", "DRAFT | Mantis. He wants to know how far we can get before the farmers notice.", true),
            new OpeningLine("event.basket.questions", Kid, "DRAFT | Where do you report back?", true),
            new OpeningLine("event.basket.questions", "actor.fruit_fly", "DRAFT | That old club past the last house. The sign's missing a few letters.", true),
            new OpeningLine("event.basket.questions", Kid, "DRAFT | What's in those loads heading there?", true),
            new OpeningLine("event.basket.questions", "actor.fruit_fly", "DRAFT | Food for the ranks. Supplies for Longlegs. He needs more antidote before we ship out.", true),
            new OpeningLine("event.basket.questions", Kid, "DRAFT | Scout, follow the next load. We can cut off his supplies.", true)
        });
    }

    public sealed class OpeningDialogue
    {
        private readonly HashSet<string> seen = new HashSet<string>();
        private readonly Queue<OpeningLine> pending = new Queue<OpeningLine>();
        public OpeningLine? Current => pending.Count == 0 ? (OpeningLine?)null : pending.Peek();
        public bool HazardsPaused => Current?.Required == true;

        // Subscribe directly to Fired. Mandatory beats supersede ambient banter.
        public void Begin(string trigger) => Begin(trigger, OpeningScript.Lines);

        public void Begin(string trigger, IReadOnlyList<OpeningLine> lines)
        {
            if (seen.Contains(trigger)) return;
            foreach (var line in lines)
            {
                if (line.Trigger != trigger) continue;
                if (line.Required && !HazardsPaused) pending.Clear();
                if (!line.Required && HazardsPaused) return;
                seen.Add(trigger);
                pending.Enqueue(line);
            }
        }

        public void Advance()
        {
            if (pending.Count > 0) pending.Dequeue();
        }

        public void Skip()
        {
            string id = Current?.Trigger;
            while (pending.Count > 0 && pending.Peek().Trigger == id) pending.Dequeue();
        }
    }
}
