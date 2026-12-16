using System.Linq;
using Game.Core;
using Game.Puzzle;
using Game.UI;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>Puzzles 02 and 03, where a number is worked out and entered, and what the three puzzles open together.</summary>
    public class PuzzleTwoThreeSceneTests : SceneTestBase
    {
        EnterNumberBoard Pad => root.Puzzle.Board<EnterNumberBoard>();

        void GoToCommon()
        {
            PressToEnd();
            root.OpenMoveMenu();
            Assert.That(root.MoveTo("common"), Is.True);
        }

        void OpenPuzzle(string hotspotId)
        {
            root.PressHotspot(hotspotId);
            PressToEnd();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Puzzle), $"{hotspotId}에서 퍼즐이 열리지 않는다.");
        }

        void Enter(string digits)
        {
            while (Pad.Entry != "") Pad.Erase();
            foreach (char c in digits) Pad.PressDigit(c - '0');
        }

        [Test]
        public void BoardOpensPuzzle02WithItsTableAndANumberPad()
        {
            GoToCommon();
            OpenPuzzle("board");
            var def = root.Data.FindPuzzle("p02");

            Assert.That(root.CurrentPuzzle, Is.SameAs(def));
            Assert.That(root.Puzzle.Number, Is.EqualTo("퍼즐 02"));
            Assert.That(root.Puzzle.Title, Is.EqualTo("남는 전기"));
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(def.question));
            Assert.That(root.Choices.Current.Select(c => c.Label), Is.EqualTo(new[] { UiText.Later, UiText.Hint }));

            var table = Pad.Table;
            Assert.That(table.IsVisible, Is.True);
            Assert.That(table.ColumnCount, Is.EqualTo(4));
            Assert.That(table.Cells.Count, Is.EqualTo(4 * 7));
            Assert.That(table.Cells.Take(4), Is.EqualTo(new[] { "호실", "kWh", "호실", "kWh" }));
            Assert.That(table.Cells.Skip(4).Take(4), Is.EqualTo(new[] { "1701", "320", "1707", "380" }));
            Assert.That(table.Cells.Skip(24), Is.EqualTo(new[] { "1706", "340", "1712", "330" }));
            Assert.That(table.Footer, Is.EqualTo("17층 전체: 4,780 kWh · 그중 복도와 홀: 200 kWh"));

            Assert.That(Pad.PictureName, Is.Null);
            Assert.That(Pad.Unit, Is.EqualTo("kWh"));
            Assert.That(Pad.Entry, Is.EqualTo(""));
            Assert.That(Pad.CanConfirm, Is.False);
        }

        [Test]
        public void TheLeadInGivesSeojinAReasonToCheckTheSheet()
        {
            GoToCommon();
            root.PressHotspot("board");
            PressThroughLine();
            Assert.That(root.Dialogue.View.Body, Is.EqualTo("왜 17층만이지. 사수가 멈추지 말라던 층이다."));
        }

        [Test]
        public void TheNumberPadTakesFourDigitsAndGivesThemBack()
        {
            GoToCommon();
            OpenPuzzle("board");

            // Nothing entered: confirming does nothing at all.
            Pad.Confirm();
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(root.CurrentPuzzle.question));

            Enter("47801");
            Assert.That(Pad.Entry, Is.EqualTo("4780"), "네 자리까지만 들어간다.");
            Pad.Erase();
            Pad.Erase();
            Assert.That(Pad.Entry, Is.EqualTo("47"));
            Enter("0");
            Enter("05");
            Assert.That(Pad.Entry, Is.EqualTo("5"), "앞자리 0은 남지 않는다.");
            Assert.That(Pad.CanConfirm, Is.True);
        }

        [Test]
        public void Puzzle02WrongNumbersOnlyGetANoAndTheRightOneGivesPower()
        {
            GoToCommon();
            OpenPuzzle("board");
            var def = root.CurrentPuzzle;

            // 580 is the sum most people stop at; it gets no more of an answer than any other miss.
            foreach (string wrong in new[] { "580", "0", "4200", "38" })
            {
                Enter(wrong);
                Pad.Confirm();
                Assert.That(root.Dialogue.View.Body, Is.EqualTo("그 숫자가 아니다."));
                Assert.That(root.Dialogue.View.Note, Is.EqualTo(def.question));
                Assert.That(root.Mode, Is.EqualTo(GameMode.Puzzle));
                Assert.That(Pad.Entry, Is.EqualTo(wrong), "틀린 숫자는 고칠 수 있게 남는다.");
            }
            Assert.That(root.State.evidence, Is.Empty);

            Assert.That(root.Choices.Press(UiText.Hint), Is.True);
            Assert.That(root.Dialogue.View.Body, Is.EqualTo("힌트: " + def.hints[0]));
            Assert.That(def.hints[0], Does.Not.Contain("700").And.Not.Contain("200"), "첫 힌트는 방법을 말하지 않는다.");

            Enter("380");
            Pad.Confirm();
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(FirstLineOf("p02_solved")));
            PressToEnd();
            Assert.That(root.State.HasEvidence("power"), Is.True);
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));

            root.PressHotspot("board");
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(FirstLineOf("common_board_after")));
        }

        [Test]
        public void ThePadStartsEmptyOnTheNextPuzzle()
        {
            GoToCommon();
            OpenPuzzle("board");
            Enter("58");
            SolveOpenPuzzle();

            OpenPuzzle("copier");
            Assert.That(Pad.Entry, Is.EqualTo(""));
            Assert.That(Pad.Table.IsVisible, Is.False);
            Assert.That(Pad.PictureName, Is.EqualTo("p03_plan"));
            Assert.That(Pad.Unit, Is.EqualTo("m"));
        }

        [Test]
        public void CopierOpensPuzzle03WithThePlanAndNothingToPressOnIt()
        {
            GoToCommon();
            OpenPuzzle("copier");
            var def = root.Data.FindPuzzle("p03");

            Assert.That(root.CurrentPuzzle, Is.SameAs(def));
            Assert.That(root.Puzzle.Number, Is.EqualTo("퍼즐 03"));
            Assert.That(root.Puzzle.Title, Is.EqualTo("도면의 빈자리"));
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(def.question));
            Assert.That(Pad.PictureName, Is.EqualTo("p03_plan"));
            Assert.That(root.Puzzle.Board<SpotRegionBoard>().Buttons.Any(b => b != null && b.gameObject.activeInHierarchy), Is.False);

            Enter("123");
            Assert.That(Pad.Entry, Is.EqualTo("12"), "두 자리까지만 들어간다.");
        }

        [Test]
        public void TheCopierLeadInKnowsWhetherThePowerSheetWasWorkedOut()
        {
            GoToCommon();
            root.PressHotspot("copier");
            PressThroughLine();
            Assert.That(root.Dialogue.View.Body, Does.Contain("한번 따져 보자"));
            PressToEnd();
            root.LeavePuzzle();

            OpenPuzzle("board");
            SolveOpenPuzzle();
            root.PressHotspot("copier");
            PressThroughLine();
            Assert.That(root.Dialogue.View.Body, Is.EqualTo("전기는 방 하나만큼 남는다. 그 방이 들어갈 자리가 이 도면에 있을까."));
        }

        [Test]
        public void Puzzle03WrongWidthsCostNothingAndThreeGivesThePlan()
        {
            GoToCommon();
            OpenPuzzle("copier");
            var def = root.CurrentPuzzle;

            foreach (string wrong in new[] { "6", "42", "45" })
            {
                Enter(wrong);
                Pad.Confirm();
                Assert.That(root.Dialogue.View.Body, Is.EqualTo(def.wrong));
                Assert.That(root.Mode, Is.EqualTo(GameMode.Puzzle));
            }
            Assert.That(root.State.evidence, Is.Empty);

            Enter("3");
            Pad.Confirm();
            Assert.That(root.Puzzle.IsOpen, Is.False);
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(FirstLineOf("p03_solved")));
            PressToEnd();
            Assert.That(root.State.HasEvidence("plan"), Is.True);
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));

            root.PressHotspot("copier");
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(FirstLineOf("common_copier_after")));
        }

        [Test]
        public void ThePadDoesNotReactWhileTheNotebookIsOpen()
        {
            GoToCommon();
            OpenPuzzle("copier");
            Enter("3");
            root.OpenNotebook();
            Pad.Confirm();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Puzzle));
            Assert.That(root.Dialogue.IsPlaying, Is.False);
        }

        [Test]
        public void NotePowerAndPlanBringOneLineThenOpenTheCorridor()
        {
            PressToEnd();
            root.PressHotspot("drawer");
            PressToEnd();
            OpenPuzzle("tray");
            SolveOpenPuzzle();

            root.OpenMoveMenu();
            root.MoveTo("common");
            OpenPuzzle("board");
            SolveOpenPuzzle();

            // Two of the three clues: the corridor is still locked and nothing has been said.
            Assert.That(root.State.HasFlag(GameState.FiredFlag("all_clues")), Is.False);
            root.OpenMoveMenu();
            Assert.That(root.MoveTo("corr"), Is.False);
            root.MoveTo("common");

            // The third clue. After the solved dialogue, Seojin's line plays by itself, once.
            OpenPuzzle("copier");
            AnswerOpenPuzzle();
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(FirstLineOf("p03_solved")));
            PressThroughLine();
            PressThroughLine();
            Assert.That(root.Dialogue.IsPlaying, Is.True);
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(FirstLineOf("all_clues")));
            PressToEnd();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
            Assert.That(root.State.HasFlag(GameState.FiredFlag("all_clues")), Is.True);

            root.PressHotspot("water");
            PressToEnd();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore), "서진의 대사는 한 번만 나온다.");

            AnswerQuestion("corridor");
            PressToEnd();
            root.OpenMoveMenu();
            Assert.That(root.Choices.Current.Select(c => c.Label), Does.Contain("17층 복도"));
            Assert.That(root.MoveTo("corr"), Is.True);
            PressToEnd();
            Assert.That(root.State.location, Is.EqualTo("corr"));
        }
    }
}
