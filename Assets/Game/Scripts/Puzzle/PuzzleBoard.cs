using System;
using Game.Core;
using UnityEngine;

namespace Game.Puzzle
{
    /// <summary>
    /// One kind of puzzle (pick_one, spot_region, ...). The frame around it, the question, the
    /// hint and what happens after an answer are shared; a kind only shows its content and
    /// reports what the player chose.
    /// </summary>
    public abstract class PuzzleBoard : MonoBehaviour
    {
        /// <summary>The "type" value in puzzles.json this board handles.</summary>
        public abstract string Type { get; }

        /// <summary>False when the puzzle needs something this board cannot show yet.</summary>
        public virtual bool Supports(PuzzleDef puzzle) => true;

        public abstract void Show(PuzzleDef puzzle, Action<PuzzleAnswer> answered);

        public abstract void Hide();
    }
}
