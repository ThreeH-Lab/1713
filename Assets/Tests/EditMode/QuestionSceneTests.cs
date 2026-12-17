using System.Linq;
using Game.Core;
using Game.Notebook;
using Game.UI;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>
    /// Questions in the notebook, played in chapter 1: they come up as the story raises them,
    /// and the player answers them with evidence.
    /// </summary>
    public class QuestionSceneTests : SceneTestBase
    {
        const string Corridor = "17층 복도 끝에는 무엇이 있나";
        const string Former = "전에 이 자리를 쓰던 사람은 어떻게 됐나";

        void Go(string locationId)
        {
            root.OpenMoveMenu();
            Assert.That(root.MoveTo(locationId), Is.True);
            PressToEnd();
        }

        void Take(string hotspotId)
        {
            root.PressHotspot(hotspotId);
            PressToEnd();
            if (root.Mode == GameMode.Puzzle) SolveOpenPuzzle();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
        }

        // The note, the power sheet and the floor plan: what the corridor question is answered with.
        void HoldThree()
        {
            PressToEnd();
            HoldThreeFromHere();
        }

        void HoldThreeFromHere()
        {
            Take("drawer");
            Go("common");
            Take("board");
            Take("copier");
            Assert.That(new[] { "note", "power", "plan" }.All(root.State.HasEvidence), Is.True);
        }

        void OpenQuestionsPage()
        {
            root.OpenNotebook();
            root.ShowNotebookQuestions();
            Assert.That(root.Notebook.Page, Is.EqualTo(NotebookPage.Questions));
        }

        void OpenQuestion(string id)
        {
            OpenQuestionsPage();
            root.OpenQuestion(id);
        }

        QuestionCard Card(string id) => root.Notebook.Questions.Single(c => c.Id == id);

        [Test]
        public void TheIntroLeavesAQuestionAndADot()
        {
            Assert.That(root.Notebook.UnseenMark, Is.False);
            PressToEnd();
            Assert.That(root.State.HasFlag(QuestionRules.AskedFlag("corridor")), Is.True);
            Assert.That(root.Notebook.UnseenMark, Is.True);
            Assert.That(root.Toast.Text, Is.EqualTo(string.Format(UiText.QuestionAdded, Corridor)));

            OpenQuestionsPage();
            Assert.That(root.Notebook.Questions.Select(c => c.Id), Is.EqualTo(new[] { "corridor" }));
            Assert.That(Card("corridor").Text, Is.EqualTo(Corridor));
            Assert.That(Card("corridor").Answered, Is.False);
            Assert.That(Card("corridor").Slots, Is.EqualTo(new[] { "", "", "" }));
            Assert.That(Card("corridor").Note, Is.EqualTo(""));
            Assert.That(root.Notebook.UnseenMark, Is.False);
            Assert.That(root.Notebook.Hint, Is.EqualTo(UiText.QuestionsHint));
        }

        [Test]
        public void AnOpenQuestionCarriesAButtonThatOpensIt()
        {
            PressToEnd();
            OpenQuestionsPage();
            var card = Card("corridor");
            Assert.That(card.CanOpen, Is.True, "답할 수 있는 물음에는 누를 버튼이 보여야 한다.");
            Assert.That(card.OpenLabel, Is.EqualTo(UiText.AnswerThis));

            // The press as the player makes it: a click on the button, through the event system's handler.
            UnityEngine.EventSystems.ExecuteEvents.Execute(card.OpenButton.gameObject,
                new UnityEngine.EventSystems.PointerEventData(null), UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
            Assert.That(root.CurrentQuestion, Is.Not.Null);
            Assert.That(root.CurrentQuestion.id, Is.EqualTo("corridor"));
            Assert.That(root.Notebook.Page, Is.EqualTo(NotebookPage.Answering));
        }

        [Test]
        public void TheButtonIsGoneWhereAQuestionCannotBeAnswered()
        {
            HoldThree();
            AnswerQuestion("corridor");
            // The scene is still playing: questions can only be read.
            OpenQuestionsPage();
            Assert.That(Card("former").CanOpen, Is.False);
            root.CloseNotebook();
            PressToEnd();

            OpenQuestionsPage();
            Assert.That(Card("former").CanOpen, Is.True);
            Assert.That(Card("corridor").CanOpen, Is.False, "답한 물음에는 버튼이 없다.");
        }

        [Test]
        public void EvidenceAndQuestionFromOneDialogueAreBothAnnounced()
        {
            PressToEnd();
            int shown = root.Toast.ShownCount;
            root.PressHotspot("drawer");
            PressToEnd();
            Assert.That(root.Toast.Text, Is.EqualTo(
                string.Format(UiText.EvidenceAdded, "전임자의 쪽지") + "\n" + string.Format(UiText.QuestionAdded, Former)));
            Assert.That(root.Toast.ShownCount, Is.EqualTo(shown + 1), "한 대화의 알림은 한 번에 나온다.");
        }

        [Test]
        public void TheEvidencePageComesBackFromTheQuestionsPage()
        {
            PressToEnd();
            Take("memo");
            OpenQuestionsPage();
            root.ShowNotebookEvidence();
            Assert.That(root.Notebook.Page, Is.EqualTo(NotebookPage.Evidence));
            Assert.That(root.Notebook.Cards.Select(c => c.Id), Is.EqualTo(new[] { "memo" }));
        }

        [Test]
        public void QuestionsCanOnlyBeReadDuringADialogue()
        {
            PressToEnd();
            root.PressHotspot("memo");
            Assert.That(root.Mode, Is.EqualTo(GameMode.Dialogue));

            OpenQuestionsPage();
            Assert.That(root.Notebook.Hint, Is.EqualTo(UiText.QuestionsLookOnly));
            root.OpenQuestion("corridor");
            Assert.That(root.CurrentQuestion, Is.Null);
            Assert.That(root.Notebook.Page, Is.EqualTo(NotebookPage.Questions));
        }

        [Test]
        public void TooLittleEvidenceCannotAnswer()
        {
            PressToEnd();
            Take("drawer");
            OpenQuestion("corridor");
            Assert.That(root.CurrentQuestion.id, Is.EqualTo("corridor"));
            Assert.That(root.Notebook.Page, Is.EqualTo(NotebookPage.Answering));
            Assert.That(root.Notebook.Cards.All(c => c.CanPresent && c.ButtonLabel == UiText.Place), Is.True);

            root.PlaceEvidence("note");
            Assert.That(root.Placed, Is.EqualTo(new[] { "note" }));
            Assert.That(root.Notebook.SlotLabels, Is.EqualTo(new[] { "전임자의 쪽지", "", "" }));
            Assert.That(root.Notebook.Cards.Single(c => c.Id == "note").ButtonLabel, Is.EqualTo(UiText.Unplace));
            Assert.That(root.CanAnswer, Is.False);
            Assert.That(root.Notebook.AnswerEnabled, Is.False);

            root.AnswerQuestion();
            Assert.That(root.State.HasFlag(QuestionRules.AnsweredFlag("corridor")), Is.False);
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
            Assert.That(root.Notebook.IsOpen, Is.True);
        }

        [Test]
        public void EvidenceThePlayerDoesNotHoldCannotBePlaced()
        {
            PressToEnd();
            OpenQuestion("corridor");
            root.PlaceEvidence("note");
            Assert.That(root.Placed, Is.Empty);
        }

        [Test]
        public void PressingAPlacedCardTakesItOut()
        {
            PressToEnd();
            Take("drawer");
            OpenQuestion("corridor");
            root.PlaceEvidence("note");
            root.PlaceEvidence("note");
            Assert.That(root.Placed, Is.Empty);
            Assert.That(root.Notebook.SlotLabels, Is.EqualTo(new[] { "", "", "" }));
        }

        [Test]
        public void AFullQuestionTakesNoMore()
        {
            HoldThree();
            Go("desk");
            Take("memo");
            OpenQuestion("corridor");
            foreach (string id in new[] { "note", "power", "plan", "memo" }) root.PlaceEvidence(id);
            Assert.That(root.Placed, Is.EqualTo(new[] { "note", "power", "plan" }));
        }

        [Test]
        public void AWrongCardGetsItsOwnLine()
        {
            HoldThree();
            Go("desk");
            Take("memo");
            OpenQuestion("corridor");
            foreach (string id in new[] { "note", "memo", "power" }) root.PlaceEvidence(id);
            Assert.That(root.CanAnswer, Is.True);
            Assert.That(root.Notebook.AnswerEnabled, Is.True);

            root.AnswerQuestion();
            Assert.That(root.Notebook.Hint, Is.EqualTo("환영 메모는 12층 내 책상의 일이다. 17층과는 닿지 않는다."));
            Assert.That(root.Placed.Count, Is.EqualTo(3), "틀려도 꽂은 것은 그대로 남는다.");
            Assert.That(root.Notebook.IsOpen, Is.True);
            Assert.That(root.Sound.LastSfx, Is.EqualTo(SoundRules.SfxWrong));
            Assert.That(root.State.HasFlag(QuestionRules.AnsweredFlag("corridor")), Is.False);
        }

        [Test]
        public void AWrongCardWithoutALineOfItsOwnGetsTheQuestionsLine()
        {
            PressToEnd();
            Take("memo");
            Take("drawer");
            OpenQuestion("former");
            root.PlaceEvidence("note");
            root.PlaceEvidence("memo");
            root.AnswerQuestion();
            Assert.That(root.Notebook.Hint, Is.EqualTo(root.Data.FindQuestion("former").wrong));
        }

        [Test]
        public void TheRightThreeAnswerTheQuestion()
        {
            HoldThree();
            var corridor = root.Data.FindQuestion("corridor");
            int jolts = root.Impact.PlayCount;

            OpenQuestion("corridor");
            foreach (string id in new[] { "plan", "note", "power" }) root.PlaceEvidence(id);
            root.AnswerQuestion();

            Assert.That(root.State.HasFlag(QuestionRules.AnsweredFlag("corridor")), Is.True);
            Assert.That(root.Notebook.IsOpen, Is.False);
            Assert.That(root.CurrentQuestion, Is.Null);
            Assert.That(root.Mode, Is.EqualTo(GameMode.Dialogue));
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(corridor.scene.lines[0].text));
            Assert.That(root.Impact.PlayCount, Is.EqualTo(jolts + 1));
            Assert.That(root.Sound.LastSfx, Is.EqualTo(SoundRules.SfxAnswer));
            Assert.That(root.Toast.Text, Is.EqualTo(string.Format(UiText.QuestionAnswered, Corridor)));

            PressToEnd();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
            OpenQuestionsPage();
            Assert.That(Card("corridor").Answered, Is.True);
            Assert.That(Card("corridor").Note, Is.EqualTo(corridor.note));
            Assert.That(Card("corridor").Slots, Is.EquivalentTo(new[] { "전임자의 쪽지", "17층 전력 명세", "17층 평면도" }));
            Assert.That(root.Notebook.Questions.Last().Id, Is.EqualTo("corridor"), "답한 물음은 아래로 내려간다.");
        }

        [Test]
        public void AnAnsweredQuestionCannotBeOpenedAgain()
        {
            HoldThree();
            AnswerQuestion("corridor");
            PressToEnd();

            OpenQuestion("corridor");
            Assert.That(root.CurrentQuestion, Is.Null);
            Assert.That(root.Notebook.Page, Is.EqualTo(NotebookPage.Questions));
        }

        [Test]
        public void ClosingTheNotebookEmptiesTheSlots()
        {
            PressToEnd();
            Take("drawer");
            OpenQuestion("corridor");
            root.PlaceEvidence("note");
            root.CloseNotebook();
            Assert.That(root.CurrentQuestion, Is.Null);

            OpenQuestion("corridor");
            Assert.That(root.Placed, Is.Empty);
        }

        [Test]
        public void GoingBackLeavesTheQuestionOpen()
        {
            PressToEnd();
            Take("drawer");
            OpenQuestion("corridor");
            root.PlaceEvidence("note");
            root.CloseQuestion();
            Assert.That(root.Notebook.Page, Is.EqualTo(NotebookPage.Questions));
            Assert.That(root.CurrentQuestion, Is.Null);
            Assert.That(Card("corridor").Answered, Is.False);
        }

        [Test]
        public void HintsCostNothingAndGoRound()
        {
            PressToEnd();
            var corridor = root.Data.FindQuestion("corridor");
            OpenQuestion("corridor");
            Assert.That(root.Notebook.Hint, Is.EqualTo(UiText.QuestionPick));
            foreach (int i in new[] { 0, 1, 0 })
            {
                root.ShowQuestionHint();
                Assert.That(root.Notebook.Hint, Is.EqualTo(string.Format(UiText.HintLine, corridor.hints[i])));
            }
        }

        [Test]
        public void AnAnswerIsKeptAcrossASave()
        {
            HoldThree();
            AnswerQuestion("corridor");
            PressToEnd();
            OpenQuestionsPage();
            root.CloseNotebook();
            root.ShowExplore();

            RestartGame();
            root.ContinueGame();
            Assert.That(root.State.HasFlag(QuestionRules.AnsweredFlag("corridor")), Is.True);
            Assert.That(root.Notebook.UnseenMark, Is.False);
        }

        [Test]
        public void AnUnreadQuestionKeepsItsDotAcrossASave()
        {
            PressToEnd();
            RestartGame();
            root.ContinueGame();
            Assert.That(root.Notebook.UnseenMark, Is.True);
        }

        [Test]
        public void AReactionThatIsASceneClosesTheNotebookAndComesBack()
        {
            // The chapter is already loaded. Give the directive a scene of its own on this question.
            var scene = new DialogueDef { id = "q_corridor_order" };
            scene.lines.Add(new LineDef { who = "", text = "지시서를 대 본다." });
            scene.then.Add(new ActionDef { type = ActionDef.SetFlag, id = "tried_order" });
            var corridor = root.Data.FindQuestion("corridor");
            corridor.reactions.RemoveAll(r => r.evidence == "order");
            corridor.reactions.Add(new QuestionReactionDef { evidence = "order", scene = scene });

            PressToEnd();
            Take("drawer");
            Take("tray");
            Go("common");
            Take("board");
            OpenQuestion("corridor");
            foreach (string id in new[] { "note", "power", "order" }) root.PlaceEvidence(id);
            root.AnswerQuestion();

            Assert.That(root.Notebook.IsOpen, Is.False);
            Assert.That(root.Mode, Is.EqualTo(GameMode.Dialogue));
            Assert.That(root.Dialogue.View.Body, Is.EqualTo("지시서를 대 본다."));
            PressToEnd();
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
            Assert.That(root.State.HasFlag("tried_order"), Is.True);
            Assert.That(root.State.HasFlag(QuestionRules.AnsweredFlag("corridor")), Is.False);

            OpenQuestion("corridor");
            Assert.That(root.CurrentQuestion, Is.Not.Null, "장면이 끝난 뒤에 물음을 다시 열 수 있어야 한다.");
            Assert.That(root.Placed, Is.Empty);
        }

        [Test]
        public void AnEarlierQuestionCanBeAnsweredInALaterChapter()
        {
            PressToEnd();
            Take("drawer");
            root.State.AddEvidence("talk");
            root.EndChapter();
            LeaveClosing();
            PressToEnd();
            Assert.That(root.Data.chapter.id, Is.EqualTo("ch2"));
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));

            OpenQuestionsPage();
            Assert.That(Card("former").Past, Is.True);
            Assert.That(Card("corridor").Past, Is.True);
            root.CloseNotebook();

            AnswerQuestion("former");
            Assert.That(root.Mode, Is.EqualTo(GameMode.Dialogue));
            Assert.That(root.Dialogue.View.Body, Is.EqualTo("쪽지를 다시 편다."));
            PressToEnd();
            Assert.That(root.State.HasFlag(QuestionRules.AnsweredFlag("former")), Is.True);
            Assert.That(root.Mode, Is.EqualTo(GameMode.Explore));
        }

        [Test]
        public void HavingAllThreeSendsThePlayerToTheNotebook()
        {
            PressToEnd();
            Take("drawer");
            Go("common");
            Take("board");
            root.PressHotspot("copier");
            PressToEnd();
            AnswerOpenPuzzle();
            PressThroughLine();
            PressThroughLine();
            Assert.That(root.Dialogue.IsPlaying, Is.True);
            Assert.That(root.Dialogue.View.Body, Is.EqualTo("쪽지, 전력 명세, 평면도. 수첩을 펴고 물음에 답해 보자."));
        }

        [Test]
        public void TheCorridorWaitsForTheAnswerNotTheEvidence()
        {
            HoldThree();
            root.OpenMoveMenu();
            Assert.That(root.Choices.Current.Select(c => c.Label),
                Is.EqualTo(new[] { "내 자리", "12층 공용 공간", "17층 복도 (답하지 못한 물음이 있다)" }));
            Assert.That(root.MoveTo("corr"), Is.False);
            Assert.That(root.MoveTo("common"), Is.True);

            AnswerQuestion("corridor");
            PressToEnd();
            root.OpenMoveMenu();
            Assert.That(root.Choices.Current.Select(c => c.Label), Does.Contain("17층 복도"));
            Assert.That(root.MoveTo("corr"), Is.True);
        }

        [Test]
        public void AnsweringBrightensThePlaceWorthASecondLook()
        {
            PressToEnd();
            Take("memo");
            Take("tray");
            Take("next");
            Assert.That(root.Explore.Buttons.First(b => b.Id == "next").Seen, Is.True);

            AnswerQuestion("hand");
            PressToEnd();
            Assert.That(root.Explore.Buttons.First(b => b.Id == "next").Seen, Is.False, "새로 볼 것이 생긴 곳은 다시 밝아진다.");
            Assert.That(root.Explore.Buttons.First(b => b.Id == "memo").Seen, Is.True);

            root.PressHotspot("next");
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(FirstLineOf("desk_next_after")));
        }

        [Test]
        public void TheWaterCoolerHasMoreToSayOnceTheCorridorIsAnswered()
        {
            HoldThree();
            Take("water");
            AnswerQuestion("corridor");
            PressToEnd();
            Assert.That(root.Explore.Buttons.First(b => b.Id == "water").Seen, Is.False);
            root.PressHotspot("water");
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(FirstLineOf("common_water_after")));
        }

        [Test]
        public void TheClosingScreenListsWhatIsStillOpen()
        {
            PressToEnd();
            Take("drawer");
            root.EndChapter();
            Assert.That(root.Ending.Questions, Is.EqualTo(UiText.OpenQuestions + "\n" + Corridor + "\n" + Former));
            Assert.That(root.Ending.List, Does.Contain("전임자의 쪽지"));
        }

        [Test]
        public void TheClosingScreenSaysNothingWhenAllIsAnswered()
        {
            PressToEnd();
            root.State.SetFlag(QuestionRules.AnsweredFlag("corridor"));
            root.EndChapter();
            Assert.That(root.Ending.Questions, Is.EqualTo(""));
        }

        [Test]
        public void WithEverythingInHandTheGamePointsAtTheNotebook()
        {
            PressToEnd();
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(UiText.ExplorePrompt));

            HoldThreeFromHere();
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(UiText.ExploreCanAnswer));
            Assert.That(root.Notebook.UnseenMark, Is.True);

            // Looking at the question does not put the dot out: it stays until the answer is given.
            OpenQuestionsPage();
            root.CloseNotebook();
            Assert.That(root.Notebook.UnseenMark, Is.True);
            root.PressHotspot("water");
            PressToEnd();
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(UiText.ExploreCanAnswer));

            AnswerQuestion("corridor");
            PressToEnd();
            Assert.That(root.Dialogue.View.Body, Is.EqualTo(UiText.ExplorePrompt));
            Assert.That(root.Notebook.UnseenMark, Is.False);
        }
    }
}
