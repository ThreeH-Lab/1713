using System.Linq;
using Game.Core;
using Game.UI;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>
    /// Chapter 1 from the title screen to the closing screen, pressed through the way a player
    /// would, in more than one order.
    /// </summary>
    public class ChapterFlowSceneTests : SceneTestBase
    {
        // ---- steps a player takes ----

        void Go(string locationId)
        {
            if (root.State.location == locationId && root.Mode == GameMode.Explore) return;
            root.OpenMoveMenu();
            Assert.That(root.MoveTo(locationId), Is.True, $"{locationId}(으)로 갈 수 없다.");
            PressToEnd();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
        }

        void Read(string locationId, string hotspotId)
        {
            Go(locationId);
            root.PressHotspot(hotspotId);
            Assert.That(root.Dialogue.IsPlaying, Is.True, $"{locationId}.{hotspotId}를 눌러도 대화가 나오지 않는다.");
            PressToEnd();
        }

        void Solve(string locationId, string hotspotId)
        {
            Read(locationId, hotspotId);
            Assert.That(root.Mode, Is.EqualTo(GameMode.Puzzle), $"{locationId}.{hotspotId}에서 퍼즐이 열리지 않는다.");
            SolveOpenPuzzle();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
        }

        void ConfrontSenior()
        {
            Read("common", "senior");
            Assert.That(root.Mode, Is.EqualTo(GameMode.Confront));
            root.NextStatement();
            root.OpenNotebook();
            root.Notebook.Cards.First(c => c.Id == "order").Present();
            root.Mark.Complete();
            PressToEnd();
            Assert.That(root.State.HasEvidence("talk"), Is.True);
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
        }

        void WalkCorridorToTheEnd()
        {
            // The corridor opens once the three clues are put together in the notebook.
            AnswerQuestion("corridor");
            PressToEnd();
            Go("corr");
            Read("corr", "door");
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
            Read("corr", "cctv");
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
            root.PressHotspot("wall");
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(FirstLineOf("corr_wall")));
            PressToEnd();
        }

        void AssertEnding(params string[] evidence)
        {
            var ending = root.Data.chapter.ending;
            Assert.That(root.Mode, Is.EqualTo(GameMode.Ending));
            Assert.That(root.Ending.IsVisible, Is.True);
            Assert.That(root.Ending.Title, Is.EqualTo(ending.title));
            Assert.That(root.Ending.Body, Is.EqualTo(ending.body));
            Assert.That(root.Ending.Count, Is.EqualTo($"수첩에 남은 증거 {evidence.Length}/6"));
            Assert.That(root.Ending.ButtonLabel, Is.EqualTo("다음 장으로"));
            Assert.That(root.State.evidence, Is.EquivalentTo(evidence));
            foreach (string id in evidence)
                Assert.That(root.Ending.List, Does.Contain(root.Data.FindEvidence(id).name));

            // Nothing underneath can be pressed.
            Assert.That(root.Explore.IsVisible, Is.False);
            Assert.That(root.Choices.Current, Is.Empty);
            Assert.That(root.Dialogue.IsPlaying, Is.False);
            root.OpenMoveMenu();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Ending));
        }

        // ---- tests ----

        [Test]
        public void TitleScreenComesFirstAndStartsTheChapter()
        {
            root.ShowTitle();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Title));
            Assert.That(root.Title.IsVisible, Is.True);
            Assert.That(root.Ending.IsVisible, Is.False);

            // No save yet (M9): continue is shown but cannot be pressed.
            Assert.That(root.Title.ContinueEnabled, Is.False);
            root.ContinueGame();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Title));

            root.NewGame();
            Assert.That(root.Title.IsVisible, Is.False);
            Assert.That(root.Dialogue.IsPlaying, Is.True);
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(FirstLineOf(root.Data.chapter.intro)));
            PressToEnd();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
            Assert.That(root.State.location, Is.EqualTo("desk"));
        }

        [Test]
        public void PuzzlesFirstWithoutTheSeniorReachesTheEnding()
        {
            PressToEnd();
            Read("desk", "memo");
            Read("desk", "drawer");
            Solve("desk", "tray");
            Solve("common", "board");
            Solve("common", "copier");

            // The three clues play their one line on the way back to the explore screen.
            Assert.That(root.State.HasFlag(GameState.FiredFlag("all_clues")), Is.True);
            WalkCorridorToTheEnd();
            AssertEnding("memo", "note", "order", "power", "plan");
        }

        [Test]
        public void SeniorFirstThenPuzzlesReachesTheEnding()
        {
            PressToEnd();
            Solve("desk", "tray");
            ConfrontSenior();
            Read("common", "senior");
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore), "추궁을 끝낸 뒤에는 다시 추궁이 열리지 않는다.");
            Solve("common", "copier");
            Solve("common", "board");
            Read("desk", "drawer");
            Read("desk", "memo");
            WalkCorridorToTheEnd();
            AssertEnding("order", "talk", "plan", "power", "note", "memo");
        }

        [Test]
        public void CorridorRightAwayWithOnlyTheThreeClues()
        {
            PressToEnd();
            Read("desk", "drawer");
            Solve("common", "board");
            Solve("common", "copier");
            WalkCorridorToTheEnd();
            AssertEnding("note", "power", "plan");
        }

        [Test]
        public void BackToTitleThenStartingOverForgetsEverything()
        {
            PressToEnd();
            Read("desk", "drawer");
            Solve("common", "board");
            Solve("common", "copier");
            WalkCorridorToTheEnd();

            Assert.That(root.Choices.Current, Is.Empty);
            root.ReturnToTitle();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Title));
            Assert.That(root.Title.IsVisible, Is.True);
            Assert.That(root.Ending.IsVisible, Is.False);

            root.NewGame();
            Assert.That(root.State.evidence, Is.Empty);
            Assert.That(root.State.flags, Is.Empty);
            Assert.That(root.State.seenHotspots, Is.Empty);
            Assert.That(root.Notebook.CountLabel, Is.EqualTo(string.Format(UiText.NotebookButton, 0)));
            PressToEnd();
            root.OpenMoveMenu();
            Assert.That(root.MoveTo("corr"), Is.False, "처음부터 다시 하면 17층 복도는 다시 잠긴다.");
        }
    }
}
