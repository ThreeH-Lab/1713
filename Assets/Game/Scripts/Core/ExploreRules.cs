using System.Collections.Generic;

namespace Game.Core
{
    public sealed class MoveOption
    {
        public LocationDef Location;
        public bool Unlocked;
        /// <summary>Text for the list. A locked place shows its reason: "17층 복도 (단서 부족)".</summary>
        public string Label;
    }

    /// <summary>Rules of the explore screen that depend only on data and state.</summary>
    public static class ExploreRules
    {
        /// <summary>First reaction whose condition holds, checked from the top.</summary>
        public static ReactionDef ReactionFor(HotspotDef hotspot, GameState state)
        {
            foreach (var reaction in hotspot.reactions)
                if (Condition.Evaluate(reaction.condition, state)) return reaction;
            return null;
        }

        /// <summary>
        /// Whether the spot is drawn as already looked at. It is not when pressing it now would say
        /// something it has not said yet: a place with news never looks finished.
        /// </summary>
        public static bool LooksSeen(string locationId, HotspotDef hotspot, GameState state)
        {
            if (!state.IsSeen(locationId, hotspot.id)) return false;
            string heard = state.HeardAt(locationId, hotspot.id);
            if (heard == null) return true;
            var now = ReactionFor(hotspot, state);
            return now == null || now.dialogue == heard;
        }

        /// <summary>Picture of the person standing at this spot right now, or "" when nobody is.</summary>
        public static string FigureFor(HotspotDef hotspot, GameState state) =>
            hotspot.figure != "" && Condition.Evaluate(hotspot.figureIf, state) ? hotspot.figure : "";

        /// <summary>Every location in data order. Locked ones are listed but cannot be chosen.</summary>
        public static List<MoveOption> MoveOptions(ChapterData data, GameState state)
        {
            var options = new List<MoveOption>();
            foreach (var location in data.locations)
            {
                bool unlocked = Condition.Evaluate(location.unlock, state);
                options.Add(new MoveOption
                {
                    Location = location,
                    Unlocked = unlocked,
                    Label = unlocked || location.lockedLabel == ""
                        ? location.name
                        : $"{location.name} ({location.lockedLabel})",
                });
            }
            return options;
        }

        /// <summary>
        /// The answers offered at the end of a dialogue right now. Answers that share a label
        /// are one button: the first of them whose condition holds is the one offered.
        /// </summary>
        public static List<ChoiceDef> ChoicesFor(DialogueDef dialogue, GameState state)
        {
            var offered = new List<ChoiceDef>();
            foreach (var choice in dialogue.choices)
            {
                if (!Condition.Evaluate(choice.condition, state)) continue;
                if (offered.Exists(c => c.label == choice.label)) continue;
                offered.Add(choice);
            }
            return offered;
        }

        /// <summary>First trigger that has not fired yet and whose condition holds, or null.</summary>
        public static TriggerDef PendingTrigger(ChapterData data, GameState state)
        {
            foreach (var trigger in data.chapter.triggers)
                if (!state.HasFlag(GameState.FiredFlag(trigger.id)) && Condition.Evaluate(trigger.condition, state))
                    return trigger;
            return null;
        }
    }
}
