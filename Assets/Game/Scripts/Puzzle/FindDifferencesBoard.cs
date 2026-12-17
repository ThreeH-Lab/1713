using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.Puzzle
{
    /// <summary>
    /// find_differences: two pictures side by side. The player presses, on the second, every
    /// place where it differs from the first. Each one found is ringed in red pen and stays
    /// ringed; a row of marks fills in as they are found. The puzzle is solved when all are.
    /// </summary>
    public sealed class FindDifferencesBoard : PuzzleBoard
    {
        [SerializeField] GameObject content;
        [SerializeField] ArtSlot first;
        [SerializeField] ArtSlot second;
        /// <summary>Lies over the second picture: the rings are drawn in it.</summary>
        [SerializeField] RectTransform layer;
        [SerializeField] GameObject ringTemplate;
        [SerializeField] RectTransform tally;
        [SerializeField] Image tallyTemplate;
        [SerializeField] Color foundColor = new Color(0.898f, 0.325f, 0.294f);
        [SerializeField] Color openColor = new Color(0.204f, 0.255f, 0.345f);
        /// <summary>How much wider than the place itself a ring is drawn, in the layer's units.</summary>
        [SerializeField] float ringMargin = 6f;

        readonly List<GameObject> rings = new List<GameObject>();
        readonly List<Image> marks = new List<Image>();
        readonly HashSet<int> found = new HashSet<int>();
        PuzzleDef puzzle;
        Action<PuzzleAnswer> onAnswer;

        public override string Type => PuzzleDef.FindDifferences;

        public string FirstPicture => first.CurrentName;
        public string SecondPicture => second.CurrentName;
        public bool PicturesAreStandIns => first.IsStandIn || second.IsStandIn;
        /// <summary>How many differences there are to find.</summary>
        public int Total => puzzle != null ? puzzle.spots.Count : 0;
        /// <summary>The differences found so far, by their place in the data.</summary>
        public IReadOnlyCollection<int> Found => found;
        /// <summary>Rings drawn on the picture: one for each place of each difference found.</summary>
        public int RingCount => rings.Count;
        /// <summary>The marks above the pictures that have been filled in.</summary>
        public int FilledMarks => marks.Count(m => m.color == foundColor);

        public override void Show(PuzzleDef def, Action<PuzzleAnswer> answered)
        {
            Clear();
            puzzle = def;
            onAnswer = answered;
            first.Show(def.reference.Count > 0 ? def.reference[0].image : "");
            second.Show(def.image);
            for (int i = 0; i < def.spots.Count; i++)
            {
                var mark = Instantiate(tallyTemplate, tally);
                mark.gameObject.name = "mark" + i;
                mark.gameObject.SetActive(true);
                mark.color = openColor;
                marks.Add(mark);
            }
            content.SetActive(true);
        }

        public override void Hide()
        {
            content.SetActive(false);
            onAnswer = null;
        }

        /// <summary>
        /// A press on the second picture. x runs from its left edge and y from its top, 0 to 1.
        /// On a difference not yet found it is ringed. Anywhere else is a miss; nothing is lost.
        /// </summary>
        public void Press(float x, float y)
        {
            if (puzzle == null || onAnswer == null) return;
            int spot = PuzzleRules.SpotAt(puzzle, x, y);
            if (spot < 0)
            {
                onAnswer.Invoke(new PuzzleAnswer(false, ""));
                return;
            }
            if (!found.Add(spot)) return;

            foreach (var rect in puzzle.spots[spot].rects) DrawRing(rect);
            marks[found.Count - 1].color = foundColor;
            if (found.Count == puzzle.spots.Count) onAnswer.Invoke(new PuzzleAnswer(true, ""));
            else Progressed?.Invoke();
        }

        void DrawRing(float[] rect)
        {
            var ring = Instantiate(ringTemplate, layer);
            ring.name = "ring";
            ring.SetActive(true);
            var rt = (RectTransform)ring.transform;
            rt.anchorMin = new Vector2(rect[0], 1f - (rect[1] + rect[3]));
            rt.anchorMax = new Vector2(rect[0] + rect[2], 1f - rect[1]);
            rt.offsetMin = new Vector2(-ringMargin, -ringMargin);
            rt.offsetMax = new Vector2(ringMargin, ringMargin);
            rings.Add(ring);
        }

        void Clear()
        {
            foreach (var ring in rings) UiUtil.Kill(ring);
            rings.Clear();
            foreach (var mark in marks)
                if (mark != null) UiUtil.Kill(mark.gameObject);
            marks.Clear();
            found.Clear();
        }
    }
}
