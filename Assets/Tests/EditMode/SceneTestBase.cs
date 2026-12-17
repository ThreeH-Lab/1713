using System.IO;
using System.Linq;
using Game.Core;
using Game.Puzzle;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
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

        /// <summary>The tests' own save file, never the player's.</summary>
        protected static string TestSavePath => Path.Combine(Application.temporaryCachePath, "test_save.json");

        [SetUp]
        public void OpenScene()
        {
            new SaveStore(TestSavePath).Delete();
            root = OpenGameScene();
            root.Begin();
        }

        /// <summary>Opens the game scene and returns its GameRoot, saving to the test file. Does not start.</summary>
        protected GameRoot OpenGameScene()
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
            root.Saves = new SaveStore(TestSavePath);
            return root;
        }

        /// <summary>Closes the scene as if the game were quit, and opens it again on the title screen.</summary>
        protected void RestartGame()
        {
            CloseScene();
            root = OpenGameScene();
            root.ShowTitle();
        }

        [TearDown]
        public void CloseScene()
        {
            if (scene.IsValid()) EditorSceneManager.CloseScene(scene, true);
        }

        [OneTimeTearDown]
        public void RemoveTestSave() => new SaveStore(TestSavePath).Delete();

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

        /// <summary>
        /// Presses until nothing is being read: dialogue lines, chained dialogues, and chats.
        /// A chat's choice takes its first answer; a test about the choice answers it itself.
        /// </summary>
        protected void PressToEnd()
        {
            for (int guard = 0; guard < 500 && (root.Dialogue.IsPlaying || root.Mode == GameMode.Chat); guard++)
            {
                if (root.Dialogue.IsPlaying) PressThroughLine();
                else if (root.ChatChoosing) root.ChooseChatOption(0);
                else root.AdvanceChat();
            }
            Assert.That(root.Dialogue.IsPlaying, Is.False, "대화가 끝나지 않는다.");
            Assert.That(root.Mode, Is.Not.EqualTo(GameMode.Chat), "채팅이 끝나지 않는다.");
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
            if (puzzle.type == PuzzleDef.FindDifferences)
            {
                var differences = root.Puzzle.Board<FindDifferencesBoard>();
                foreach (var spot in puzzle.spots)
                    differences.Press(spot.rects[0][0] + spot.rects[0][2] / 2f, spot.rects[0][1] + spot.rects[0][3] / 2f);
            }
            else if (puzzle.type == PuzzleDef.EnterNumber)
            {
                var number = root.Puzzle.Board<EnterNumberBoard>();
                while (number.Entry != "") number.Erase();
                foreach (char c in puzzle.answer.ToString()) number.PressDigit(c - '0');
                number.Confirm();
            }
            else if (puzzle.type == PuzzleDef.PickPart)
            {
                int sheet = puzzle.papers.FindIndex(p => p.parts.Exists(x => x.correct));
                root.Puzzle.Board<PickPartBoard>().PickPart(sheet, puzzle.papers[sheet].parts.FindIndex(x => x.correct));
            }
            else if (puzzle.type == PuzzleDef.FillBlanks)
            {
                var fill = root.Puzzle.Board<FillBlanksBoard>();
                for (int blank = 0; blank < puzzle.blanks.Count; blank++)
                {
                    if (fill.SelectedBlank != blank) fill.PressBlank(blank);
                    fill.PressWord(puzzle.words.IndexOf(puzzle.blanks[blank]));
                }
                fill.Confirm();
            }
            else if (puzzle.type == PuzzleDef.MatchPairs)
            {
                var match = root.Puzzle.Board<MatchPairsBoard>();
                for (int left = 0; left < puzzle.pairs.Count; left++)
                {
                    match.PressLeft(left);
                    match.PressRight(puzzle.rightOrder.IndexOf(left));
                }
                match.Confirm();
            }
            else if (puzzle.type == PuzzleDef.OrderCards)
            {
                var board = root.Puzzle.Board<OrderCardsBoard>();
                for (int place = 0; place < board.Arrangement.Count; place++)
                {
                    int at = board.Arrangement.ToList().IndexOf(place);
                    if (at == place) continue;
                    board.Press(at);
                    board.Press(place);
                }
                board.Confirm();
            }
            else if (puzzle.type == PuzzleDef.SpotRegion)
                root.Puzzle.Board<SpotRegionBoard>().Pick(puzzle.regions.FindIndex(r => r.correct));
            else
                root.Puzzle.Board<PickOneBoard>().Pick(puzzle.options.FindIndex(o => o.correct));
        }

        /// <summary>
        /// Opens the question in the notebook, puts the right evidence in and answers. The scene
        /// that follows is left playing.
        /// </summary>
        protected void AnswerQuestion(string id)
        {
            root.OpenNotebook();
            root.ShowNotebookQuestions();
            root.OpenQuestion(id);
            Assert.That(root.CurrentQuestion, Is.Not.Null, $"물음 {id}을 열 수 없다.");
            foreach (string evidence in root.CurrentQuestion.answer) root.PlaceEvidence(evidence);
            Assert.That(root.CanAnswer, Is.True, $"물음 {id}에 꽂을 증거가 모자라다.");
            root.AnswerQuestion();
            Assert.That(root.State.HasFlag(QuestionRules.AnsweredFlag(id)), Is.True);
        }

        /// <summary>The closing screen's button, pressed until the screen is left: past the card about the next chapter too.</summary>
        protected void LeaveClosing()
        {
            root.LeaveEnding();
            if (root.ShowingPreview) root.LeaveEnding();
        }

        protected string[] HotspotIds() => root.Explore.Buttons.Select(b => b.Id).ToArray();

        protected string FirstLineOf(string dialogueId) => root.Data.FindDialogue(dialogueId).lines[0].text;
    }
}
