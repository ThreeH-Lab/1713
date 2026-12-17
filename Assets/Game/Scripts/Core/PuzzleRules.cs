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

    /// <summary>A stretch of a fill_blanks sentence: plain words, or a blank.</summary>
    public readonly struct LinePiece
    {
        public readonly string text;
        /// <summary>The blank's number, or -1 for plain words.</summary>
        public readonly int blank;

        public LinePiece(string text, int blank)
        {
            this.text = text;
            this.blank = blank;
        }
    }

    /// <summary>Rules of the puzzle screen that depend only on data.</summary>
    public static class PuzzleRules
    {
        /// <summary>The answer's own sentence when it has one, otherwise the puzzle's.</summary>
        public static string WrongMessage(PuzzleDef puzzle, string own) =>
            !string.IsNullOrEmpty(own) ? own : puzzle.wrong;

        /// <summary>
        /// find_differences: which difference lies under this point of the picture, or -1 when the
        /// two pictures agree there. x runs from the left edge and y from the top, both 0 to 1.
        /// </summary>
        public static int SpotAt(PuzzleDef puzzle, float x, float y)
        {
            for (int i = 0; i < puzzle.spots.Count; i++)
                foreach (var rect in puzzle.spots[i].rects)
                    if (rect.Length == 4 && x >= rect[0] && x <= rect[0] + rect[2] && y >= rect[1] && y <= rect[1] + rect[3])
                        return i;
            return -1;
        }

        /// <summary>
        /// enter_number: what the entry reads after one more digit is pressed. No more digits than
        /// the puzzle allows, and no zero in front of another digit.
        /// </summary>
        public static string AddDigit(string entry, int digit, int maxDigits)
        {
            if (digit < 0 || digit > 9) return entry;
            if (entry == "0") return digit.ToString();
            if (entry.Length >= maxDigits) return entry;
            return entry + digit;
        }

        /// <summary>enter_number: the entry without its last digit.</summary>
        public static string EraseDigit(string entry) =>
            entry.Length == 0 ? entry : entry.Substring(0, entry.Length - 1);

        /// <summary>enter_number: whether the digits entered are the puzzle's number. Nothing entered is never right.</summary>
        public static bool IsRightNumber(PuzzleDef puzzle, string entry) =>
            int.TryParse(entry, out int value) && value == puzzle.answer;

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

        /// <summary>
        /// fill_blanks: cuts a sentence at its "{0}", "{1}" marks. A brace that is not a number
        /// in braces stays as plain words.
        /// </summary>
        public static System.Collections.Generic.List<LinePiece> SplitLine(string line)
        {
            var pieces = new System.Collections.Generic.List<LinePiece>();
            int from = 0;
            for (int i = 0; i < line.Length; i++)
            {
                if (line[i] != '{') continue;
                int close = line.IndexOf('}', i + 1);
                if (close < 0) break;
                if (close == i + 1 || !int.TryParse(line.Substring(i + 1, close - i - 1), out int number) || number < 0) continue;
                if (i > from) pieces.Add(new LinePiece(line.Substring(from, i - from), -1));
                pieces.Add(new LinePiece("", number));
                from = close + 1;
                i = close;
            }
            if (from < line.Length) pieces.Add(new LinePiece(line.Substring(from), -1));
            return pieces;
        }

        /// <summary>
        /// fill_blanks: whether every blank holds its own word. filled holds, for each blank, the
        /// place in "words" of the word put in it (-1 when it is empty).
        /// </summary>
        public static bool AllFilledRight(PuzzleDef puzzle, System.Collections.Generic.IReadOnlyList<int> filled)
        {
            if (filled.Count == 0 || filled.Count != puzzle.blanks.Count) return false;
            for (int i = 0; i < filled.Count; i++)
                if (filled[i] < 0 || filled[i] >= puzzle.words.Count || puzzle.words[filled[i]] != puzzle.blanks[i]) return false;
            return true;
        }

        /// <summary>Hints come in data order and start over after the last one.</summary>
        public static string Hint(PuzzleDef puzzle, int alreadyShown)
        {
            if (puzzle.hints.Count == 0) return "";
            return puzzle.hints[alreadyShown % puzzle.hints.Count];
        }
    }
}
