using System.Linq;
using Game.Core;
using Game.UI;
using NUnit.Framework;

namespace Game.Tests
{
    public class ConfrontSceneTests : SceneTestBase
    {
        StatementDef Statement(int index) => root.Data.FindConfront("c_senior").stages[0].statements[index];

        // Memo and order in hand, then the senior in the common space is asked.
        void StartSeniorConfront()
        {
            PressToEnd();
            root.PressHotspot("memo");
            PressToEnd();
            root.PressHotspot("tray");
            PressToEnd();
            SolveOpenPuzzle();
            root.OpenMoveMenu();
            Assert.That(root.MoveTo("common"), Is.True);
            root.PressHotspot("senior");
            PressToEnd();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Confront), "사수를 눌러도 추궁이 시작되지 않는다.");
        }

        [Test]
        public void SeniorOnlyTalksUntilTheOrderIsFound()
        {
            PressToEnd();
            root.OpenMoveMenu();
            root.MoveTo("common");
            root.PressHotspot("senior");
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(FirstLineOf("common_senior_before")));
            PressToEnd();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
            Assert.That(root.CurrentConfront, Is.Null);
        }

        [Test]
        public void ConfrontShowsTheFirstStatementWithItsButtons()
        {
            StartSeniorConfront();

            Assert.That(root.CurrentConfront.id, Is.EqualTo("c_senior"));
            Assert.That(root.StatementIndex, Is.EqualTo(0));
            Assert.That(root.Explore.IsVisible, Is.False);
            Assert.That(root.Dialogue.View.NameTagVisible, Is.True);
            Assert.That(root.Dialogue.View.Speaker, Is.EqualTo("사수의 말 1/3"));
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(Statement(0).text));
            Assert.That(root.Dialogue.Portrait.CurrentName, Is.EqualTo("senior_normal"));

            var buttons = root.Choices.Current;
            Assert.That(buttons.Select(c => c.Label), Is.EqualTo(new[] { "이전", "다음", "캐묻는다", "증거 제시", "그만 묻는다" }));
            Assert.That(buttons.Select(c => c.Enabled), Is.EqualTo(new[] { false, true, true, true, true }));
        }

        [Test]
        public void StatementsCanBeReadBackAndForth()
        {
            StartSeniorConfront();

            Assert.That(root.Choices.Press(UiText.Previous), Is.False);
            Assert.That(root.Choices.Press(UiText.Next), Is.True);
            Assert.That(root.Dialogue.View.Speaker, Is.EqualTo("사수의 말 2/3"));
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(Statement(1).text));

            root.Choices.Press(UiText.Next);
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(Statement(2).text));
            Assert.That(root.Choices.Current.Select(c => c.Enabled), Is.EqualTo(new[] { true, false, true, true, true }));
            Assert.That(root.Choices.Press(UiText.Next), Is.False);
            Assert.That(root.StatementIndex, Is.EqualTo(2));

            root.Choices.Press(UiText.Previous);
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(Statement(1).text));
        }

        [Test]
        public void PressingAStatementPlaysItsDialogueAndComesBack()
        {
            StartSeniorConfront();
            root.NextStatement();

            Assert.That(root.Choices.Press(UiText.PressStatement), Is.True);
            Assert.That(root.Mode, Is.EqualTo(GameMode.Dialogue));
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(FirstLineOf("c_senior_press2")));
            PressToEnd();

            Assert.That(root.Mode, Is.EqualTo(GameMode.Confront));
            Assert.That(root.StatementIndex, Is.EqualTo(1));
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(Statement(1).text));
            Assert.That(root.Dialogue.Portrait.CurrentName, Is.EqualTo("senior_normal"));
            Assert.That(root.State.evidence, Is.EqualTo(new[] { "memo", "order" }), "캐묻는 것은 진행에 영향이 없다.");
        }

        [Test]
        public void NotebookCardsCanBePresentedOnlyWhileConfronting()
        {
            PressToEnd();
            root.PressHotspot("memo");
            PressToEnd();
            root.OpenNotebook();
            Assert.That(root.Notebook.Presenting, Is.False);
            Assert.That(root.Notebook.Cards.Any(c => c.CanPresent), Is.False);
            root.CloseNotebook();

            root.PressHotspot("tray");
            PressToEnd();
            SolveOpenPuzzle();
            root.OpenMoveMenu();
            root.MoveTo("common");
            root.PressHotspot("senior");
            PressToEnd();

            Assert.That(root.Choices.Press(UiText.PresentEvidence), Is.True);
            Assert.That(root.Notebook.IsOpen, Is.True);
            Assert.That(root.Notebook.Presenting, Is.True);
            Assert.That(root.Notebook.Cards.Select(c => c.Id), Is.EqualTo(new[] { "memo", "order" }));
            Assert.That(root.Notebook.Cards.All(c => c.CanPresent), Is.True);

            // Closing without presenting changes nothing, and the buttons work again.
            root.NextStatement();
            Assert.That(root.StatementIndex, Is.EqualTo(0), "수첩이 열려 있는 동안에는 뒤의 버튼이 눌리지 않는다.");
            root.CloseNotebook();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Confront));
            root.NextStatement();
            Assert.That(root.StatementIndex, Is.EqualTo(1));
        }

        [Test]
        public void WrongEvidenceIsShruggedOffAndNothingIsLost()
        {
            StartSeniorConfront();

            // The right evidence against the wrong statement.
            root.OpenNotebook();
            root.Notebook.Cards.First(c => c.Id == "order").Present();
            Assert.That(root.Notebook.IsOpen, Is.False);
            Assert.That(root.Mark.IsPlaying, Is.False);
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(FirstLineOf("c_senior_wrong")));
            PressToEnd();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Confront));
            Assert.That(root.StatementIndex, Is.EqualTo(0));
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(Statement(0).text));

            // The wrong evidence against the right statement.
            root.NextStatement();
            root.OpenNotebook();
            root.Notebook.Cards.First(c => c.Id == "memo").Present();
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(FirstLineOf("c_senior_wrong")));
            PressToEnd();
            Assert.That(root.StatementIndex, Is.EqualTo(1));

            Assert.That(root.State.evidence, Is.EqualTo(new[] { "memo", "order" }));
            Assert.That(root.State.HasFlag("talked_to_senior"), Is.False);

            // Still solvable afterwards.
            root.PresentEvidence("order");
            Assert.That(root.Mark.IsPlaying, Is.True);
        }

        [Test]
        public void OrderAgainstTheSecondStatementIsMarkedAndGivesTheTalk()
        {
            StartSeniorConfront();
            root.NextStatement();
            root.OpenNotebook();
            root.Notebook.Cards.First(c => c.Id == "order").Present();

            // The red pen first. Nothing else can be pressed while it draws.
            Assert.That(root.Notebook.IsOpen, Is.False);
            Assert.That(root.Mark.IsPlaying, Is.True);
            Assert.That(root.Mark.IsVisible, Is.True);
            Assert.That(root.Mark.LineCount, Is.GreaterThanOrEqualTo(1));
            Assert.That(root.Mark.Note, Is.EqualTo("앞뒤가 맞지 않는다"));
            Assert.That(root.Choices.Current, Is.Empty);
            Assert.That(root.Dialogue.IsPlaying, Is.False);
            root.NextStatement();
            root.LeaveConfront();
            Assert.That(root.StatementIndex, Is.EqualTo(1));
            Assert.That(root.Mode, Is.EqualTo(GameMode.Confront));

            root.Mark.Complete();
            Assert.That(root.Mark.IsVisible, Is.False);
            Assert.That(root.Dialogue.IsPlaying, Is.True);
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(FirstLineOf("c_senior_win")));
            PressThroughLine();
            Assert.That(root.Dialogue.Portrait.CurrentName, Is.EqualTo("senior_troubled"));
            PressToEnd();

            Assert.That(root.State.HasEvidence("talk"), Is.True);
            Assert.That(root.State.HasFlag("talked_to_senior"), Is.True);
            Assert.That(root.Toast.Text, Is.EqualTo("수첩에 적었다: 사수의 말"));
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
            Assert.That(root.CurrentConfront, Is.Null);
            Assert.That(root.Dialogue.Portrait.CurrentName, Is.Null);

            // The senior has nothing more to say about it.
            root.PressHotspot("senior");
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(FirstLineOf("common_senior_after")));
            PressToEnd();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
        }

        [Test]
        public void CanStopAskingAndStartAgainLater()
        {
            StartSeniorConfront();
            root.NextStatement();

            Assert.That(root.Choices.Press(UiText.StopAsking), Is.True);
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
            Assert.That(root.CurrentConfront, Is.Null);
            Assert.That(root.Explore.IsVisible, Is.True);
            Assert.That(root.Dialogue.Portrait.CurrentName, Is.Null);
            Assert.That(root.State.HasFlag("talked_to_senior"), Is.False);

            root.PressHotspot("senior");
            PressToEnd();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Confront));
            Assert.That(root.StatementIndex, Is.EqualTo(0), "다시 시작하면 첫 문장부터다.");
        }

        [Test]
        public void EvidenceNotHeldCannotBePresented()
        {
            StartSeniorConfront();
            root.NextStatement();
            root.PresentEvidence("plan");
            Assert.That(root.Mode, Is.EqualTo(GameMode.Confront));
            Assert.That(root.Dialogue.IsPlaying, Is.False);
            Assert.That(root.Mark.IsPlaying, Is.False);
        }
    }
}
