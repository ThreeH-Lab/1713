using System;
using System.Collections.Generic;
using Game.Core;
using Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Puzzle
{
    /// <summary>
    /// fill_blanks: a few sentences with blanks in them and a row of word cards underneath.
    /// Press a blank, then a word; the word goes into the blank. Nothing is dragged. A word can
    /// go into more than one blank. "확인" hands the sentences in once every blank holds a word.
    /// </summary>
    public sealed class FillBlanksBoard : PuzzleBoard
    {
        [SerializeField] GameObject content;
        [SerializeField] RectTransform linesColumn;
        [SerializeField] RectTransform rowTemplate;
        [SerializeField] TMP_Text textTemplate;
        [SerializeField] FillCard cardTemplate;
        [SerializeField] RectTransform wordsRow;
        [SerializeField] Button confirmButton;
        [SerializeField] Color enabledColor = new Color(0.890f, 0.722f, 0.400f);
        [SerializeField] Color disabledColor = new Color(0.290f, 0.337f, 0.427f);

        readonly List<GameObject> rows = new List<GameObject>();
        readonly List<FillCard> blanks = new List<FillCard>();
        readonly List<FillCard> words = new List<FillCard>();
        // For each blank, the place in "words" of the word put in it, or -1.
        readonly List<int> filled = new List<int>();
        PuzzleDef puzzle;
        Action<PuzzleAnswer> onAnswer;

        public override string Type => PuzzleDef.FillBlanks;

        /// <summary>The blanks, in the order of their numbers in the data.</summary>
        public IReadOnlyList<FillCard> Blanks => blanks;
        public IReadOnlyList<FillCard> Words => words;
        public IReadOnlyList<int> Filled => filled;
        /// <summary>The blank the next word goes into, or -1.</summary>
        public int SelectedBlank { get; private set; } = -1;
        public bool CanConfirm => filled.Count > 0 && !filled.Contains(-1);
        /// <summary>The sentences as they read now, a blank shown as its word or as "( )".</summary>
        public IReadOnlyList<string> Lines
        {
            get
            {
                var lines = new List<string>();
                if (puzzle == null) return lines;
                foreach (string line in puzzle.lines)
                {
                    string text = "";
                    foreach (var piece in PuzzleRules.SplitLine(line))
                        text += piece.blank < 0 ? piece.text : filled[piece.blank] >= 0 ? puzzle.words[filled[piece.blank]] : "( )";
                    lines.Add(text);
                }
                return lines;
            }
        }

        public override void Show(PuzzleDef def, Action<PuzzleAnswer> answered)
        {
            Clear();
            puzzle = def;
            onAnswer = answered;

            for (int i = 0; i < def.blanks.Count; i++)
            {
                blanks.Add(null);
                filled.Add(-1);
            }
            foreach (string line in def.lines)
            {
                var row = Instantiate(rowTemplate, linesColumn);
                row.gameObject.name = "Line" + (rows.Count + 1);
                row.gameObject.SetActive(true);
                rows.Add(row.gameObject);
                foreach (var piece in PuzzleRules.SplitLine(line))
                {
                    if (piece.blank < 0)
                    {
                        var text = Instantiate(textTemplate, row);
                        text.gameObject.name = "Text";
                        text.text = piece.text;
                        text.gameObject.SetActive(true);
                    }
                    else if (piece.blank < blanks.Count && blanks[piece.blank] == null)
                    {
                        int index = piece.blank;
                        blanks[index] = Make(row, "Blank" + (index + 1), "", () => PressBlank(index));
                    }
                }
            }
            for (int i = 0; i < def.words.Count; i++)
            {
                int index = i;
                words.Add(Make(wordsRow, "Word" + (i + 1), def.words[i], () => PressWord(index)));
            }

            // The first blank is ready, so the very first press can already be a word.
            SelectedBlank = blanks.Count > 0 ? 0 : -1;
            confirmButton.onClick.RemoveAllListeners();
            confirmButton.onClick.AddListener(Confirm);
            Refresh();
            content.SetActive(true);
        }

        FillCard Make(RectTransform parent, string name, string text, Action pressed)
        {
            var card = Instantiate(cardTemplate, parent);
            card.gameObject.name = name;
            card.gameObject.SetActive(true);
            card.Setup(text, pressed);
            return card;
        }

        public override void Hide()
        {
            content.SetActive(false);
            onAnswer = null;
        }

        /// <summary>Chooses the blank the next word goes into. Pressing it again lets it go.</summary>
        public void PressBlank(int index)
        {
            if (index < 0 || index >= filled.Count) return;
            SelectedBlank = SelectedBlank == index ? -1 : index;
            Refresh();
        }

        /// <summary>
        /// Puts this word into the chosen blank, replacing what was there, and moves on to the
        /// next blank that is still empty. Does nothing when no blank is chosen.
        /// </summary>
        public void PressWord(int index)
        {
            if (puzzle == null || index < 0 || index >= puzzle.words.Count || SelectedBlank < 0) return;
            filled[SelectedBlank] = index;
            int next = -1;
            for (int step = 1; step <= filled.Count && next < 0; step++)
            {
                int at = (SelectedBlank + step) % filled.Count;
                if (filled[at] < 0) next = at;
            }
            SelectedBlank = next;
            Refresh();
        }

        /// <summary>Hands the sentences in. Does nothing until every blank holds a word.</summary>
        public void Confirm()
        {
            if (puzzle == null || !CanConfirm) return;
            SelectedBlank = -1;
            Refresh();
            onAnswer?.Invoke(new PuzzleAnswer(PuzzleRules.AllFilledRight(puzzle, filled), ""));
        }

        void Refresh()
        {
            for (int i = 0; i < blanks.Count; i++)
                if (blanks[i] != null)
                    blanks[i].Show(filled[i] >= 0 ? puzzle.words[filled[i]] : "", i == SelectedBlank);
            confirmButton.interactable = CanConfirm;
            var image = confirmButton.GetComponent<Image>();
            if (image != null) image.color = CanConfirm ? enabledColor : disabledColor;
        }

        void Clear()
        {
            foreach (var row in rows)
                if (row != null) UiUtil.Kill(row);
            foreach (var card in words)
                if (card != null) UiUtil.Kill(card.gameObject);
            rows.Clear();
            blanks.Clear();
            words.Clear();
            filled.Clear();
            SelectedBlank = -1;
            puzzle = null;
        }
    }
}
