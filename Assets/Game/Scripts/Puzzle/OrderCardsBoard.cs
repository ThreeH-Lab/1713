using System;
using System.Collections.Generic;
using Game.Core;
using Game.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Puzzle
{
    /// <summary>
    /// order_cards: a row of cards to put in the order things happened. Pressing a card picks it up,
    /// pressing another swaps the two. Nothing is dragged. "확인" hands the row in; a wrong row
    /// stays as the player left it.
    /// </summary>
    public sealed class OrderCardsBoard : PuzzleBoard
    {
        [SerializeField] GameObject content;
        [SerializeField] RectTransform row;
        [SerializeField] OrderCard template;
        [SerializeField] Button confirmButton;

        readonly List<OrderCard> slots = new List<OrderCard>();
        readonly List<int> arrangement = new List<int>();
        PuzzleDef puzzle;
        Action<PuzzleAnswer> onAnswer;

        public override string Type => PuzzleDef.OrderCards;

        /// <summary>Left to right, each card's position in the data.</summary>
        public IReadOnlyList<int> Arrangement => arrangement;
        public IReadOnlyList<OrderCard> Slots => slots;
        /// <summary>The place whose card is picked up, or -1.</summary>
        public int Selected { get; private set; } = -1;

        public override void Show(PuzzleDef def, Action<PuzzleAnswer> answered)
        {
            Clear();
            puzzle = def;
            onAnswer = answered;
            arrangement.AddRange(def.start);
            Selected = -1;

            for (int i = 0; i < arrangement.Count; i++)
            {
                int place = i;
                var slot = Instantiate(template, row);
                slot.gameObject.name = "Place" + (i + 1);
                slot.gameObject.SetActive(true);
                slot.Setup(i + 1, () => Press(place));
                slots.Add(slot);
            }
            confirmButton.onClick.RemoveAllListeners();
            confirmButton.onClick.AddListener(Confirm);
            Refresh();
            content.SetActive(true);
        }

        public override void Hide()
        {
            content.SetActive(false);
            onAnswer = null;
        }

        /// <summary>Presses the card lying at this place (0 is the leftmost).</summary>
        public void Press(int place)
        {
            if (place < 0 || place >= arrangement.Count) return;
            if (Selected < 0) Selected = place;
            else if (Selected == place) Selected = -1;
            else
            {
                (arrangement[Selected], arrangement[place]) = (arrangement[place], arrangement[Selected]);
                Selected = -1;
            }
            Refresh();
        }

        /// <summary>Hands in the row as it lies.</summary>
        public void Confirm()
        {
            if (puzzle == null) return;
            Selected = -1;
            Refresh();
            onAnswer?.Invoke(new PuzzleAnswer(PuzzleRules.IsInOrder(arrangement), ""));
        }

        void Refresh()
        {
            for (int i = 0; i < slots.Count; i++)
            {
                var card = puzzle.cards[arrangement[i]];
                slots[i].Show(card.title, card.note, i == Selected);
            }
        }

        void Clear()
        {
            foreach (var slot in slots)
                if (slot != null) UiUtil.Kill(slot.gameObject);
            slots.Clear();
            arrangement.Clear();
            puzzle = null;
        }
    }
}
