using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;
using Game.Puzzle;
using Game.UI;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>
    /// M19: the fill_blanks puzzle and the ending card. Chapter 4's data comes later, so these
    /// tests put a small puzzle and a small ending of their own into the chapter that is open.
    /// </summary>
    public class FillBlanksSceneTests : SceneTestBase
    {
        FillBlanksBoard Board => root.Puzzle.Board<FillBlanksBoard>();

        static PuzzleDef TestPuzzle() => new PuzzleDef
        {
            id = "t_fill", number = 99, title = "시험", type = PuzzleDef.FillBlanks,
            question = "빈칸을 채운다.", wrong = "앞뒤가 맞지 않는다.",
            lines = { "두 아이는 {0}를 바꿔 달았다.", "{1}은 밖에 있었고 {2}는 안에 있었다.", "신원은 {3}로 정리했다." },
            words = { "이름표", "해원", "내 언니", "얼굴" },
            blanks = { "이름표", "해원", "내 언니", "이름표" },
            hints = { "첫째 힌트", "둘째 힌트" },
        };

        PuzzleDef def;

        [SetUp]
        public void OpenTestPuzzle()
        {
            PressToEnd();
            def = TestPuzzle();
            root.Data.puzzles.Add(def);
            root.StartPuzzle("t_fill");
            Assert.That(root.Mode, Is.EqualTo(GameMode.Puzzle));
        }

        void Put(int blank, string word)
        {
            if (Board.SelectedBlank != blank) Board.PressBlank(blank);
            Board.PressWord(def.words.IndexOf(word));
        }

        [Test]
        public void BoardShowsTheSentencesWithEmptyBlanksAndTheWords()
        {
            Assert.That(root.Puzzle.Number, Is.EqualTo("퍼즐 99"));
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(def.question));
            Assert.That(Board.Lines, Is.EqualTo(new[]
            {
                "두 아이는 ( )를 바꿔 달았다.", "( )은 밖에 있었고 ( )는 안에 있었다.", "신원은 ( )로 정리했다.",
            }));
            Assert.That(Board.Blanks.Count, Is.EqualTo(4));
            Assert.That(Board.Blanks.All(b => b.Text == ""), Is.True);
            Assert.That(Board.Words.Select(w => w.Text), Is.EqualTo(def.words));
            Assert.That(Board.SelectedBlank, Is.EqualTo(0), "첫 빈칸이 골라진 채로 시작한다.");
            Assert.That(Board.Blanks[0].IsSelected, Is.True);
            Assert.That(Board.CanConfirm, Is.False);
        }

        [Test]
        public void AWordGoesIntoTheChosenBlankAndTheNextEmptyOneIsChosen()
        {
            Board.PressWord(1);
            Assert.That(Board.Blanks[0].Text, Is.EqualTo("해원"));
            Assert.That(Board.SelectedBlank, Is.EqualTo(1));

            Board.PressBlank(3);
            Board.PressWord(0);
            Assert.That(Board.Blanks[3].Text, Is.EqualTo("이름표"));
            Assert.That(Board.SelectedBlank, Is.EqualTo(1), "채운 뒤에는 아직 빈 다음 빈칸으로 간다.");
            Assert.That(Board.Lines[2], Is.EqualTo("신원은 이름표로 정리했다."));
        }

        [Test]
        public void TheSameWordCanFillTwoBlanksAndABlankCanBeChanged()
        {
            Put(0, "이름표");
            Put(3, "이름표");
            Assert.That(Board.Blanks[0].Text, Is.EqualTo("이름표"));
            Assert.That(Board.Blanks[3].Text, Is.EqualTo("이름표"));
            Assert.That(Board.Words.Select(w => w.Text), Is.EqualTo(def.words), "낱말 카드는 쓰고 나서도 남는다.");

            Put(0, "얼굴");
            Assert.That(Board.Blanks[0].Text, Is.EqualTo("얼굴"));
        }

        [Test]
        public void AWordDoesNothingWhenNoBlankIsChosen()
        {
            Board.PressBlank(0);
            Assert.That(Board.SelectedBlank, Is.EqualTo(-1), "고른 빈칸을 다시 누르면 놓는다.");
            Board.PressWord(2);
            Assert.That(Board.Filled, Is.All.EqualTo(-1));
        }

        [Test]
        public void ConfirmWaitsUntilEveryBlankIsFilled()
        {
            Put(0, "이름표");
            Put(1, "해원");
            Put(2, "내 언니");
            Assert.That(Board.CanConfirm, Is.False);
            Board.Confirm();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Puzzle));
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(def.question), "다 채우기 전에는 확인해도 아무 일도 없다.");
        }

        [Test]
        public void WrongWordsSayWhyAndStayAsTheyWereLeft()
        {
            Put(0, "이름표");
            Put(1, "내 언니");
            Put(2, "해원");
            Put(3, "이름표");
            var before = Board.Filled.ToArray();
            Assert.That(Board.CanConfirm, Is.True);

            Board.Confirm();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Puzzle));
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(def.wrong));
            Assert.That(Board.Filled, Is.EqualTo(before), "틀려도 채운 그대로 남는다.");

            root.ShowPuzzleHint();
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(string.Format(UiText.HintLine, def.hints[0])));
        }

        [Test]
        public void RightWordsCloseThePuzzle()
        {
            SolveOpenPuzzle();
            Assert.That(root.Puzzle.IsOpen, Is.False);
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
        }

        // ---- rules ----

        [Test]
        public void ASentenceIsCutAtItsBlankMarks()
        {
            var pieces = PuzzleRules.SplitLine("{1}은 밖에 있었고 {2}는 안에 있었다.");
            Assert.That(pieces.Select(p => p.blank), Is.EqualTo(new[] { 1, -1, 2, -1 }));
            Assert.That(pieces.Where(p => p.blank < 0).Select(p => p.text), Is.EqualTo(new[] { "은 밖에 있었고 ", "는 안에 있었다." }));
            Assert.That(PuzzleRules.SplitLine("빈칸이 없는 줄").Single().text, Is.EqualTo("빈칸이 없는 줄"));
            Assert.That(PuzzleRules.SplitLine("{이름} 같은 것은 빈칸이 아니다").All(p => p.blank < 0), Is.True);
        }

        // ---- data rules ----

        static List<string> ErrorsWith(System.Action<PuzzleDef> change)
        {
            var data = ChapterLoader.LoadFolder(Path.Combine(Application.dataPath, "Game", "Data", "ch1"));
            var puzzle = TestPuzzle();
            puzzle.solved = data.dialogues[0].id;
            change(puzzle);
            data.puzzles.Add(puzzle);
            return ChapterValidator.Validate(data);
        }

        static void AssertError(System.Action<PuzzleDef> change, string part)
        {
            var errors = ErrorsWith(change);
            Assert.That(errors.Any(e => e.Contains(part)), Is.True, "나온 오류:\n" + string.Join("\n", errors));
        }

        [Test]
        public void ValidatorAcceptsTheTestPuzzle() =>
            // Nothing in chapter 1 starts this puzzle; that is the only thing wrong with it.
            Assert.That(ErrorsWith(p => { }), Is.EqualTo(new[] { "퍼즐 t_fill: 시작할 방법이 없다." }));

        [Test]
        public void ValidatorRefusesAnAnswerThatIsNotAmongTheWords() =>
            AssertError(p => p.blanks[1] = "회장", "낱말 카드에 없다");

        [Test]
        public void ValidatorRefusesBlankNumbersThatDoNotMatch() =>
            AssertError(p => p.lines[2] = "신원은 {5}로 정리했다.", "한 번씩 있어야 한다");

        [Test]
        public void ValidatorRefusesTheSameWordCardTwice() =>
            AssertError(p => p.words.Add("해원"), "두 번 있다");

        [Test]
        public void ValidatorRefusesASentenceTooLongForOneRow() =>
            AssertError(p => p.lines[0] = new string('가', ChapterValidator.MaxFillLine + 1) + "{0}", "너무 길다");
    }
}
