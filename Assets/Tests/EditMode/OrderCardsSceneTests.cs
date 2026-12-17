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
    /// M12: the order_cards puzzle. Cards are swapped by pressing two of them, a wrong row costs
    /// nothing and stays as it was left, hints help, and the right row gives the evidence.
    /// </summary>
    public class OrderCardsSceneTests : SceneTestBase
    {
        OrderCardsBoard Board => root.Puzzle.Board<OrderCardsBoard>();
        PuzzleDef Def => root.Data.FindPuzzle("p04");

        // Puzzle 04 lives in chapter 2: close chapter 1, go on, and open the tray on the desk.
        void OpenPuzzle04()
        {
            PressToEnd();
            root.EndChapter();
            LeaveClosing();
            PressToEnd();
            Assert.That(root.Data.chapter.id, Is.EqualTo("ch2"));
            root.PressHotspot("tray");
            PressToEnd();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Puzzle));
        }

        [Test]
        public void TrayOpensPuzzle04WithTheCardsShuffled()
        {
            OpenPuzzle04();
            Assert.That(root.Puzzle.Number, Is.EqualTo("퍼즐 04"));
            Assert.That(root.Puzzle.Title, Is.EqualTo("비행기 안의 지시서"));
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(Def.question));
            Assert.That(root.Choices.Current.Select(c => c.Label), Is.EqualTo(new[] { UiText.Later, UiText.Hint }));

            Assert.That(Board.Slots.Count, Is.EqualTo(5));
            Assert.That(Board.Arrangement, Is.EqualTo(Def.start));
            Assert.That(PuzzleRules.IsInOrder(Board.Arrangement), Is.False, "처음부터 정답이면 안 된다.");
            Assert.That(Board.Slots.Select(s => s.Position), Is.EqualTo(new[] { "1", "2", "3", "4", "5" }));
            Assert.That(Board.Slots[0].Title, Is.EqualTo(Def.cards[Def.start[0]].title));
            Assert.That(Board.Slots[0].Note, Is.EqualTo(Def.cards[Def.start[0]].note));
            Assert.That(Board.Slots.Any(s => s.IsSelected), Is.False);
        }

        [Test]
        public void PressingTwoCardsSwapsThem()
        {
            OpenPuzzle04();
            var before = Board.Arrangement.ToArray();

            Board.Press(0);
            Assert.That(Board.Selected, Is.EqualTo(0));
            Assert.That(Board.Slots[0].IsSelected, Is.True);
            Assert.That(Board.Arrangement, Is.EqualTo(before), "한 장만 눌러서는 바뀌지 않는다.");

            Board.Press(3);
            Assert.That(Board.Selected, Is.EqualTo(-1));
            Assert.That(Board.Slots.Any(s => s.IsSelected), Is.False);
            Assert.That(Board.Arrangement[0], Is.EqualTo(before[3]));
            Assert.That(Board.Arrangement[3], Is.EqualTo(before[0]));
            Assert.That(Board.Slots[0].Title, Is.EqualTo(Def.cards[before[3]].title));
            // The place numbers stay where they are; only the cards move.
            Assert.That(Board.Slots[0].Position, Is.EqualTo("1"));
        }

        [Test]
        public void PressingTheSameCardAgainPutsItDown()
        {
            OpenPuzzle04();
            var before = Board.Arrangement.ToArray();
            Board.Press(2);
            Board.Press(2);
            Assert.That(Board.Selected, Is.EqualTo(-1));
            Assert.That(Board.Arrangement, Is.EqualTo(before));
        }

        [Test]
        public void WrongRowSaysWhyAndStaysAsItWasLeft()
        {
            OpenPuzzle04();
            Board.Press(0);
            Board.Press(1);
            var left = Board.Arrangement.ToArray();

            Board.Confirm();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Puzzle), "틀려도 퍼즐은 닫히지 않는다.");
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(Def.wrong));
            Assert.That(Board.Arrangement, Is.EqualTo(left), "틀려도 놓은 그대로 남는다.");
            Assert.That(root.State.HasEvidence("flight"), Is.False);
        }

        [Test]
        public void TheNumbersAsWrittenAreNotTheAnswer()
        {
            // Read as Korean time, the landing (15:10 local) and the car an hour before it both come
            // before the delivery at 16:00. That is the trap; it must be wrong.
            OpenPuzzle04();
            Assert.That(Def.cards[4].note, Does.Contain("15:10"));
            Assert.That(Def.cards[2].note, Does.Contain("2시간 40분"));
            var trap = new[] { 0, 1, 3, 4, 2 };
            for (int place = 0; place < trap.Length; place++)
            {
                int at = Board.Arrangement.ToList().IndexOf(trap[place]);
                if (at == place) continue;
                Board.Press(at);
                Board.Press(place);
            }
            Assert.That(Board.Arrangement, Is.EqualTo(trap));
            Board.Confirm();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Puzzle));
        }

        [Test]
        public void HintsComeInTurn()
        {
            OpenPuzzle04();
            root.ShowPuzzleHint();
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(string.Format(UiText.HintLine, Def.hints[0])));
            root.ShowPuzzleHint();
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(string.Format(UiText.HintLine, Def.hints[1])));
        }

        [Test]
        public void RightRowGivesTheEvidence()
        {
            OpenPuzzle04();
            SolveOpenPuzzle();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
            Assert.That(root.Puzzle.IsOpen, Is.False);
            Assert.That(root.State.HasEvidence("flight"), Is.True);

            // The tray now only remarks on what was found.
            root.PressHotspot("tray");
            PressToEnd();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
        }

        // ---- data rules ----

        static ChapterFiles Ch2Files() =>
            ChapterLoader.ReadFolder(Path.Combine(Application.dataPath, "Game", "Data", "ch2"));

        static void AssertError(ChapterFiles files, string part)
        {
            var errors = ChapterValidator.Validate(ChapterLoader.Parse(files));
            Assert.That(errors.Any(e => e.Contains(part)), Is.True, "나온 오류:\n" + string.Join("\n", errors));
        }

        [Test]
        public void ValidatorRefusesAStartThatIsAlreadyRight()
        {
            var f = Ch2Files();
            Assert.That(f.puzzles, Does.Contain("\"start\": [4, 2, 0, 3, 1]"));
            f.puzzles = f.puzzles.Replace("\"start\": [4, 2, 0, 3, 1]", "\"start\": [0, 1, 2, 3, 4]");
            AssertError(f, "start가 이미 정답 순서다");
        }

        [Test]
        public void ValidatorRefusesAStartThatMissesACard()
        {
            var f = Ch2Files();
            f.puzzles = f.puzzles.Replace("\"start\": [4, 2, 0, 3, 1]", "\"start\": [4, 2, 0, 3, 3]");
            AssertError(f, "한 번씩 있어야 한다");
        }
    }
}
