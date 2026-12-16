using System;
using System.Collections.Generic;
using Game.Core;
using Game.UI;
using UnityEngine;

namespace Game.Puzzle
{
    /// <summary>
    /// pick_part: sheets of paper side by side, each divided into parts; press the one part that
    /// shows what the question asks for. Reference papers sit beside them and cannot be pressed.
    /// </summary>
    public sealed class PickPartBoard : PuzzleBoard
    {
        [SerializeField] GameObject content;
        [SerializeField] RectTransform paperRow;
        [SerializeField] PaperCard paperTemplate;
        [SerializeField] RegionButton partTemplate;

        readonly List<PaperCard> references = new List<PaperCard>();
        readonly List<PaperCard> papers = new List<PaperCard>();
        readonly List<RegionButton> parts = new List<RegionButton>();
        readonly List<RegionDef> partDefs = new List<RegionDef>();
        readonly List<GameObject> spawned = new List<GameObject>();
        PuzzleDef puzzle;
        Action<PuzzleAnswer> onAnswer;

        public override string Type => PuzzleDef.PickPart;

        public IReadOnlyList<PaperCard> References => references;
        /// <summary>The sheets whose parts can be pressed.</summary>
        public IReadOnlyList<PaperCard> Papers => papers;
        /// <summary>Every part, sheet by sheet in data order.</summary>
        public IReadOnlyList<RegionButton> Parts => parts;

        public override void Show(PuzzleDef def, Action<PuzzleAnswer> answered)
        {
            Clear();
            puzzle = def;
            onAnswer = answered;

            foreach (var sheet in def.reference)
            {
                var card = Spawn(sheet.label);
                card.Setup(sheet.label, sheet.image, sheet.text, sheet.slant, null);
                references.Add(card);
            }
            for (int s = 0; s < def.papers.Count; s++)
            {
                var sheet = def.papers[s];
                var card = Spawn(sheet.label);
                card.Setup(sheet.label, sheet.image, sheet.text, sheet.slant, null, asOption: true);
                papers.Add(card);
                for (int p = 0; p < sheet.parts.Count; p++)
                {
                    int sheetIndex = s, partIndex = p;
                    var button = Instantiate(partTemplate, card.PictureArea);
                    button.gameObject.name = "part" + p;
                    button.gameObject.SetActive(true);
                    button.Setup(sheet.parts[p].label, sheet.parts[p].rect, () => PickPart(sheetIndex, partIndex));
                    parts.Add(button);
                    partDefs.Add(sheet.parts[p]);
                }
            }
            content.SetActive(true);
        }

        public override void Hide()
        {
            content.SetActive(false);
            onAnswer = null;
        }

        /// <summary>Presses a part: which sheet, and which of its parts, both as in the data.</summary>
        public void PickPart(int sheet, int part)
        {
            if (puzzle == null || sheet < 0 || sheet >= puzzle.papers.Count) return;
            var list = puzzle.papers[sheet].parts;
            if (part < 0 || part >= list.Count) return;
            onAnswer?.Invoke(new PuzzleAnswer(list[part].correct, list[part].wrong));
        }

        PaperCard Spawn(string name)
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
            papers.Clear();
            parts.Clear();
            partDefs.Clear();
        }
    }
}
