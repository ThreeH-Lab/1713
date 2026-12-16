using System.IO;
using System.Linq;
using Game.Core;
using Game.Puzzle;
using Game.UI;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class PuzzleSceneTests : SceneTestBase
    {
        PickOneBoard Board => root.Puzzle.Board<PickOneBoard>();

        void OpenPuzzle01()
        {
            PressToEnd();
            root.PressHotspot("tray");
            PressToEnd();
        }

        [Test]
        public void TrayOpensPuzzle01()
        {
            OpenPuzzle01();
            var def = root.Data.FindPuzzle("p01");

            Assert.That(root.Mode, Is.EqualTo(GameMode.Puzzle));
            Assert.That(root.CurrentPuzzle, Is.SameAs(def));
            Assert.That(root.Puzzle.IsOpen, Is.True);
            Assert.That(root.Puzzle.Number, Is.EqualTo("퍼즐 01"));
            Assert.That(root.Puzzle.Title, Is.EqualTo("필체 대조"));
            Assert.That(root.Explore.IsVisible, Is.False);
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(def.question));
            Assert.That(root.Choices.Current.Select(c => c.Label), Is.EqualTo(new[] { UiText.Hint }));

            // One paper to compare against, two to choose from.
            Assert.That(Board.References.Select(p => p.Caption), Is.EqualTo(new[] { "기준 · 환영식 방명록" }));
            Assert.That(Board.References[0].Pressable, Is.False);
            Assert.That(Board.OptionPapers.Select(p => p.Caption), Is.EqualTo(new[] { "지시서 「가」", "지시서 「나」" }));
            Assert.That(Board.OptionPapers.All(p => p.Pressable), Is.True);
            Assert.That(Board.OptionPapers.Select(p => p.PictureName), Is.EqualTo(new[] { "p01_a", "p01_b" }));
            if (Board.OptionPapers[1].PictureIsFinal)
            {
                // A final picture carries its own handwriting, so the game writes nothing over it.
                Assert.That(Board.OptionPapers[1].Writing, Is.Empty);
            }
            else
            {
                Assert.That(Board.OptionPapers[1].Writing, Is.EqualTo(def.options[1].text));
                // Haewon's sheet leans; the chairman's two do not.
                Assert.That(Board.OptionPapers[1].WritingSlanted, Is.True);
                Assert.That(Board.OptionPapers[0].WritingSlanted, Is.False);
                Assert.That(Board.References[0].WritingSlanted, Is.False);
            }
            Assert.That(Board.TextOptionLabels, Is.Empty);
            Assert.That(Board.Table.IsVisible, Is.False);
        }

        [Test]
        public void WrongAnswerSaysWhyAndCanBeTriedAgain()
        {
            OpenPuzzle01();
            var def = root.CurrentPuzzle;

            Board.OptionPapers[0].Press();
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(def.options[0].wrong));
            Assert.That(root.Mode, Is.EqualTo(GameMode.Puzzle));
            Assert.That(root.Puzzle.IsOpen, Is.True);
            Assert.That(root.State.evidence, Is.Empty);
            Assert.That(root.Choices.Current.Select(c => c.Label), Is.EqualTo(new[] { UiText.Hint }));

            // Nothing is lost: wrong again, then right.
            Board.OptionPapers[0].Press();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Puzzle));
            Board.OptionPapers[1].Press();
            Assert.That(root.Puzzle.IsOpen, Is.False);
            Assert.That(root.Dialogue.IsPlaying, Is.True);
        }

        [Test]
        public void RightAnswerPlaysTheSolvedDialogueAndGivesTheOrder()
        {
            OpenPuzzle01();

            Board.OptionPapers[1].Press();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Dialogue));
            Assert.That(root.Puzzle.IsOpen, Is.False);
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(FirstLineOf("p01_solved")));
            Assert.That(root.State.HasEvidence("order"), Is.False, "증거는 해설 대화가 끝난 뒤에 들어간다.");

            PressToEnd();
            Assert.That(root.State.HasEvidence("order"), Is.True);
            Assert.That(root.Notebook.CountLabel, Is.EqualTo("수첩 1"));
            Assert.That(root.Toast.Text, Does.StartWith("수첩에 적었다: 지시서 「나」\n"), "지시서와 함께 물음도 생긴다.");
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
            Assert.That(root.CurrentPuzzle, Is.Null);
            Assert.That(root.Explore.IsVisible, Is.True);

            // The tray no longer opens the puzzle.
            root.PressHotspot("tray");
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(FirstLineOf("desk_tray_after")));
            PressToEnd();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
        }

        [Test]
        public void HintIsShownInTheBoxAndCostsNothing()
        {
            OpenPuzzle01();

            Assert.That(root.Choices.Press(UiText.Hint), Is.True);
            Assert.That(root.Dialogue.View.Body, Is.EqualTo("힌트: 글의 내용 말고 서명의 끝을 본다."));
            Assert.That(root.Mode, Is.EqualTo(GameMode.Puzzle));
            Assert.That(root.State.evidence, Is.Empty);
            // Only what the intro and the desk leave behind: looking at hints sets nothing.
            Assert.That(root.State.flags, Is.EquivalentTo(new[] { QuestionRules.AskedFlag("corridor"), GameState.EnteredFlag("desk") }));

            // Pressing again still shows a hint, and the puzzle can still be solved.
            Assert.That(root.Choices.Press(UiText.Hint), Is.True);
            Assert.That(root.Dialogue.View.Body, Does.StartWith("힌트: "));
            SolveOpenPuzzle();
            Assert.That(root.State.HasEvidence("order"), Is.True);
        }

        [Test]
        public void BoardDoesNotReactWhileTheNotebookIsOpen()
        {
            OpenPuzzle01();
            string question = root.Dialogue.View.Body;

            root.OpenNotebook();
            Board.OptionPapers[1].Press();
            root.ShowPuzzleHint();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Puzzle));
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(question));

            root.CloseNotebook();
            Assert.That(root.Puzzle.IsOpen, Is.True);
            Board.OptionPapers[1].Press();
            Assert.That(root.Dialogue.IsPlaying, Is.True);
        }

        [Test]
        public void ThreePapersHavePicturesAndTheSignaturesDiffer()
        {
            OpenPuzzle01();
            var papers = Board.References.Concat(Board.OptionPapers).ToList();
            Assert.That(papers.Select(p => p.PictureName), Is.EqualTo(new[] { "p01_ref", "p01_a", "p01_b" }));
            Assert.That(papers.Any(p => p.PictureIsStandIn), Is.False, "손글씨 종이 그림 파일이 없다.");

            // The stand-in sheets the editor draws: the chairman's two end the same way, Haewon's ends
            // differently, visibly so. Final pictures have their own writing and are checked by eye.
            Assert.That(DifferentPixels("p01_ref", "p01_a"), Is.EqualTo(0));
            Assert.That(DifferentPixels("p01_a", "p01_b"), Is.GreaterThan(1000));
        }

        // Compares the stand-in pictures in Art/Placeholder.
        static int DifferentPixels(string a, string b)
        {
            var first = Load(a);
            var second = Load(b);
            Assert.That(first.Length, Is.EqualTo(second.Length), $"{a}와 {b}의 크기가 다르다.");
            int count = 0;
            for (int i = 0; i < first.Length; i++)
            {
                int difference = Mathf.Abs(first[i].r - second[i].r) + Mathf.Abs(first[i].g - second[i].g) +
                                 Mathf.Abs(first[i].b - second[i].b);
                if (difference > 120) count++;
            }
            return count;
        }

        static Color32[] Load(string imageName)
        {
            foreach (string folder in new[] { "Assets/Game/Art/Placeholder" })
            {
                string path = $"{folder}/{imageName}.png";
                if (!File.Exists(path)) continue;
                var texture = new Texture2D(2, 2);
                texture.LoadImage(File.ReadAllBytes(path));
                var pixels = texture.GetPixels32();
                Object.DestroyImmediate(texture);
                return pixels;
            }
            Assert.Fail($"{imageName}.png 파일이 없다.");
            return null;
        }
    }
}
