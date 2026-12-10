using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    /// <summary>
    /// Joining two pieces of evidence in the notebook (game-spec 3.5). A pair that means
    /// something is listed in links.json. Joining is never needed to go on.
    /// </summary>
    public static class LinkRules
    {
        /// <summary>Flag set once a pair has been joined. Data can ask for it with "flag:linked_...".</summary>
        public static string Flag(string linkId) => "linked_" + linkId;

        /// <summary>The pair made of these two, in either order, or null.</summary>
        public static LinkDef Find(ChapterData data, string a, string b) =>
            data.AllLinks.FirstOrDefault(l => (l.a == a && l.b == b) || (l.a == b && l.b == a));

        /// <summary>Whether the notebook offers joining: there are pairs in the game and two things to join.</summary>
        public static bool CanLink(ChapterData data, GameState state) =>
            state.evidence.Count >= 2 && data.AllLinks.Any();

        /// <summary>What the player has worked out so far, oldest chapter first.</summary>
        public static List<string> Insights(ChapterData data, GameState state) =>
            data.AllLinks.Where(l => state.HasFlag(Flag(l.id))).Select(l => l.note).ToList();
    }
}
