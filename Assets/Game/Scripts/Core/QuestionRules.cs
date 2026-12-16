using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    /// <summary>
    /// Questions in the notebook (game-spec 3.5). Whether one has come up and whether it has been
    /// answered are flags, so conditions, locked places and the save work with them as they are.
    /// </summary>
    public static class QuestionRules
    {
        /// <summary>Flag set once the story has left the question in the notebook.</summary>
        public static string AskedFlag(string id) => "asked_" + id;

        /// <summary>Flag set once it is answered. Data can ask for it with "flag:answered_...".</summary>
        public static string AnsweredFlag(string id) => "answered_" + id;

        /// <summary>Flag set once the player has looked at it on the questions page.</summary>
        public static string SeenFlag(string id) => "qseen_" + id;

        public static bool IsAsked(GameState state, QuestionDef q) => state.HasFlag(AskedFlag(q.id));
        public static bool IsAnswered(GameState state, QuestionDef q) => state.HasFlag(AnsweredFlag(q.id));

        /// <summary>Whether the question comes from a chapter before this one.</summary>
        public static bool IsPast(ChapterData data, QuestionDef q) => data.carriedQuestions.Contains(q);

        /// <summary>Questions waiting for an answer: this chapter's first, then the ones left over from earlier chapters.</summary>
        public static List<QuestionDef> Open(ChapterData data, GameState state) =>
            data.questions.Concat(data.carriedQuestions)
                .Where(q => IsAsked(state, q) && !IsAnswered(state, q)).ToList();

        /// <summary>Questions already answered, oldest chapter first.</summary>
        public static List<QuestionDef> Answered(ChapterData data, GameState state) =>
            data.AllQuestions.Where(q => IsAnswered(state, q)).ToList();

        /// <summary>Whether a question has come up that the player has not looked at yet.</summary>
        public static bool HasUnseen(ChapterData data, GameState state) =>
            data.AllQuestions.Any(q => IsAsked(state, q) && !state.HasFlag(SeenFlag(q.id)));

        /// <summary>
        /// A core question the player could answer right now: it is open and every piece of its
        /// answer is in hand. The game then points at the notebook, without saying which pieces.
        /// A side question never does this; it is the player's to notice.
        /// </summary>
        public static QuestionDef ReadyToAnswer(ChapterData data, GameState state) =>
            Open(data, state).Find(q => q.core && q.answer.All(state.HasEvidence));

        /// <summary>
        /// null when the placed evidence answers the question, in any order. Otherwise the first
        /// placed piece that does not belong, or "" when every piece belongs but some are missing.
        /// </summary>
        public static string FirstWrong(QuestionDef q, IReadOnlyList<string> placed)
        {
            foreach (string id in placed)
                if (!q.answer.Contains(id)) return id;
            return q.answer.All(placed.Contains) ? null : "";
        }

        /// <summary>What the question has to say about this wrong piece of evidence, or null.</summary>
        public static QuestionReactionDef ReactionFor(QuestionDef q, string evidenceId) =>
            q.reactions.Find(r => r.evidence == evidenceId);

        /// <summary>Hints come in data order and start over after the last one.</summary>
        public static string Hint(QuestionDef q, int alreadyShown) =>
            q.hints.Count == 0 ? "" : q.hints[alreadyShown % q.hints.Count];

        /// <summary>
        /// The hotspots of this chapter that have something new to say once the question is
        /// answered: one of their reactions waits for its answered flag. As GameState.HotspotKey.
        /// </summary>
        public static List<string> HotspotsWaitingFor(ChapterData data, QuestionDef q)
        {
            string flag = AnsweredFlag(q.id);
            var keys = new List<string>();
            foreach (var location in data.locations)
                foreach (var hotspot in location.hotspots)
                    if (hotspot.reactions.Any(r => Condition.Parse(r.condition).Terms
                            .Any(t => t.IsFlag && !t.Negated && t.Id == flag)))
                        keys.Add(GameState.HotspotKey(location.id, hotspot.id));
            return keys;
        }
    }
}
