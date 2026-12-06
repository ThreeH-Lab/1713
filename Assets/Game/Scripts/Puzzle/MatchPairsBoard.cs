using System;
using System.Collections.Generic;
using Game.Core;
using Game.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Puzzle
{
    /// <summary>
    /// match_pairs: a column of cards on the left and one on the right; join each left card to
    /// its right card. Press a left card, then a right card. No lines are drawn and nothing is
    /// dragged: joined cards carry the same number. "확인" hands the pairs in once all are joined.
    /// </summary>
    public sealed class MatchPairsBoard : PuzzleBoard
    {
        [SerializeField] GameObject content;
        [SerializeField] RectTransform leftColumn;
        [SerializeField] RectTransform rightColumn;
        [SerializeField] MatchCard template;
        [SerializeField] Button confirmButton;

        readonly List<MatchCard> leftCards = new List<MatchCard>();
        readonly List<MatchCard> rightCards = new List<MatchCard>();
        // For each left card, the pair its joined right card belongs to, or -1.
        readonly List<int> links = new List<int>();
        PuzzleDef puzzle;
        Action<PuzzleAnswer> onAnswer;

        public override string Type => PuzzleDef.MatchPairs;

        public IReadOnlyList<MatchCard> LeftCards => leftCards;
        /// <summary>Top to bottom, as shown.</summary>
        public IReadOnlyList<MatchCard> RightCards => rightCards;
        public IReadOnlyList<int> Links => links;
        /// <summary>The left card that is picked up, or -1.</summary>
        public int SelectedLeft { get; private set; } = -1;
        public bool CanConfirm => links.Count > 0 && !links.Contains(-1);

        public override void Show(PuzzleDef def, Action<PuzzleAnswer> answered)
        {
            Clear();
            puzzle = def;
            onAnswer = answered;
            SelectedLeft = -1;

            for (int i = 0; i < def.pairs.Count; i++)
            {
                int index = i;
                links.Add(-1);
                leftCards.Add(Make(leftColumn, "Left" + (i + 1), def.pairs[i].left, () => PressLeft(index)));
            }
            for (int place = 0; place < def.rightOrder.Count; place++)
            {
                int index = place;
                rightCards.Add(Make(rightColumn, "Right" + (place + 1), def.pairs[def.rightOrder[place]].right,
                    () => PressRight(index)));
            }
            confirmButton.onClick.RemoveAllListeners();
            confirmButton.onClick.AddListener(Confirm);
            Refresh();
            content.SetActive(true);
        }

        MatchCard Make(RectTransform column, string name, string text, Action pressed)
        {
            var card = Instantiate(template, column);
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

        /// <summary>Picks up a left card. If it was joined, the join is undone. Pressing it again puts it down.</summary>
        public void PressLeft(int index)
        {
            if (index < 0 || index >= links.Count) return;
            if (SelectedLeft == index) SelectedLeft = -1;
            else
            {
                links[index] = -1;
                SelectedLeft = index;
            }
            Refresh();
        }

        /// <summary>
        /// Joins the picked-up left card to the right card at this place (0 is the top one).
        /// With no left card picked up, a joined right card is set free instead.
        /// </summary>
        public void PressRight(int place)
        {
            if (puzzle == null || place < 0 || place >= puzzle.rightOrder.Count) return;
            int pair = puzzle.rightOrder[place];
            int holder = links.IndexOf(pair);
            if (holder >= 0) links[holder] = -1;
            if (SelectedLeft >= 0)
            {
                links[SelectedLeft] = pair;
                SelectedLeft = -1;
            }
            Refresh();
        }

        /// <summary>Hands in the pairs. Does nothing until every card is joined.</summary>
        public void Confirm()
        {
            if (puzzle == null || !CanConfirm) return;
            SelectedLeft = -1;
            Refresh();
            onAnswer?.Invoke(new PuzzleAnswer(PuzzleRules.AllMatched(links), ""));
        }

        void Refresh()
        {
            for (int i = 0; i < leftCards.Count; i++)
                leftCards[i].Show(links[i] >= 0 ? (i + 1).ToString() : "", i == SelectedLeft);
            for (int place = 0; place < rightCards.Count; place++)
            {
                int holder = links.IndexOf(puzzle.rightOrder[place]);
                rightCards[place].Show(holder >= 0 ? (holder + 1).ToString() : "", false);
            }
            confirmButton.interactable = CanConfirm;
            var image = confirmButton.GetComponent<Image>();
            if (image != null) image.color = CanConfirm ? enabledColor : disabledColor;
        }

        [SerializeField] Color enabledColor = new Color(0.890f, 0.722f, 0.400f);
        [SerializeField] Color disabledColor = new Color(0.290f, 0.337f, 0.427f);

        void Clear()
        {
            foreach (var card in leftCards)
                if (card != null) UiUtil.Kill(card.gameObject);
            foreach (var card in rightCards)
                if (card != null) UiUtil.Kill(card.gameObject);
            leftCards.Clear();
            rightCards.Clear();
            links.Clear();
            puzzle = null;
        }
    }
}
