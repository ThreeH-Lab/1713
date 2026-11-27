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
    /// pick_one: choose one option out of several. An option with an image is a sheet of paper,
    /// one without is a button with words. Reference papers sit beside them and cannot be pressed.
    /// A puzzle may also show a table to read the answer from.
    /// </summary>
    public sealed class PickOneBoard : PuzzleBoard
    {
        [SerializeField] GameObject content;
        [SerializeField] TableView table;
        [SerializeField] RectTransform paperRow;
        [SerializeField] PaperCard paperTemplate;
        [SerializeField] RectTransform textRow;
        [SerializeField] Button textTemplate;

        readonly List<PaperCard> references = new List<PaperCard>();
        readonly List<PaperCard> optionPapers = new List<PaperCard>();
        readonly List<OptionDef> options = new List<OptionDef>();
        readonly List<string> textOptionLabels = new List<string>();
        readonly List<GameObject> spawned = new List<GameObject>();
        Action<PuzzleAnswer> onAnswer;

        public override string Type => PuzzleDef.PickOne;

        public TableView Table => table;
        public IReadOnlyList<PaperCard> References => references;
        /// <summary>Options shown as papers. Options without an image are buttons in the text row.</summary>
        public IReadOnlyList<PaperCard> OptionPapers => optionPapers;
        /// <summary>Labels of the options shown as word buttons, in order.</summary>
        public IReadOnlyList<string> TextOptionLabels => textOptionLabels;
        public IReadOnlyList<OptionDef> Options => options;

        public override void Show(PuzzleDef puzzle, Action<PuzzleAnswer> answered)
        {
            Clear();
            onAnswer = answered;

            if (puzzle.table != null) table.Show(puzzle.table);
            else table.Hide();

            foreach (var paper in puzzle.reference)
            {
                var card = SpawnPaper(paper.label);
                card.Setup(paper.label, paper.image, paper.text, paper.slant, null);
                references.Add(card);
            }

            bool anyText = false;
            for (int i = 0; i < puzzle.options.Count; i++)
            {
                var option = puzzle.options[i];
                int index = i;
                options.Add(option);
                if (option.image != "")
                {
                    var card = SpawnPaper(option.label);
                    card.Setup(option.label, option.image, option.text, option.slant, () => Pick(index));
                    optionPapers.Add(card);
                }
                else
                {
                    var button = Instantiate(textTemplate, textRow);
                    button.gameObject.name = option.label;
                    button.gameObject.SetActive(true);
                    button.GetComponentInChildren<TMP_Text>(true).text = option.label;
                    button.onClick.AddListener(() => Pick(index));
                    spawned.Add(button.gameObject);
                    textOptionLabels.Add(option.label);
                    anyText = true;
                }
            }

            paperRow.gameObject.SetActive(references.Count + optionPapers.Count > 0);
            textRow.gameObject.SetActive(anyText);
            content.SetActive(true);
        }

        public override void Hide()
        {
            content.SetActive(false);
            onAnswer = null;
        }

        /// <summary>Chooses the option at this position in the data.</summary>
        public void Pick(int index)
        {
            if (index < 0 || index >= options.Count) return;
            var option = options[index];
            onAnswer?.Invoke(new PuzzleAnswer(option.correct, option.wrong));
        }

        PaperCard SpawnPaper(string name)
        {
            var card = Instantiate(paperTemplate, paperRow);
            card.gameObject.name = name;
            card.gameObject.SetActive(true);
            spawned.Add(card.gameObject);
            return card;
        }

        void Clear()
        {
            foreach (var go in spawned) UiUtil.Kill(go);
            spawned.Clear();
            references.Clear();
            optionPapers.Clear();
            options.Clear();
            textOptionLabels.Clear();
        }
    }
}
