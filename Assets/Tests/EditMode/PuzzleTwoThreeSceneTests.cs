using System.Linq;
using Game.Core;
using Game.Puzzle;
using Game.UI;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>Puzzle 02 (table), puzzle 03 (spot_region) and what the three puzzles open together.</summary>
    public class PuzzleTwoThreeSceneTests : SceneTestBase
    {
        PickOneBoard PickOne => root.Puzzle.Board<PickOneBoard>();
        SpotRegionBoard Spot => root.Puzzle.Board<SpotRegionBoard>();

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

        [Test]
        public void BoardOpensPuzzle02WithItsTable()
        {
            GoToCommon();
            OpenPuzzle("board");
            var def = root.Data.FindPuzzle("p02");

            Assert.That(root.CurrentPuzzle, Is.SameAs(def));
            Assert.That(root.Puzzle.Number, Is.EqualTo("퍼즐 02"));
            Assert.That(root.Puzzle.Title, Is.EqualTo("남는 전기"));
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(def.question));
            Assert.That(root.Choices.Current.Select(c => c.Label), Is.EqualTo(new[] { UiText.Hint }));

            var table = PickOne.Table;
            Assert.That(table.IsVisible, Is.True);
            Assert.That(table.ColumnCount, Is.EqualTo(4));
            Assert.That(table.Cells.Count, Is.EqualTo(4 * 7));
            Assert.That(table.Cells.Take(4), Is.EqualTo(new[] { "호실", "kWh", "호실", "kWh" }));
            Assert.That(table.Cells.Skip(4).Take(4), Is.EqualTo(new[] { "1701", "320", "1707", "380" }));
            Assert.That(table.Cells.Skip(24), Is.EqualTo(new[] { "1706", "340", "1712", "330" }));
            Assert.That(table.Footer, Is.EqualTo("17층 전체: 4,780 kWh · 그중 복도와 홀: 200 kWh"));

            Assert.That(PickOne.TextOptionLabels, Is.EqualTo(new[] { "남지 않는다", "180 kWh", "380 kWh", "580 kWh" }));
            Assert.That(PickOne.References, Is.Empty);
            Assert.That(PickOne.OptionPapers, Is.Empty);
        }

        [Test]
        public void Puzzle02WrongAnswersCostNothingAndTheRightOneGivesPower()
        {
            GoToCommon();
            OpenPuzzle("board");
            var def = root.CurrentPuzzle;

            foreach (int wrong in new[] { 0, 1, 3 })
            {
                PickOne.Pick(wrong);
                // Each wrong answer says what went wrong with that sum.
                Assert.That(root.Dialogue.View.Body, Is.EqualTo(def.options[wrong].wrong));
                Assert.That(root.Mode, Is.EqualTo(GameMode.Puzzle));
            }
            Assert.That(root.State.evidence, Is.Empty);

            Assert.That(root.Choices.Press(UiText.Hint), Is.True);
            Assert.That(root.Dialogue.View.Body, Is.EqualTo("힌트: " + def.hints[0]));

            PickOne.Pick(2);
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(FirstLineOf("p02_solved")));
            PressToEnd();
            Assert.That(root.State.HasEvidence("power"), Is.True);
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));

            root.PressHotspot("board");
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(FirstLineOf("common_board_after")));
        }

        [Test]
        public void TableIsGoneWhenAPuzzleWithoutOneOpensNext()
        {
            GoToCommon();
            OpenPuzzle("board");
            SolveOpenPuzzle();

            root.OpenMoveMenu();
            root.MoveTo("desk");
            OpenPuzzle("tray");
            Assert.That(PickOne.Table.IsVisible, Is.False);
            Assert.That(PickOne.TextOptionLabels, Is.Empty);
            Assert.That(PickOne.OptionPapers.Count, Is.EqualTo(2));
        }

        [Test]
        public void CopierOpensPuzzle03WithItsRegions()
        {
            GoToCommon();
            OpenPuzzle("copier");
            var def = root.Data.FindPuzzle("p03");

            Assert.That(root.CurrentPuzzle, Is.SameAs(def));
            Assert.That(root.Puzzle.Number, Is.EqualTo("퍼즐 03"));
            Assert.That(root.Puzzle.Title, Is.EqualTo("도면의 빈자리"));
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(def.question));
            Assert.That(root.Choices.Current.Select(c => c.Label), Is.EqualTo(new[] { UiText.Hint }));

            Assert.That(Spot.PictureName, Is.EqualTo("p03_plan"));
            Assert.That(Spot.PictureIsStandIn, Is.False, "평면도 그림 파일이 없다.");
            Assert.That(Spot.Buttons.Select(b => b.Label), Is.EqualTo(new[] { "엘리베이터 홀", "계단실", "복도", "벽" }));
        }

        [Test]
        public void Puzzle03WrongRegionsCostNothingAndTheWallGivesThePlan()
        {
            GoToCommon();
            OpenPuzzle("copier");
            var def = root.CurrentPuzzle;

            foreach (int wrong in new[] { 0, 1, 2 })
            {
                Spot.Buttons[wrong].Press();
                Assert.That(root.Dialogue.View.Body, Is.EqualTo(def.wrong));
                Assert.That(root.Mode, Is.EqualTo(GameMode.Puzzle));
            }
            Assert.That(root.State.evidence, Is.Empty);

            Assert.That(root.Choices.Press(UiText.Hint), Is.True);
            Assert.That(root.Dialogue.View.Body, Is.EqualTo("힌트: " + def.hints[0]));

            Spot.Buttons[3].Press();
            Assert.That(root.Puzzle.IsOpen, Is.False);
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(FirstLineOf("p03_solved")));
            PressToEnd();
            Assert.That(root.State.HasEvidence("plan"), Is.True);
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));

            root.PressHotspot("copier");
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(FirstLineOf("common_copier_after")));
        }

        [Test]
        public void RegionsDoNotReactWhileTheNotebookIsOpen()
        {
            GoToCommon();
            OpenPuzzle("copier");
            root.OpenNotebook();
            Spot.Buttons[3].Press();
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
