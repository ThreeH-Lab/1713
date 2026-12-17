using System;
using Game.Core;
using Game.UI;
using TMPro;
using UnityEngine;

namespace Game.Puzzle
{
    /// <summary>
    /// The puzzle frame: a board over the whole scene area with the number and title on top.
    /// Hands the content to the board that handles the puzzle's type.
    /// </summary>
    public sealed class PuzzleView : MonoBehaviour
    {
        [SerializeField] GameObject panel;
        [SerializeField] TMP_Text numberText;
        [SerializeField] TMP_Text titleText;
        [SerializeField] PuzzleBoard[] boards = new PuzzleBoard[0];

        PuzzleBoard active;

        public bool IsOpen => panel.activeSelf;
        public string Number => numberText.text;
        public string Title => titleText.text;

        /// <summary>The board of this kind, or null. Lets tests answer the way a press would.</summary>
        public T Board<T>() where T : PuzzleBoard
        {
            foreach (var board in boards)
                if (board is T typed) return typed;
            return null;
        }

        public bool CanShow(PuzzleDef puzzle)
        {
            var board = BoardFor(puzzle);
            return board != null && board.Supports(puzzle);
        }

        public void Show(PuzzleDef puzzle, Action<PuzzleAnswer> answered, Action progressed = null)
        {
            Hide();
            active = BoardFor(puzzle);
            active.Progressed = progressed;
            numberText.text = string.Format(UiText.PuzzleNumber, puzzle.number);
            titleText.text = puzzle.title;
            panel.SetActive(true);
            active.Show(puzzle, answered);
        }

        public void Hide()
        {
            if (active != null) active.Hide();
            active = null;
            panel.SetActive(false);
        }

        PuzzleBoard BoardFor(PuzzleDef puzzle)
        {
            foreach (var board in boards)
                if (board != null && board.Type == puzzle.type) return board;
            return null;
        }
    }
}
