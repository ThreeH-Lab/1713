using System;
using System.Collections.Generic;
using Game.Core;
using Game.UI;
using UnityEngine;

namespace Game.Puzzle
{
    /// <summary>spot_region: one picture with several marked areas; press the right one.</summary>
    public sealed class SpotRegionBoard : PuzzleBoard
    {
        [SerializeField] GameObject content;
        [SerializeField] ArtSlot picture;
        [SerializeField] RectTransform layer;
        [SerializeField] RegionButton template;

        readonly List<RegionButton> buttons = new List<RegionButton>();
        readonly List<RegionDef> regions = new List<RegionDef>();
        Action<PuzzleAnswer> onAnswer;

        public override string Type => PuzzleDef.SpotRegion;

        public string PictureName => picture.CurrentName;
        public bool PictureIsStandIn => picture.IsStandIn;
        public IReadOnlyList<RegionButton> Buttons => buttons;
        public IReadOnlyList<RegionDef> Regions => regions;

        public override void Show(PuzzleDef puzzle, Action<PuzzleAnswer> answered)
        {
            Clear();
            onAnswer = answered;
            picture.Show(puzzle.image);

            for (int i = 0; i < puzzle.regions.Count; i++)
            {
                var region = puzzle.regions[i];
                int index = i;
                var button = Instantiate(template, layer);
                button.gameObject.name = region.label;
                button.gameObject.SetActive(true);
                button.Setup(region.label, region.rect, () => Pick(index));
                buttons.Add(button);
                regions.Add(region);
            }
            content.SetActive(true);
        }

        public override void Hide()
        {
            content.SetActive(false);
            onAnswer = null;
        }

        /// <summary>Presses the region at this position in the data.</summary>
        public void Pick(int index)
        {
            if (index < 0 || index >= regions.Count) return;
            var region = regions[index];
            onAnswer?.Invoke(new PuzzleAnswer(region.correct, region.wrong));
        }

        void Clear()
        {
            foreach (var button in buttons)
                if (button != null) UiUtil.Kill(button.gameObject);
            buttons.Clear();
            regions.Clear();
        }
    }
}
