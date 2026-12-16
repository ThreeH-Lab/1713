using System;
using Game.Core;
using Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Puzzle
{
    /// <summary>
    /// enter_number: the player works a number out and enters it on a pad. A table or a picture
    /// to work from sits beside the pad. There is nothing to pick from, so nothing to guess at.
    /// </summary>
    public sealed class EnterNumberBoard : PuzzleBoard
    {
        [SerializeField] GameObject content;
        [SerializeField] TableView table;
        [SerializeField] GameObject pictureFrame;
        [SerializeField] ArtSlot picture;
        [SerializeField] TMP_Text entryText;
        [SerializeField] TMP_Text unitText;
        [SerializeField] Button confirmButton;
        [SerializeField] CanvasGroup confirmGroup;
        [SerializeField] float disabledAlpha = 0.4f;

        PuzzleDef puzzle;
        Action<PuzzleAnswer> onAnswer;

        public override string Type => PuzzleDef.EnterNumber;

        /// <summary>The digits entered so far. Empty when nothing has been entered.</summary>
        public string Entry { get; private set; } = "";
        public string Unit => unitText.text;
        public bool CanConfirm => Entry != "";
        public TableView Table => table;
        /// <summary>The picture shown beside the pad, or null when there is none.</summary>
        public string PictureName => pictureFrame.activeSelf ? picture.CurrentName : null;

        public override void Show(PuzzleDef def, Action<PuzzleAnswer> answered)
        {
            puzzle = def;
            onAnswer = answered;
            Entry = "";

            if (def.table != null) table.Show(def.table);
            else table.Hide();
            pictureFrame.SetActive(def.table == null && def.image != "");
            if (pictureFrame.activeSelf) picture.Show(def.image);
            unitText.text = def.unit;
            Refresh();
            content.SetActive(true);
        }

        public override void Hide()
        {
            content.SetActive(false);
            onAnswer = null;
        }

        /// <summary>A digit key on the pad.</summary>
        public void PressDigit(int digit)
        {
            if (puzzle == null) return;
            Entry = PuzzleRules.AddDigit(Entry, digit, puzzle.digits);
            Refresh();
        }

        /// <summary>"지움": takes back the last digit.</summary>
        public void Erase()
        {
            Entry = PuzzleRules.EraseDigit(Entry);
            Refresh();
        }

        /// <summary>"확인": hands the number in. A wrong one stays on the pad to be changed.</summary>
        public void Confirm()
        {
            if (puzzle == null || !CanConfirm) return;
            onAnswer?.Invoke(new PuzzleAnswer(PuzzleRules.IsRightNumber(puzzle, Entry), ""));
        }

        void Refresh()
        {
            entryText.text = Entry;
            confirmButton.interactable = CanConfirm;
            confirmGroup.alpha = CanConfirm ? 1f : disabledAlpha;
        }
    }
}
