namespace Game.Core
{
    /// <summary>What the player answered on a puzzle board.</summary>
    public readonly struct PuzzleAnswer
    {
        public readonly bool Correct;
        /// <summary>The wrong-answer sentence of the option or region itself. Empty when it has none.</summary>
        public readonly string Wrong;

        public PuzzleAnswer(bool correct, string wrong)
        {
            Correct = correct;
            Wrong = wrong ?? "";
        }
    }

    /// <summary>Rules of the puzzle screen that depend only on data.</summary>
    public static class PuzzleRules
    {
        /// <summary>The answer's own sentence when it has one, otherwise the puzzle's.</summary>
        public static string WrongMessage(PuzzleDef puzzle, string own) =>
            !string.IsNullOrEmpty(own) ? own : puzzle.wrong;

        /// <summary>
        /// order_cards: whether the cards lie in the right order. The arrangement holds, slot by slot,
        /// each card's position in the data, and the data lists the cards in the right order.
        /// </summary>
        public static bool IsInOrder(System.Collections.Generic.IReadOnlyList<int> arrangement)
        {
            for (int i = 0; i < arrangement.Count; i++)
                if (arrangement[i] != i) return false;
            return true;
        }

        /// <summary>
        /// match_pairs: whether every left card is joined to its own right card. links holds, for
        /// each left card, the pair its joined right card belongs to (-1 when it is not joined).
        /// </summary>
        public static bool AllMatched(System.Collections.Generic.IReadOnlyList<int> links)
        {
            for (int i = 0; i < links.Count; i++)
                if (links[i] != i) return false;
            return links.Count > 0;
        }

        /// <summary>Hints come in data order and start over after the last one.</summary>
        public static string Hint(PuzzleDef puzzle, int alreadyShown)
        {
            if (puzzle.hints.Count == 0) return "";
            return puzzle.hints[alreadyShown % puzzle.hints.Count];
        }
    }
}
