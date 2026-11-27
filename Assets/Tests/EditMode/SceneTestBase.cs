using System.Linq;
using Game.Core;
using Game.Puzzle;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace Game.Tests
{
    /// <summary>
    /// Opens the real game scene without entering play mode and starts the chapter, so tests
    /// can press through it the way a player would.
    /// </summary>
    public abstract class SceneTestBase
    {
        const string ScenePath = "Assets/Game/Scenes/Game.unity";

        Scene scene;
        protected GameRoot root;

        [SetUp]
        public void OpenScene()
        {
            // Additive, and closed without saving, so the scene the user has open is untouched.
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            root = null;
            foreach (var go in scene.GetRootGameObjects())
            {
                root = go.GetComponentInChildren<GameRoot>(true);
                if (root != null) break;
            }
            Assert.That(root, Is.Not.Null, "Game 장면에 GameRoot가 없다.");
            root.Begin();
        }

        [TearDown]
        public void CloseScene()
        {
            if (scene.IsValid()) EditorSceneManager.CloseScene(scene, true);
        }

        /// <summary>One press finishes the line that is appearing, the next press moves on.</summary>
        protected void PressThroughLine()
        {
            var player = root.Dialogue;
            if (player.View.IsTyping)
            {
                player.Advance();
                Assert.That(player.View.IsTyping, Is.False, "글자가 나오는 중에 누르면 그 줄을 다 보여줘야 한다.");
            }
            player.Advance();
        }

        /// <summary>Presses until no dialogue is playing, following chained dialogues.</summary>
        protected void PressToEnd()
        {
            for (int guard = 0; guard < 500 && root.Dialogue.IsPlaying; guard++) PressThroughLine();
            Assert.That(root.Dialogue.IsPlaying, Is.False, "대화가 끝나지 않는다.");
        }

        /// <summary>Gives the right answer to the open puzzle and reads what follows to the end.</summary>
        protected void SolveOpenPuzzle()
        {
            AnswerOpenPuzzle();
            PressToEnd();
        }

        /// <summary>Gives the right answer to the open puzzle. The solved dialogue is left playing.</summary>
        protected void AnswerOpenPuzzle()
        {
            Assert.That(root.Mode, Is.EqualTo(GameMode.Puzzle), "열린 퍼즐이 없다.");
            var puzzle = root.CurrentPuzzle;
            if (puzzle.type == PuzzleDef.SpotRegion)
                root.Puzzle.Board<SpotRegionBoard>().Pick(puzzle.regions.FindIndex(r => r.correct));
            else
                root.Puzzle.Board<PickOneBoard>().Pick(puzzle.options.FindIndex(o => o.correct));
        }

        protected string[] HotspotIds() => root.Explore.Buttons.Select(b => b.Id).ToArray();

        protected string FirstLineOf(string dialogueId) => root.Data.FindDialogue(dialogueId).lines[0].text;
    }
}
