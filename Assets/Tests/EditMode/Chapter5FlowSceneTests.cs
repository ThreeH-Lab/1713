using System.Linq;
using Game.Core;
using Game.UI;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>
    /// Chapter 5 played the way a player would, from the first press of chapter 1 to the last
    /// closing screen. The three things to learn, the chairman, the last night, the answers on
    /// offer and the four endings they lead to.
    /// </summary>
    public class Chapter5FlowSceneTests : Chapter4Steps
    {
        const string Expose = "세상에 알린다";
        const string Accept = "제안을 받는다";
        const string Inherit = "내가 남는다";
        const string GiveReport = "보고서를 건넨다";
        const string Close = "이야기를 마친다";

        // ---- steps a player takes ----

        // Chapters 1 to 4, then chapter 5's intro. heard: every optional talk was listened to.
        // report: the advisor was questioned.
        void EnterChapter5(bool heard = false, bool report = false)
        {
            EnterChapter4(openChat4: heard);
            WaitForTheNight(openChat5: heard);
            GoUp();
            OpenTheWall();
            HearHerOut();
            if (heard) Read("room", "piano");
            if (report) ConfrontTheAdvisor();

            Go("sec");
            root.PressHotspot("leave");
            PressToEnd();
            if (root.Mode == GameMode.Explore)
            {
                // Without the report the first press only asks.
                root.PressHotspot("leave");
                PressToEnd();
            }
            LeaveTheClosingScreen("ch5");

            Assert.That(root.State.location, Is.EqualTo("sec"));
            Assert.That(root.State.HasEvidence("report"), Is.EqualTo(report));
            Assert.That(root.State.HasFlag("stayed"), Is.EqualTo(heard));
        }

        // The new building, tonight's timetable, and who kept the room.
        void LearnTheThreeThings()
        {
            Solve("sec", "chief");
            Assert.That(root.State.HasEvidence("newroom"), Is.True);
            Solve("guard", "log");
            Assert.That(root.State.HasEvidence("move_night"), Is.True);
            Solve("sec", "computer");
            Assert.That(root.State.HasEvidence("silence"), Is.True);
            Assert.That(root.State.HasFlag(GameState.FiredFlag("summoned")), Is.True);
        }

        void OpenTheChairman()
        {
            if (root.State.location != "chair") Read("sec", "door");
            Assert.That(root.State.location, Is.EqualTo("chair"));
            root.PressHotspot("chairman");
            ReadLines();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Confront));
            Assert.That(root.StageIndex, Is.EqualTo(0));
        }

        void HearTheOffer()
        {
            OpenTheChairman();
            root.NextStatement();
            Present("haewon");
            Assert.That(root.StageIndex, Is.EqualTo(1));
            root.NextStatement();
            Present("drafts");
            Assert.That(root.StageIndex, Is.EqualTo(2));
            Present("sister");
            Assert.That(root.StageIndex, Is.EqualTo(3));
            root.NextStatement();
            Present("newroom");
            PressToEnd();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
            Assert.That(root.State.HasEvidence("offer"), Is.True);
            Assert.That(root.State.HasFlag(GameState.FiredFlag("last_night")), Is.True);
        }

        void GoToTheRoom()
        {
            Go("night");
            Read("night", "wall");
            Assert.That(root.State.location, Is.EqualTo("room"));
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
        }

        void ReachTheLastNight(bool heard = false, bool report = false)
        {
            EnterChapter5(heard, report);
            LearnTheThreeThings();
            HearTheOffer();
            GoToTheRoom();
        }

        string[] AskedToDecide()
        {
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
            root.PressHotspot("haewon");
            ReadLines();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Choice), "해원을 누르면 고르기가 나온다.");
            return root.DialogueChoices.Select(c => c.label).ToArray();
        }

        // Picks an answer and reads its scenes. Leaves the ending card on screen.
        void Decide(string label, string endingId)
        {
            AskedToDecide();
            Assert.That(root.ChooseAnswer(label), Is.True, label);
            ReadLines();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Ending));
            Assert.That(root.CurrentEndingCard, Is.Not.Null, "결말은 카드로 나온다.");
            Assert.That(root.CurrentEndingCard.id, Is.EqualTo(endingId));
            Assert.That(root.Ending.Title, Is.EqualTo(root.CurrentEndingCard.title));
        }

        void ComeBackFromTheCard(string seenFlag)
        {
            root.LeaveEnding();
            PressToEnd();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
            Assert.That(root.State.location, Is.EqualTo("room"), "결말을 본 뒤에는 그 밤의 방으로 돌아온다.");
            Assert.That(root.State.HasFlag(seenFlag), Is.True);
            Assert.That(root.State.HasFlag("seen_ending"), Is.True);
        }

        // ---- whole runs ----

        [Test]
        public void FromChapter1ToTheLastClosingScreen()
        {
            ReachTheLastNight();

            // Three answers. Nothing from the earlier chapters opens a fourth, and the story
            // cannot be closed before one ending has been seen.
            Assert.That(AskedToDecide(), Is.EqualTo(new[] { Expose, Accept, Inherit }));
            Assert.That(root.ChooseAnswer(Expose), Is.True);
            ReadLines();
            Assert.That(root.CurrentEndingCard.id, Is.EqualTo("expose"));
            Assert.That(root.Ending.ButtonLabel, Is.EqualTo("그 밤으로 돌아간다"));
            ComeBackFromTheCard("seen_expose");

            // Back before the choice: the other endings can still be seen.
            Assert.That(AskedToDecide(), Is.EqualTo(new[] { Expose, Accept, Inherit, Close }));
            Assert.That(root.ChooseAnswer(Accept), Is.True);
            ReadLines();
            Assert.That(root.CurrentEndingCard.id, Is.EqualTo("silence"));
            ComeBackFromTheCard("seen_silence");

            Decide(Inherit, "inherit");
            ComeBackFromTheCard("seen_inherit");

            // Seeing endings changed nothing in the notebook.
            // Chapters 1 to 4 without the advisor: 20. Chapter 5: newroom, move_night, silence, offer.
            Assert.That(root.State.evidence.Count, Is.EqualTo(24));

            AskedToDecide();
            Assert.That(root.ChooseAnswer(Close), Is.True);
            PressToEnd();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Ending));
            Assert.That(root.CurrentEndingCard, Is.Null, "마지막은 장의 마무리 화면이다.");
            Assert.That(root.Ending.Title, Is.EqualTo("1713호"));
            Assert.That(root.Ending.Count, Is.EqualTo("수첩에 남은 증거 24/30"));
            Assert.That(root.Ending.ButtonLabel, Is.EqualTo(UiText.BackToTitle), "5장이 마지막 장이다.");

            root.LeaveEnding();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Title));
        }

        [Test]
        public void TheReportAndHerTrustOpenTheFourthAnswer()
        {
            ReachTheLastNight(heard: true, report: true);

            Assert.That(AskedToDecide(), Is.EqualTo(new[] { Expose, Accept, Inherit, GiveReport }));
            Assert.That(root.ChooseAnswer(GiveReport), Is.True);
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(FirstLineOf("end_truth")));
            ReadLines();
            Assert.That(root.CurrentEndingCard.id, Is.EqualTo("truth"));
            Assert.That(root.Ending.Title, Is.EqualTo("진실"));
            ComeBackFromTheCard("seen_truth");

            // The report is still in the notebook, and the other endings are still there.
            Assert.That(root.State.HasEvidence("report"), Is.True);
            Assert.That(AskedToDecide(), Is.EqualTo(new[] { Expose, Accept, Inherit, GiveReport, Close }));
        }

        [Test]
        public void TheReportAloneIsHandedBack()
        {
            ReachTheLastNight(heard: false, report: true);

            // The button is there, but she does not know Seojin well enough to believe a sheet of paper.
            Assert.That(AskedToDecide(), Is.EqualTo(new[] { Expose, Accept, Inherit, GiveReport }));
            Assert.That(root.ChooseAnswer(GiveReport), Is.True);
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(FirstLineOf("report_refused")));
            PressToEnd();

            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore), "결말이 아니다. 방으로 돌아온다.");
            Assert.That(root.State.HasFlag("seen_ending"), Is.False);
            Assert.That(root.State.HasEvidence("report"), Is.True);
            Assert.That(AskedToDecide(), Is.EqualTo(new[] { Expose, Accept, Inherit, GiveReport }));
        }

        [Test]
        public void HerTrustWithoutTheReportOpensNothing()
        {
            ReachTheLastNight(heard: true, report: false);
            Assert.That(AskedToDecide(), Is.EqualTo(new[] { Expose, Accept, Inherit }));
        }

        // ---- gates ----

        [Test]
        public void EachPlaceOpensOnlyAfterTheOneBefore()
        {
            EnterChapter5();
            foreach (string place in new[] { "chair", "night", "room" })
                Assert.That(CanGo(place), Is.False, place);

            // The chairman's door stays shut until all three things are known.
            Solve("sec", "chief");
            Solve("guard", "log");
            Assert.That(CanGo("chair"), Is.False);
            Read("sec", "door");
            Assert.That(root.State.location, Is.EqualTo("sec"));
            Solve("sec", "computer");
            Assert.That(CanGo("night"), Is.False, "회장을 만나기 전에는 밤이 오지 않는다.");

            HearTheOffer();
            Assert.That(CanGo("room"), Is.False, "방은 17층으로 올라가야 열린다.");
            GoToTheRoom();
            Assert.That(CanGo("room"), Is.True);
        }

        [Test]
        public void TheChairmanCanBeLeftAndAskedAgain()
        {
            EnterChapter5();
            LearnTheThreeThings();
            OpenTheChairman();

            // A wrong piece of evidence costs nothing.
            int evidence = root.State.evidence.Count;
            Present("newroom");
            Assert.That(root.Mode, Is.EqualTo(GameMode.Confront));
            Assert.That(root.StageIndex, Is.EqualTo(0));
            Assert.That(root.State.evidence.Count, Is.EqualTo(evidence));

            root.NextStatement();
            Present("haewon");
            Assert.That(root.StageIndex, Is.EqualTo(1));
            root.LeaveConfront();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
            Assert.That(root.State.HasEvidence("offer"), Is.False);
            Assert.That(CanGo("night"), Is.False);

            Go("chair");
            HearTheOffer();
        }

        [Test]
        public void WithTheReportTheChairmanIsAskedAboutTheFire()
        {
            EnterChapter5(heard: false, report: true);
            LearnTheThreeThings();
            HearTheOffer();

            root.PressHotspot("chairman");
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(FirstLineOf("chair_fire")));
            PressToEnd();
            Assert.That(root.State.HasFlag("asked_fire"), Is.True);
            root.PressHotspot("chairman");
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(FirstLineOf("chair_after")));
            PressToEnd();
        }

        [Test]
        public void TheLastChatIsOptional()
        {
            EnterChapter5();
            Solve("sec", "computer");
            Assert.That(root.State.HasFlag("chat6_done"), Is.False);
            root.PressHotspot("computer");
            ReadLines();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Chat));
            PressToEnd();
            Assert.That(root.State.HasFlag("chat6_done"), Is.True);
            root.PressHotspot("computer");
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(FirstLineOf("sec_computer_quiet")));
            PressToEnd();
        }

        // ---- the choice itself ----

        [Test]
        public void NothingHappensUntilAnAnswerIsPicked()
        {
            ReachTheLastNight();
            AskedToDecide();

            // Pressing the screen does not pick for the player, and an answer that is not on offer is refused.
            root.Dialogue.Advance();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Choice));
            Assert.That(root.ChooseAnswer(GiveReport), Is.False);
            Assert.That(root.ChooseAnswer(Close), Is.False);
            Assert.That(root.Mode, Is.EqualTo(GameMode.Choice));
            Assert.That(root.Choices.Current.Select(c => c.Label), Is.EqualTo(new[] { Expose, Accept, Inherit }));

            // With the notebook open the answers do not react.
            root.OpenNotebook();
            root.ChooseAnswer(0);
            Assert.That(root.Mode, Is.EqualTo(GameMode.Choice));
            root.CloseNotebook();

            Assert.That(root.Choices.Press(Accept), Is.True);
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(FirstLineOf("end_silence")));
        }

        [Test]
        public void QuittingAfterAnEndingAndContinuingComesBackToTheRoom()
        {
            ReachTheLastNight();
            Decide(Accept, "silence");
            ComeBackFromTheCard("seen_silence");

            RestartGame();
            Assert.That(root.CanContinue, Is.True);
            root.ContinueGame();
            Assert.That(root.Data.chapter.id, Is.EqualTo("ch5"));
            Assert.That(root.State.location, Is.EqualTo("room"));
            Assert.That(root.State.HasFlag("seen_silence"), Is.True);
            Assert.That(AskedToDecide(), Is.EqualTo(new[] { Expose, Accept, Inherit, Close }));
        }

        [Test]
        public void QuittingOnAnEndingCardLosesNothing()
        {
            ReachTheLastNight();
            Decide(Expose, "expose");

            // The card is closed by quitting instead of by its button.
            RestartGame();
            root.ContinueGame();
            Assert.That(root.State.location, Is.EqualTo("room"));
            Assert.That(root.State.HasEvidence("offer"), Is.True);
            Assert.That(root.State.HasFlag("seen_ending"), Is.False, "카드를 닫아야 봤다고 적힌다.");
            Assert.That(AskedToDecide(), Is.EqualTo(new[] { Expose, Accept, Inherit }));
        }
    }
}
