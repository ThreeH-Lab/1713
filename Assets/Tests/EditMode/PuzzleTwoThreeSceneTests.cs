using System.Linq;
using Game.Core;
using Game.Puzzle;
using Game.UI;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>Puzzle 02 (a number worked out and entered), puzzle 03 (two floor plans told apart) and what the three puzzles open together.</summary>
    public class PuzzleTwoThreeSceneTests : SceneTestBase
    {
        EnterNumberBoard Pad => root.Puzzle.Board<EnterNumberBoard>();
        FindDifferencesBoard Plans => root.Puzzle.Board<FindDifferencesBoard>();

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
        public void ThePadStartsEmptyWhenAPuzzleIsOpenedAgain()
        {
            GoToCommon();
            OpenPuzzle("board");
            Enter("58");
            root.LeavePuzzle();

            OpenPuzzle("board");
            Assert.That(Pad.Entry, Is.EqualTo(""));
            Assert.That(Pad.CanConfirm, Is.False);
        }

        // The middle of one of the places where the two plans differ.
        void Find(int spot, int place = 0)
        {
            var rect = root.CurrentPuzzle.spots[spot].rects[place];
            Plans.Press(rect[0] + rect[2] / 2f, rect[1] + rect[3] / 2f);
        }

        [Test]
        public void CopierOpensPuzzle03WithTwoPlansAndFiveMarksToFill()
        {
            GoToCommon();
            OpenPuzzle("copier");
            var def = root.Data.FindPuzzle("p03");

            Assert.That(root.CurrentPuzzle, Is.SameAs(def));
            Assert.That(root.Puzzle.Number, Is.EqualTo("퍼즐 03"));
            Assert.That(root.Puzzle.Title, Is.EqualTo("두 장의 도면"));
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(def.question));
            Assert.That(root.Choices.Current.Select(c => c.Label), Is.EqualTo(new[] { UiText.Later, UiText.Hint }));

            Assert.That(Plans.FirstPicture, Is.EqualTo("p03_floor16"));
            Assert.That(Plans.SecondPicture, Is.EqualTo("p03_floor17"));
            Assert.That(Plans.PicturesAreStandIns, Is.False, "두 층의 평면도 그림 파일이 없다.");
            Assert.That(Plans.Total, Is.EqualTo(5));
            Assert.That(Plans.Found, Is.Empty);
            Assert.That(Plans.FilledMarks, Is.EqualTo(0));
            Assert.That(Plans.RingCount, Is.EqualTo(0));
        }

        [Test]
        public void TheCopierLeadInKnowsWhetherThePowerSheetWasWorkedOut()
        {
            GoToCommon();
            root.PressHotspot("copier");
            PressThroughLine();
            Assert.That(root.Dialogue.View.Body, Is.EqualTo("같은 건물의 위아래 층이다. 사수가 멈추지 말라던 17층은 어디가 다를까."));
            PressToEnd();
            root.LeavePuzzle();

            OpenPuzzle("board");
            SolveOpenPuzzle();
            root.PressHotspot("copier");
            PressThroughLine();
            Assert.That(root.Dialogue.View.Body, Is.EqualTo("전기는 방 하나만큼 남는다. 아래층과 견주면 그 방이 들어갈 자리가 보일까."));
        }

        [Test]
        public void EachDifferenceFoundIsRingedAndAnsweredWithAJolt()
        {
            GoToCommon();
            OpenPuzzle("copier");
            var def = root.CurrentPuzzle;
            int jolts = root.Impact.PlayCount;

            Find(2);
            Assert.That(Plans.Found, Is.EquivalentTo(new[] { 2 }));
            Assert.That(Plans.RingCount, Is.EqualTo(1));
            Assert.That(Plans.FilledMarks, Is.EqualTo(1));
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(UiText.DifferenceFound));
            Assert.That(root.Dialogue.View.Note, Is.EqualTo(def.question));
            Assert.That(root.Impact.PlayCount, Is.EqualTo(jolts + 1));
            Assert.That(root.Sound.LastSfx, Is.EqualTo(SoundRules.SfxFind));
            Assert.That(root.Mode, Is.EqualTo(GameMode.Puzzle));

            // The same place again is not found twice.
            Find(2);
            Assert.That(Plans.Found.Count, Is.EqualTo(1));
            Assert.That(Plans.RingCount, Is.EqualTo(1));
            Assert.That(root.Impact.PlayCount, Is.EqualTo(jolts + 1));
        }

        [Test]
        public void TheCameraThatMovedIsFoundAtEitherEndAndRingedAtBoth()
        {
            GoToCommon();
            OpenPuzzle("copier");
            Find(1, place: 1);
            Assert.That(Plans.Found, Is.EquivalentTo(new[] { 1 }));
            Assert.That(Plans.RingCount, Is.EqualTo(2), "있던 자리와 옮겨 간 자리에 둘 다 표시한다.");
            Assert.That(Plans.FilledMarks, Is.EqualTo(1), "하나로 센다.");

            Find(1, place: 0);
            Assert.That(Plans.Found.Count, Is.EqualTo(1));
        }

        [Test]
        public void APlaceWhereTheFloorsAgreeOnlyGetsANo()
        {
            GoToCommon();
            OpenPuzzle("copier");
            var def = root.CurrentPuzzle;

            // The middle of a room, and the room number, which the question rules out.
            foreach (var at in new[] { new[] { 0.23f, 0.35f }, new[] { 0.71f, 0.70f }, new[] { 0.5f, 0.05f } })
            {
                Plans.Press(at[0], at[1]);
                Assert.That(root.Dialogue.View.Body, Is.EqualTo("여기는 두 층이 같다."));
                Assert.That(root.Dialogue.View.Note, Is.EqualTo(def.question));
                Assert.That(root.Sound.LastSfx, Is.EqualTo(SoundRules.SfxWrong));
            }
            Assert.That(Plans.Found, Is.Empty);
            Assert.That(root.Mode, Is.EqualTo(GameMode.Puzzle));
        }

        [Test]
        public void FindingAllFiveGivesThePlan()
        {
            GoToCommon();
            OpenPuzzle("copier");
            foreach (int spot in new[] { 3, 1, 4, 2 }) Find(spot);
            Assert.That(root.Mode, Is.EqualTo(GameMode.Puzzle));
            Assert.That(Plans.FilledMarks, Is.EqualTo(4));

            // The end of the corridor, last.
            Find(0);
            Assert.That(root.Puzzle.IsOpen, Is.False);
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(FirstLineOf("p03_solved")));
            Assert.That(root.Sound.LastSfx, Is.EqualTo(SoundRules.SfxSolved));
            PressToEnd();
            Assert.That(root.State.HasEvidence("plan"), Is.True);
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));

            root.PressHotspot("copier");
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(FirstLineOf("common_copier_after")));
        }

        [Test]
        public void WhatWasFoundIsForgottenWhenThePuzzleIsLeft()
        {
            GoToCommon();
            OpenPuzzle("copier");
            Find(0);
            root.LeavePuzzle();

            OpenPuzzle("copier");
            Assert.That(Plans.Found, Is.Empty);
            Assert.That(Plans.RingCount, Is.EqualTo(0));
            Assert.That(Plans.FilledMarks, Is.EqualTo(0));
        }

        [Test]
        public void ThePlansDoNotReactWhileTheNotebookIsOpen()
        {
            GoToCommon();
            OpenPuzzle("copier");
            foreach (int spot in new[] { 0, 1, 2, 3 }) Find(spot);
            root.OpenNotebook();
            Plans.Press(0.5f, 0.05f);
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(UiText.DifferenceFound), "수첩이 열려 있는 동안에는 틀렸다는 말도 나오지 않는다.");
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
