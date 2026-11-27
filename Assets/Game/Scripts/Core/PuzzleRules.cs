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

        /// <summary>Hints come in data order and start over after the last one.</summary>
        public static string Hint(PuzzleDef puzzle, int alreadyShown)
        {
            if (puzzle.hints.Count == 0) return "";
            return puzzle.hints[alreadyShown % puzzle.hints.Count];
        }
    }
}
